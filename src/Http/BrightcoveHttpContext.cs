namespace Sitecore.MediaFramework.Brightcove.Http
{
  using System;
  using System.Collections.Generic;
  using System.Linq;
  using System.Net.Http;
  using System.Text;
  using System.Threading.Tasks;
  using Newtonsoft.Json;
  using Sitecore.MediaFramework.Diagnostics;

  /// <summary>
  /// HTTP context for Brightcove API calls
  /// Replaces Sitecore.RestSharp.RestContext
  /// </summary>
  public class BrightcoveHttpContext : IDisposable
  {
    private readonly BrightcoveHttpConfig config;
    private readonly BrightcoveHttpAuthenticator authenticator;
    private readonly HttpClient httpClient;
    private bool disposed = false;

    /// <summary>
    /// Initializes a new instance of BrightcoveHttpContext
    /// </summary>
    /// <param name="serviceName">Service name from configuration</param>
    /// <param name="authenticator">Authentication handler</param>
    public BrightcoveHttpContext(string serviceName, BrightcoveHttpAuthenticator authenticator)
    {
      if (string.IsNullOrEmpty(serviceName))
      {
        throw new ArgumentNullException("serviceName");
      }

      if (authenticator == null)
      {
        throw new ArgumentNullException("authenticator");
      }

      this.config = BrightcoveHttpConfig.Load(serviceName);
      this.authenticator = authenticator;
      this.httpClient = new HttpClient
      {
        Timeout = TimeSpan.FromSeconds(120)
      };
    }

    /// <summary>
    /// Executes a GET request
    /// </summary>
    /// <typeparam name="T">Response type</typeparam>
    /// <param name="endpointName">Endpoint name from configuration</param>
    /// <param name="parameters">Request parameters</param>
    /// <returns>HTTP response with data</returns>
    public async Task<HttpResponse<T>> ReadAsync<T>(string endpointName, List<HttpParameter> parameters)
    {
      HttpResponseMessage response = null;
      try
      {
        var url = BuildUrl(endpointName, parameters);

        LogHelper.Debug(string.Format("GET {0}", SanitizeUrl(url)), this);

        response = await httpClient.GetAsync(url);

        if (!response.IsSuccessStatusCode)
        {
          var errorBody = await response.Content.ReadAsStringAsync();
          LogHelper.Warn(
            string.Format("HTTP {0}: {1}", (int)response.StatusCode, errorBody),
            this);

          return new HttpResponse<T>
          {
            IsSuccessful = false,
            StatusCode = response.StatusCode,
            ErrorMessage = string.Format("HTTP {0}: {1}", (int)response.StatusCode, errorBody)
          };
        }

        var jsonContent = await response.Content.ReadAsStringAsync();
        var data = JsonConvert.DeserializeObject<T>(jsonContent);

        return new HttpResponse<T>
        {
          Data = data,
          StatusCode = response.StatusCode,
          IsSuccessful = true
        };
      }
      catch (JsonException ex)
      {
        LogHelper.Error("JSON deserialization failed", this, ex);
        return new HttpResponse<T>
        {
          IsSuccessful = false,
          StatusCode = response != null ? response.StatusCode : System.Net.HttpStatusCode.InternalServerError,
          ErrorMessage = string.Format("Deserialization error: {0}", ex.Message)
        };
      }
      catch (TaskCanceledException ex)
      {
        LogHelper.Error("Request timed out", this, ex);
        throw new System.Web.HttpException("Request to Brightcove API timed out");
      }
      catch (HttpRequestException ex)
      {
        LogHelper.Error("HTTP request failed", this, ex);
        throw new System.Web.HttpException(
          string.Format("Failed to connect to Brightcove API: {0}", ex.Message));
      }
    }

    /// <summary>
    /// Executes a POST request for creation
    /// </summary>
    /// <typeparam name="T">Response type</typeparam>
    /// <param name="endpointName">Endpoint name from configuration</param>
    /// <param name="body">Request body object</param>
    /// <returns>HTTP response with data</returns>
    public async Task<HttpResponse<T>> CreateAsync<T>(string endpointName, object body)
    {
      return await ExecutePostAsync<T>(endpointName, body);
    }

    /// <summary>
    /// Executes a POST request for update
    /// </summary>
    /// <typeparam name="T">Response type</typeparam>
    /// <param name="endpointName">Endpoint name from configuration</param>
    /// <param name="body">Request body object</param>
    /// <returns>HTTP response with data</returns>
    public async Task<HttpResponse<T>> UpdateAsync<T>(string endpointName, object body)
    {
      return await ExecutePostAsync<T>(endpointName, body);
    }

    /// <summary>
    /// Executes a POST request for deletion
    /// </summary>
    /// <typeparam name="T">Response type</typeparam>
    /// <param name="endpointName">Endpoint name from configuration</param>
    /// <param name="body">Request body object</param>
    /// <returns>HTTP response with data</returns>
    public async Task<HttpResponse<T>> DeleteAsync<T>(string endpointName, object body)
    {
      return await ExecutePostAsync<T>(endpointName, body);
    }

    private async Task<HttpResponse<T>> ExecutePostAsync<T>(string endpointName, object body)
    {
      HttpResponseMessage response = null;
      try
      {
        var url = BuildUrl(endpointName, null);
        var jsonBody = JsonConvert.SerializeObject(body);
        var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

        LogHelper.Debug(string.Format("POST {0}", SanitizeUrl(url)), this);

        response = await httpClient.PostAsync(url, content);

        if (!response.IsSuccessStatusCode)
        {
          var errorBody = await response.Content.ReadAsStringAsync();
          LogHelper.Warn(
            string.Format("HTTP {0}: {1}", (int)response.StatusCode, errorBody),
            this);

          return new HttpResponse<T>
          {
            IsSuccessful = false,
            StatusCode = response.StatusCode,
            ErrorMessage = string.Format("HTTP {0}: {1}", (int)response.StatusCode, errorBody)
          };
        }

        var jsonContent = await response.Content.ReadAsStringAsync();
        var data = JsonConvert.DeserializeObject<T>(jsonContent);

        return new HttpResponse<T>
        {
          Data = data,
          StatusCode = response.StatusCode,
          IsSuccessful = true
        };
      }
      catch (JsonException ex)
      {
        LogHelper.Error("JSON deserialization failed", this, ex);
        return new HttpResponse<T>
        {
          IsSuccessful = false,
          StatusCode = response != null ? response.StatusCode : System.Net.HttpStatusCode.InternalServerError,
          ErrorMessage = string.Format("Deserialization error: {0}", ex.Message)
        };
      }
      catch (TaskCanceledException ex)
      {
        LogHelper.Error("Request timed out", this, ex);
        throw new System.Web.HttpException("Request to Brightcove API timed out");
      }
      catch (HttpRequestException ex)
      {
        LogHelper.Error("HTTP request failed", this, ex);
        throw new System.Web.HttpException(
          string.Format("Failed to connect to Brightcove API: {0}", ex.Message));
      }
    }

    private string BuildUrl(string endpointName, List<HttpParameter> parameters)
    {
      if (!config.Endpoints.ContainsKey(endpointName))
      {
        throw new InvalidOperationException(
          string.Format("Endpoint '{0}' not found in configuration", endpointName));
      }

      var endpoint = config.Endpoints[endpointName];
      var url = config.BaseUrl + endpoint.Url;

      // Replace URL segment parameters
      if (parameters != null)
      {
        foreach (var param in parameters.Where(p => p.Type == HttpParameterType.UrlSegment))
        {
          var placeholder = string.Format("{{{0}}}", param.Name);
          url = url.Replace(placeholder, Uri.EscapeDataString(param.Value?.ToString() ?? string.Empty));
        }
      }

      // Replace timestamp token
      url = ReplaceTimestampToken(url);

      // Replace authentication token
      var method = GetHttpMethod(endpoint.Method);
      var token = authenticator.GetToken(method);
      url = url.Replace("{token}", token);

      return url;
    }

    private static string ReplaceTimestampToken(string url)
    {
      if (url.Contains("{timestamp}"))
      {
        var timestamp = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
        url = url.Replace("{timestamp}", timestamp.ToString());
      }
      return url;
    }

    private static HttpMethod GetHttpMethod(string method)
    {
      switch (method.ToUpperInvariant())
      {
        case "GET":
          return HttpMethod.Get;
        case "POST":
          return HttpMethod.Post;
        case "PUT":
          return HttpMethod.Put;
        case "DELETE":
          return HttpMethod.Delete;
        default:
          return HttpMethod.Get;
      }
    }

    private static string SanitizeUrl(string url)
    {
      // Remove token values from logs for security
      var sanitized = System.Text.RegularExpressions.Regex.Replace(
        url,
        @"token=([^&]+)",
        "token=***");
      return sanitized;
    }

    /// <summary>
    /// Disposes the HTTP client
    /// </summary>
    public void Dispose()
    {
      Dispose(true);
      GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
      if (!disposed)
      {
        if (disposing)
        {
          if (httpClient != null)
          {
            httpClient.Dispose();
          }
        }
        disposed = true;
      }
    }
  }
}
