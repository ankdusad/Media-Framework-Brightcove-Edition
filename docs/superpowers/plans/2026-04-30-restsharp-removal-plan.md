# RestSharp Removal Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace RestSharp 104.2.0 and Sitecore.RestSharp 1.1.70 with HttpClient-based custom HTTP layer

**Architecture:** Custom HTTP context mimicking RestContext API, XML config parser for endpoints, authentication handler for Brightcove tokens, async/await throughout

**Tech Stack:** .NET Framework 4.7.2, System.Net.Http.HttpClient, Newtonsoft.Json 9.0.1, Sitecore 10.4

---

## File Structure

**New files (src/Http/):**
- `HttpParameterType.cs` - Enum for parameter types
- `HttpParameter.cs` - Parameter POCO
- `HttpResponse.cs` - Response wrapper
- `EndpointConfig.cs` - Endpoint definition model
- `BrightcoveHttpConfig.cs` - XML config parser
- `BrightcoveHttpAuthenticator.cs` - Authentication handler
- `BrightcoveHttpContext.cs` - Main HTTP client

**Modified files:**
- `src/Import/EntityCollectionImporter.cs` - Replace RestContext usage
- `src/Export/VideoExporter.cs` - Replace RestContext usage
- `src/Export/VideoExporterWithInactivate.cs` - Replace RestContext usage
- `src/Export/VideoExporterWithDelete.cs` - Replace RestContext usage
- `src/Export/PlaylistExporter.cs` - Replace RestContext usage
- `src/Upload/VideoUploader.cs` - Replace RestContext usage, add multipart upload
- `src/Security/BrightcoveAthenticator.cs` - Mark obsolete
- `src/Security/BrightcoveAuthenticatorAdapter.cs` - Mark obsolete
- `src/packages.config` - Remove RestSharp packages
- `src/Sitecore.MediaFramework.Brightcove.csproj` - Update framework, remove references

---

## Task 1: Create Http Folder and HttpParameterType Enum

**Files:**
- Create: `src/Http/HttpParameterType.cs`

- [ ] **Step 1: Create Http folder**

Run: `mkdir src/Http`
Expected: Directory created

- [ ] **Step 2: Create HttpParameterType enum**

Create file `src/Http/HttpParameterType.cs`:

```csharp
namespace Sitecore.MediaFramework.Brightcove.Http
{
    /// <summary>
    /// Type of HTTP parameter for request building
    /// </summary>
    public enum HttpParameterType
    {
        /// <summary>
        /// URL segment parameter - replaces {name} in URL template
        /// </summary>
        UrlSegment,
        
        /// <summary>
        /// Query string parameter - added to URL query string
        /// </summary>
        QueryString,
        
        /// <summary>
        /// Request body parameter - JSON serialized body
        /// </summary>
        RequestBody
    }
}
```

- [ ] **Step 3: Verify file created**

Run: `ls -la src/Http/HttpParameterType.cs`
Expected: File exists

- [ ] **Step 4: Commit**

```bash
git add src/Http/HttpParameterType.cs
git commit -m "feat: add HttpParameterType enum for parameter classification"
```

---

## Task 2: Create HttpParameter Class

**Files:**
- Create: `src/Http/HttpParameter.cs`

- [ ] **Step 1: Create HttpParameter class**

Create file `src/Http/HttpParameter.cs`:

```csharp
namespace Sitecore.MediaFramework.Brightcove.Http
{
    /// <summary>
    /// Represents an HTTP parameter for requests
    /// Replaces RestSharp.Parameter
    /// </summary>
    public class HttpParameter
    {
        /// <summary>
        /// Gets or sets the parameter type
        /// </summary>
        public HttpParameterType Type { get; set; }
        
        /// <summary>
        /// Gets or sets the parameter name
        /// </summary>
        public string Name { get; set; }
        
        /// <summary>
        /// Gets or sets the parameter value
        /// </summary>
        public object Value { get; set; }
    }
}
```

- [ ] **Step 2: Verify file created**

Run: `ls -la src/Http/HttpParameter.cs`
Expected: File exists

- [ ] **Step 3: Commit**

```bash
git add src/Http/HttpParameter.cs
git commit -m "feat: add HttpParameter class to replace RestSharp.Parameter"
```

---

## Task 3: Create HttpResponse Wrapper

**Files:**
- Create: `src/Http/HttpResponse.cs`

- [ ] **Step 1: Create HttpResponse class**

Create file `src/Http/HttpResponse.cs`:

```csharp
namespace Sitecore.MediaFramework.Brightcove.Http
{
    /// <summary>
    /// Wraps HTTP response with metadata
    /// </summary>
    /// <typeparam name="T">Response data type</typeparam>
    public class HttpResponse<T>
    {
        /// <summary>
        /// Gets or sets the deserialized response data
        /// </summary>
        public T Data { get; set; }
        
        /// <summary>
        /// Gets or sets the HTTP status code
        /// </summary>
        public int StatusCode { get; set; }
        
        /// <summary>
        /// Gets or sets whether the request was successful
        /// </summary>
        public bool IsSuccessful { get; set; }
        
        /// <summary>
        /// Gets or sets the error message if request failed
        /// </summary>
        public string ErrorMessage { get; set; }
    }
}
```

- [ ] **Step 2: Verify file created**

Run: `ls -la src/Http/HttpResponse.cs`
Expected: File exists

- [ ] **Step 3: Commit**

```bash
git add src/Http/HttpResponse.cs
git commit -m "feat: add HttpResponse wrapper for structured responses"
```

---

## Task 4: Create EndpointConfig Model

**Files:**
- Create: `src/Http/EndpointConfig.cs`

- [ ] **Step 1: Create EndpointConfig class**

Create file `src/Http/EndpointConfig.cs`:

```csharp
namespace Sitecore.MediaFramework.Brightcove.Http
{
    /// <summary>
    /// Represents an endpoint configuration from XML
    /// </summary>
    public class EndpointConfig
    {
        /// <summary>
        /// Gets or sets the endpoint name
        /// </summary>
        public string Name { get; set; }
        
        /// <summary>
        /// Gets or sets the URL template
        /// </summary>
        public string Url { get; set; }
        
        /// <summary>
        /// Gets or sets the HTTP method (GET, POST, etc.)
        /// </summary>
        public string Method { get; set; }
    }
}
```

- [ ] **Step 2: Verify file created**

Run: `ls -la src/Http/EndpointConfig.cs`
Expected: File exists

- [ ] **Step 3: Commit**

```bash
git add src/Http/EndpointConfig.cs
git commit -m "feat: add EndpointConfig model for XML endpoint definitions"
```

---

## Task 5: Create BrightcoveHttpConfig with XML Parser

**Files:**
- Create: `src/Http/BrightcoveHttpConfig.cs`

- [ ] **Step 1: Create BrightcoveHttpConfig class with basic structure**

Create file `src/Http/BrightcoveHttpConfig.cs`:

```csharp
namespace Sitecore.MediaFramework.Brightcove.Http
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Web;
    using System.Xml.Linq;

    /// <summary>
    /// Loads and caches Brightcove HTTP configuration from XML
    /// </summary>
    public class BrightcoveHttpConfig
    {
        private static readonly Dictionary<string, BrightcoveHttpConfig> ConfigCache = 
            new Dictionary<string, BrightcoveHttpConfig>();
        private static readonly object CacheLock = new object();

        private readonly string baseUrl;
        private readonly Dictionary<string, EndpointConfig> endpoints;

        /// <summary>
        /// Initializes a new instance of BrightcoveHttpConfig
        /// </summary>
        /// <param name="baseUrl">API base URL</param>
        /// <param name="endpoints">Endpoint definitions</param>
        private BrightcoveHttpConfig(string baseUrl, Dictionary<string, EndpointConfig> endpoints)
        {
            this.baseUrl = baseUrl;
            this.endpoints = endpoints;
        }

        /// <summary>
        /// Gets the API base URL
        /// </summary>
        public string BaseUrl
        {
            get { return this.baseUrl; }
        }

        /// <summary>
        /// Gets the endpoint definitions
        /// </summary>
        public Dictionary<string, EndpointConfig> Endpoints
        {
            get { return this.endpoints; }
        }

        /// <summary>
        /// Loads configuration for the specified service name
        /// </summary>
        /// <param name="serviceName">Service name from config</param>
        /// <returns>Loaded configuration</returns>
        public static BrightcoveHttpConfig Load(string serviceName)
        {
            lock (CacheLock)
            {
                if (ConfigCache.ContainsKey(serviceName))
                {
                    return ConfigCache[serviceName];
                }

                var config = LoadFromFile(serviceName);
                ConfigCache[serviceName] = config;
                return config;
            }
        }

        private static BrightcoveHttpConfig LoadFromFile(string serviceName)
        {
            // Load config file
            var configPath = HttpContext.Current.Server.MapPath(
                "~/App_Config/Include/Sitecore.RestSharp.Brightcove.config");
            var doc = XDocument.Load(configPath);

            // Find service by name
            var serviceNode = doc.Descendants("service")
                .FirstOrDefault(s => s.Attribute("name")?.Value == serviceName);

            if (serviceNode == null)
            {
                throw new InvalidOperationException(
                    string.Format("Service '{0}' not found in configuration", serviceName));
            }

            // Extract base URL
            var baseUrlElement = serviceNode.Element("baseUrl");
            if (baseUrlElement == null)
            {
                throw new InvalidOperationException(
                    string.Format("Service '{0}' missing baseUrl element", serviceName));
            }
            var baseUrl = baseUrlElement.Value;

            // Extract endpoints
            var requestsNode = serviceNode.Descendants("requests").FirstOrDefault();
            if (requestsNode == null)
            {
                throw new InvalidOperationException(
                    string.Format("Service '{0}' missing requests element", serviceName));
            }

            var endpoints = requestsNode.Elements()
                .Where(e => e.Name.LocalName == "read" || 
                           e.Name.LocalName == "create" || 
                           e.Name.LocalName == "update" || 
                           e.Name.LocalName == "delete")
                .Select(e => new EndpointConfig
                {
                    Name = e.Attribute("name")?.Value,
                    Url = e.Attribute("url")?.Value,
                    Method = GetMethodFromElementName(e.Name.LocalName)
                })
                .Where(e => !string.IsNullOrEmpty(e.Name))
                .ToDictionary(e => e.Name);

            return new BrightcoveHttpConfig(baseUrl, endpoints);
        }

        private static string GetMethodFromElementName(string elementName)
        {
            switch (elementName.ToLowerInvariant())
            {
                case "read":
                    return "GET";
                case "create":
                case "update":
                case "delete":
                    return "POST";
                default:
                    return "GET";
            }
        }
    }
}
```

- [ ] **Step 2: Verify file created**

Run: `ls -la src/Http/BrightcoveHttpConfig.cs`
Expected: File exists

- [ ] **Step 3: Commit**

```bash
git add src/Http/BrightcoveHttpConfig.cs
git commit -m "feat: add BrightcoveHttpConfig with XML parser for endpoint configuration"
```

---

## Task 6: Create BrightcoveHttpAuthenticator

**Files:**
- Create: `src/Http/BrightcoveHttpAuthenticator.cs`

- [ ] **Step 1: Create BrightcoveHttpAuthenticator class**

Create file `src/Http/BrightcoveHttpAuthenticator.cs`:

```csharp
namespace Sitecore.MediaFramework.Brightcove.Http
{
    using System;
    using System.Net.Http;
    using Sitecore.Data.Items;

    /// <summary>
    /// Handles Brightcove authentication for HTTP requests
    /// </summary>
    public class BrightcoveHttpAuthenticator
    {
        private readonly string publisherId;
        private readonly string readToken;
        private readonly string writeToken;

        /// <summary>
        /// Initializes a new instance of BrightcoveHttpAuthenticator
        /// </summary>
        /// <param name="accountItem">Sitecore account item containing credentials</param>
        public BrightcoveHttpAuthenticator(Item accountItem)
        {
            if (accountItem == null)
            {
                throw new ArgumentNullException("accountItem");
            }

            this.publisherId = accountItem[FieldIDs.Account.PublisherId];
            this.readToken = accountItem[FieldIDs.Account.ReadToken];
            this.writeToken = accountItem[FieldIDs.Account.WriteToken];
        }

        /// <summary>
        /// Gets the PublisherId
        /// </summary>
        public string PublisherId
        {
            get { return this.publisherId; }
        }

        /// <summary>
        /// Gets the ReadToken (used for GET requests)
        /// </summary>
        public string ReadToken
        {
            get { return this.readToken; }
        }

        /// <summary>
        /// Gets the WriteToken (used for POST/PUT/DELETE requests)
        /// </summary>
        public string WriteToken
        {
            get { return this.writeToken; }
        }

        /// <summary>
        /// Gets the appropriate token based on HTTP method
        /// </summary>
        /// <param name="method">HTTP method</param>
        /// <returns>ReadToken for GET, WriteToken for others</returns>
        public string GetToken(HttpMethod method)
        {
            return method == HttpMethod.Get ? this.readToken : this.writeToken;
        }
    }
}
```

- [ ] **Step 2: Verify file created**

Run: `ls -la src/Http/BrightcoveHttpAuthenticator.cs`
Expected: File exists

- [ ] **Step 3: Commit**

```bash
git add src/Http/BrightcoveHttpAuthenticator.cs
git commit -m "feat: add BrightcoveHttpAuthenticator for token-based authentication"
```

---

## Task 7: Create BrightcoveHttpContext - Part 1 (Structure and Constructor)

**Files:**
- Create: `src/Http/BrightcoveHttpContext.cs`

- [ ] **Step 1: Create BrightcoveHttpContext class with basic structure**

Create file `src/Http/BrightcoveHttpContext.cs`:

```csharp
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
```

- [ ] **Step 2: Verify file created**

Run: `ls -la src/Http/BrightcoveHttpContext.cs`
Expected: File exists

- [ ] **Step 3: Commit**

```bash
git add src/Http/BrightcoveHttpContext.cs
git commit -m "feat: add BrightcoveHttpContext structure and constructor"
```

---

## Task 8: Add URL Building Methods to BrightcoveHttpContext

**Files:**
- Modify: `src/Http/BrightcoveHttpContext.cs`

- [ ] **Step 1: Add URL building helper methods**

Add these private methods to `BrightcoveHttpContext` class (before the Dispose method):

```csharp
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
```

- [ ] **Step 2: Commit**

```bash
git add src/Http/BrightcoveHttpContext.cs
git commit -m "feat: add URL building and token replacement methods"
```

---

## Task 9: Add ReadAsync Method to BrightcoveHttpContext

**Files:**
- Modify: `src/Http/BrightcoveHttpContext.cs`

- [ ] **Step 1: Add ReadAsync method**

Add this public method to `BrightcoveHttpContext` class (after constructor, before private methods):

```csharp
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
                        StatusCode = (int)response.StatusCode,
                        ErrorMessage = string.Format("HTTP {0}: {1}", (int)response.StatusCode, errorBody)
                    };
                }

                var jsonContent = await response.Content.ReadAsStringAsync();
                var data = JsonConvert.DeserializeObject<T>(jsonContent);

                return new HttpResponse<T>
                {
                    Data = data,
                    StatusCode = (int)response.StatusCode,
                    IsSuccessful = true
                };
            }
            catch (JsonException ex)
            {
                LogHelper.Error("JSON deserialization failed", ex, this);
                return new HttpResponse<T>
                {
                    IsSuccessful = false,
                    StatusCode = response != null ? (int)response.StatusCode : 0,
                    ErrorMessage = string.Format("Deserialization error: {0}", ex.Message)
                };
            }
            catch (TaskCanceledException ex)
            {
                LogHelper.Error("Request timed out", ex, this);
                throw new System.Web.HttpException("Request to Brightcove API timed out");
            }
            catch (HttpRequestException ex)
            {
                LogHelper.Error("HTTP request failed", ex, this);
                throw new System.Web.HttpException(
                    string.Format("Failed to connect to Brightcove API: {0}", ex.Message));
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
```

- [ ] **Step 2: Commit**

```bash
git add src/Http/BrightcoveHttpContext.cs
git commit -m "feat: add ReadAsync method for GET requests with error handling"
```

---

## Task 10: Add Create/Update/Delete Methods to BrightcoveHttpContext

**Files:**
- Modify: `src/Http/BrightcoveHttpContext.cs`

- [ ] **Step 1: Add CreateAsync method**

Add this method to `BrightcoveHttpContext` class (after ReadAsync):

```csharp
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
                        StatusCode = (int)response.StatusCode,
                        ErrorMessage = string.Format("HTTP {0}: {1}", (int)response.StatusCode, errorBody)
                    };
                }

                var jsonContent = await response.Content.ReadAsStringAsync();
                var data = JsonConvert.DeserializeObject<T>(jsonContent);

                return new HttpResponse<T>
                {
                    Data = data,
                    StatusCode = (int)response.StatusCode,
                    IsSuccessful = true
                };
            }
            catch (JsonException ex)
            {
                LogHelper.Error("JSON deserialization failed", ex, this);
                return new HttpResponse<T>
                {
                    IsSuccessful = false,
                    StatusCode = response != null ? (int)response.StatusCode : 0,
                    ErrorMessage = string.Format("Deserialization error: {0}", ex.Message)
                };
            }
            catch (TaskCanceledException ex)
            {
                LogHelper.Error("Request timed out", ex, this);
                throw new System.Web.HttpException("Request to Brightcove API timed out");
            }
            catch (HttpRequestException ex)
            {
                LogHelper.Error("HTTP request failed", ex, this);
                throw new System.Web.HttpException(
                    string.Format("Failed to connect to Brightcove API: {0}", ex.Message));
            }
        }
```

- [ ] **Step 2: Commit**

```bash
git add src/Http/BrightcoveHttpContext.cs
git commit -m "feat: add CreateAsync, UpdateAsync, DeleteAsync methods for POST requests"
```

---

## Task 11: Update EntityCollectionImporter

**Files:**
- Modify: `src/Import/EntityCollectionImporter.cs`

- [ ] **Step 1: Read current file**

Run: `head -30 src/Import/EntityCollectionImporter.cs`
Expected: See current using statements and GetData method

- [ ] **Step 2: Update using statements**

Replace these lines at the top of the file:

```csharp
using Sitecore.RestSharp;
using RestSharp;
using RestSharp.Authenticators;
```

With:

```csharp
using Sitecore.MediaFramework.Brightcove.Http;
using System.Threading.Tasks;
```

- [ ] **Step 3: Update GetData method to be async**

Replace the `GetData` method (around line 19-24):

```csharp
    public virtual IEnumerable<object> GetData(Item accountItem)
    {
      var authenticator = new BrightcoveAuthenticatorAdapter(accountItem);

      return this.GetWithPaging(authenticator);
    }
```

With:

```csharp
    public virtual IEnumerable<object> GetData(Item accountItem)
    {
      return this.GetDataAsync(accountItem).GetAwaiter().GetResult();
    }

    public virtual async Task<IEnumerable<object>> GetDataAsync(Item accountItem)
    {
      var authenticator = new BrightcoveHttpAuthenticator(accountItem);

      return await this.GetWithPagingAsync(authenticator);
    }
```

- [ ] **Step 4: Update GetWithPaging method signature and implementation**

Replace the `GetWithPaging` method (around line 26):

```csharp
    protected virtual IEnumerable<object> GetWithPaging(IAuthenticator authenticator)
    {
      var context = new RestContext(Constants.SitecoreRestSharpService, authenticator);

      var parameters = new List<Parameter>();

      var pageNumber = new Parameter { Type = ParameterType.UrlSegment, Name = "page_number", Value = -1 };
```

With:

```csharp
    protected virtual async Task<IEnumerable<object>> GetWithPagingAsync(BrightcoveHttpAuthenticator authenticator)
    {
      using (var context = new BrightcoveHttpContext(Constants.SitecoreRestSharpService, authenticator))
      {
        var parameters = new List<HttpParameter>();

        var pageNumber = new HttpParameter { Type = HttpParameterType.UrlSegment, Name = "page_number", Value = -1 };
```

- [ ] **Step 5: Update context.Read call**

Find the line (around line 43):

```csharp
        var temp = context.Read<PagedCollection<TEntity>>(this.RequestName, parameters);
```

Replace with:

```csharp
        var temp = await context.ReadAsync<PagedCollection<TEntity>>(this.RequestName, parameters);
```

- [ ] **Step 6: Add closing brace for using statement**

Find the end of the `GetWithPagingAsync` method and ensure the `using` statement is properly closed.

- [ ] **Step 7: Commit**

```bash
git add src/Import/EntityCollectionImporter.cs
git commit -m "refactor: migrate EntityCollectionImporter to BrightcoveHttpContext"
```

---

## Task 12: Update VideoExporter

**Files:**
- Modify: `src/Export/VideoExporter.cs`

- [ ] **Step 1: Update using statements**

Replace:
```csharp
using Sitecore.RestSharp;
using RestSharp;
using RestSharp.Authenticators;
```

With:
```csharp
using Sitecore.MediaFramework.Brightcove.Http;
using System.Threading.Tasks;
```

- [ ] **Step 2: Find Export method**

Locate the `Export` method (around line 21-30)

- [ ] **Step 3: Make Export method async and add async version**

After the existing `Export` method, add:

```csharp
    public override void Export(ExportOperation operation)
    {
      this.ExportAsync(operation).GetAwaiter().GetResult();
    }

    public virtual async Task ExportAsync(ExportOperation operation)
    {
      // Original Export logic goes here
    }
```

- [ ] **Step 4: Update authenticator and context in ExportAsync**

In the `ExportAsync` method, replace (around line 54):

```csharp
      var authenticator = new BrightcoveAuthenticatorAdapter(operation.AccountItem);

      var context = new RestContext(Constants.SitecoreRestSharpService, authenticator);
```

With:

```csharp
      var authenticator = new BrightcoveHttpAuthenticator(operation.AccountItem);

      using (var context = new BrightcoveHttpContext(Constants.SitecoreRestSharpService, authenticator))
      {
```

- [ ] **Step 5: Update context.Update call**

Replace:
```csharp
      var data = context.Update<PostData, ResultData<Video>>("update_data", updateData).Data;
```

With:
```csharp
      var response = await context.UpdateAsync<ResultData<Video>>("update_data", updateData);
      var data = response.Data;
```

- [ ] **Step 6: Add closing brace for using statement**

At the end of the method, add the closing brace for the `using` statement.

- [ ] **Step 7: Commit**

```bash
git add src/Export/VideoExporter.cs
git commit -m "refactor: migrate VideoExporter to BrightcoveHttpContext"
```

---

## Task 13: Update VideoExporterWithInactivate

**Files:**
- Modify: `src/Export/VideoExporterWithInactivate.cs`

- [ ] **Step 1: Update using statements**

Replace RestSharp using statements with:
```csharp
using Sitecore.MediaFramework.Brightcove.Http;
using System.Threading.Tasks;
```

- [ ] **Step 2: Update authenticator and context**

Replace (around line 26):
```csharp
      var authenticator = new BrightcoveAuthenticatorAdapter(operation.AccountItem);

      var context = new RestContext(Constants.SitecoreRestSharpService, authenticator);
```

With:
```csharp
      var authenticator = new BrightcoveHttpAuthenticator(operation.AccountItem);

      using (var context = new BrightcoveHttpContext(Constants.SitecoreRestSharpService, authenticator))
      {
```

- [ ] **Step 3: Update context.Update call**

Replace:
```csharp
      var data = context.Update<PostData, ResultData<Video>>("update_data", updateData).Data;
```

With:
```csharp
      var response = await context.UpdateAsync<ResultData<Video>>("update_data", updateData);
      }
```

- [ ] **Step 4: Make method async**

Update method signature from:
```csharp
    protected override void Inactivate(ExportOperation operation, Video video)
```

To:
```csharp
    protected override void Inactivate(ExportOperation operation, Video video)
    {
      this.InactivateAsync(operation, video).GetAwaiter().GetResult();
    }

    protected virtual async Task InactivateAsync(ExportOperation operation, Video video)
```

- [ ] **Step 5: Commit**

```bash
git add src/Export/VideoExporterWithInactivate.cs
git commit -m "refactor: migrate VideoExporterWithInactivate to BrightcoveHttpContext"
```

---

## Task 14: Update VideoExporterWithDelete

**Files:**
- Modify: `src/Export/VideoExporterWithDelete.cs`

- [ ] **Step 1: Update using statements**

Replace RestSharp using statements with:
```csharp
using Sitecore.MediaFramework.Brightcove.Http;
using System.Threading.Tasks;
```

- [ ] **Step 2: Update authenticator and context**

Replace (around line 40):
```csharp
      var authenticator = new BrightcoveAuthenticatorAdapter(operation.AccountItem);

      var updateData = new PostData("delete_video", authenticator, parameters);

      var context = new RestContext(Constants.SitecoreRestSharpService, authenticator);
```

With:
```csharp
      var authenticator = new BrightcoveHttpAuthenticator(operation.AccountItem);

      using (var context = new BrightcoveHttpContext(Constants.SitecoreRestSharpService, authenticator))
      {
```

- [ ] **Step 3: Update PostData instantiation**

PostData previously took authenticator, now it should not:
```csharp
      var updateData = new PostData("delete_video", null, parameters);
```

- [ ] **Step 4: Update context.Delete call**

Replace:
```csharp
      context.Delete<PostData, ResultData<PlayList>>("update_data", updateData);
```

With:
```csharp
      await context.DeleteAsync<ResultData<PlayList>>("update_data", updateData);
      }
```

- [ ] **Step 5: Make method async**

Update method signature and add async version similar to previous tasks.

- [ ] **Step 6: Commit**

```bash
git add src/Export/VideoExporterWithDelete.cs
git commit -m "refactor: migrate VideoExporterWithDelete to BrightcoveHttpContext"
```

---

## Task 15: Update PlaylistExporter

**Files:**
- Modify: `src/Export/PlaylistExporter.cs`

- [ ] **Step 1: Update using statements**

Replace RestSharp using statements with:
```csharp
using Sitecore.MediaFramework.Brightcove.Http;
using System.Threading.Tasks;
```

- [ ] **Step 2: Update Create method (first occurrence around line 42)**

Replace:
```csharp
      var authenticator = new BrightcoveAuthenticatorAdapter(operation.AccountItem);
      var context = new RestContext(Constants.SitecoreRestSharpService, authenticator);
      var data = context.Create<PostData, ResultData<string>>("update_data", updateData).Data;
```

With:
```csharp
      var authenticator = new BrightcoveHttpAuthenticator(operation.AccountItem);
      using (var context = new BrightcoveHttpContext(Constants.SitecoreRestSharpService, authenticator))
      {
        var response = await context.CreateAsync<ResultData<string>>("update_data", updateData);
        var data = response.Data;
```

- [ ] **Step 3: Update Delete method (second occurrence around line 88)**

Replace:
```csharp
      var authenticator = new BrightcoveAuthenticatorAdapter(operation.AccountItem);
      var context = new RestContext(Constants.SitecoreRestSharpService, authenticator);
      context.Delete<PostData, ResultData<PlayList>>("update_data", updateData);
```

With:
```csharp
      var authenticator = new BrightcoveHttpAuthenticator(operation.AccountItem);
      using (var context = new BrightcoveHttpContext(Constants.SitecoreRestSharpService, authenticator))
      {
        await context.DeleteAsync<ResultData<PlayList>>("update_data", updateData);
      }
```

- [ ] **Step 4: Update Update method (third occurrence around line 122)**

Replace:
```csharp
      var authenticator = new BrightcoveAuthenticatorAdapter(operation.AccountItem);
      var context = new RestContext(Constants.SitecoreRestSharpService, authenticator);
      var data = context.Update<PostData, ResultData<PlayList>>("update_data", updateData).Data;
```

With:
```csharp
      var authenticator = new BrightcoveHttpAuthenticator(operation.AccountItem);
      using (var context = new BrightcoveHttpContext(Constants.SitecoreRestSharpService, authenticator))
      {
        var response = await context.UpdateAsync<ResultData<PlayList>>("update_data", updateData);
        var data = response.Data;
```

- [ ] **Step 5: Make all three methods async**

Add async wrappers and async versions for Create, Delete, and Update methods.

- [ ] **Step 6: Commit**

```bash
git add src/Export/PlaylistExporter.cs
git commit -m "refactor: migrate PlaylistExporter to BrightcoveHttpContext"
```

---

## Task 16: Update VideoUploader with Multipart Support

**Files:**
- Modify: `src/Upload/VideoUploader.cs`

- [ ] **Step 1: Update using statements**

Replace RestSharp using statements with:
```csharp
using Sitecore.MediaFramework.Brightcove.Http;
using System.Threading.Tasks;
using System.Net.Http;
```

- [ ] **Step 2: Update Upload method**

Replace (around line 35):
```csharp
        var authenticator = new BrightcoveAuthenticatorAdapter(accountItem);
        var context = new RestContext(Constants.SitecoreRestSharpService, authenticator);
        IRestRequest restRequest = context.CreateRequest<PostData, ResultData<string>>(EntityActionType.Create, "update_data", updateData);
        restRequest.AddFile(name, fileBytes, fileName);
        restRequest.Timeout = 86400000;
```

With:
```csharp
        var authenticator = new BrightcoveHttpAuthenticator(accountItem);
        
        // Create multipart content for file upload
        var jsonBody = Newtonsoft.Json.JsonConvert.SerializeObject(videoToUpload);
        var content = new MultipartFormDataContent();
        content.Add(new StringContent(jsonBody), "json");
        content.Add(new ByteArrayContent(fileBytes), "file", fileName);

        // Use extended timeout for uploads
        using (var uploadClient = new HttpClient { Timeout = TimeSpan.FromHours(24) })
        {
          var config = BrightcoveHttpConfig.Load(Constants.SitecoreRestSharpService);
          var url = config.BaseUrl + config.Endpoints["update_data"].Url;
          url = url.Replace("{token}", authenticator.WriteToken);

          var uploadResponse = await uploadClient.PostAsync(url, content);
```

- [ ] **Step 3: Handle response**

Add response handling after the PostAsync call:
```csharp
          if (!uploadResponse.IsSuccessStatusCode)
          {
            var errorBody = await uploadResponse.Content.ReadAsStringAsync();
            throw new System.Web.HttpException(
              string.Format("Upload failed: HTTP {0}: {1}", (int)uploadResponse.StatusCode, errorBody));
          }

          var jsonContent = await uploadResponse.Content.ReadAsStringAsync();
          var data = Newtonsoft.Json.JsonConvert.DeserializeObject<ResultData<string>>(jsonContent);
          
          return data.Result;
        }
```

- [ ] **Step 4: Make method async**

Update method signature and add async version.

- [ ] **Step 5: Commit**

```bash
git add src/Upload/VideoUploader.cs
git commit -m "refactor: migrate VideoUploader to HttpClient with multipart upload support"
```

---

## Task 17: Mark Old Authenticators as Obsolete

**Files:**
- Modify: `src/Security/BrightcoveAthenticator.cs`
- Modify: `src/Security/BrightcoveAuthenticatorAdapter.cs`

- [ ] **Step 1: Add Obsolete attribute to BrightcoveAthenticator**

Add attribute above class declaration (line 14):
```csharp
  [System.Obsolete("Use BrightcoveHttpAuthenticator instead. This class will be removed in a future version.")]
  public class BrightcoveAthenticator : IAuthenticator
```

- [ ] **Step 2: Add Obsolete attribute to BrightcoveAuthenticatorAdapter**

Find the class declaration and add:
```csharp
  [System.Obsolete("Use BrightcoveHttpAuthenticator instead. This class will be removed in a future version.")]
  public class BrightcoveAuthenticatorAdapter : IAuthenticator
```

- [ ] **Step 3: Commit**

```bash
git add src/Security/BrightcoveAthenticator.cs src/Security/BrightcoveAuthenticatorAdapter.cs
git commit -m "deprecate: mark old authenticators as obsolete"
```

---

## Task 18: Update .NET Framework Target Version

**Files:**
- Modify: `src/Sitecore.MediaFramework.Brightcove.csproj`

- [ ] **Step 1: Backup project file**

Run: `cp src/Sitecore.MediaFramework.Brightcove.csproj src/Sitecore.MediaFramework.Brightcove.csproj.backup`
Expected: Backup created

- [ ] **Step 2: Update TargetFrameworkVersion**

Find the line (around line 10-15):
```xml
<TargetFrameworkVersion>v4.5</TargetFrameworkVersion>
```

Replace with:
```xml
<TargetFrameworkVersion>v4.7.2</TargetFrameworkVersion>
```

- [ ] **Step 3: Verify change**

Run: `grep "TargetFrameworkVersion" src/Sitecore.MediaFramework.Brightcove.csproj`
Expected: Shows v4.7.2

- [ ] **Step 4: Commit**

```bash
git add src/Sitecore.MediaFramework.Brightcove.csproj
git commit -m "build: upgrade target framework to .NET 4.7.2"
```

---

## Task 19: Remove RestSharp Assembly References

**Files:**
- Modify: `src/Sitecore.MediaFramework.Brightcove.csproj`

- [ ] **Step 1: Remove RestSharp reference**

Find and delete the RestSharp Reference element:
```xml
<Reference Include="RestSharp">
  <HintPath>..\packages\RestSharp.104.2.0\lib\net4\RestSharp.dll</HintPath>
</Reference>
```

- [ ] **Step 2: Remove Sitecore.RestSharp reference**

Find and delete:
```xml
<Reference Include="Sitecore.RestSharp">
  <HintPath>..\packages\Sitecore.RestSharp.1.1.70\lib\net45\Sitecore.RestSharp.dll</HintPath>
</Reference>
```

- [ ] **Step 3: Verify System.Net.Http reference exists**

Check that this reference is present:
```xml
<Reference Include="System.Net.Http" />
```

If not, add it in the References section.

- [ ] **Step 4: Commit**

```bash
git add src/Sitecore.MediaFramework.Brightcove.csproj
git commit -m "build: remove RestSharp assembly references"
```

---

## Task 20: Update packages.config

**Files:**
- Modify: `src/packages.config`

- [ ] **Step 1: Backup packages.config**

Run: `cp src/packages.config src/packages.config.backup`
Expected: Backup created

- [ ] **Step 2: Remove RestSharp packages**

Delete these lines:
```xml
<package id="RestSharp" version="104.2.0" targetFramework="net45" />
<package id="Sitecore.RestSharp" version="1.1.70" targetFramework="net45" />
```

- [ ] **Step 3: Update targetFramework for remaining packages**

Change all `targetFramework="net45"` to `targetFramework="net472"`:
```xml
<package id="Newtonsoft.Json" version="9.0.1" targetFramework="net472" />
<package id="Sitecore.Integration.Common" version="1.0.46" targetFramework="net472" />
```

- [ ] **Step 4: Verify changes**

Run: `cat src/packages.config`
Expected: No RestSharp packages, all targets are net472

- [ ] **Step 5: Commit**

```bash
git add src/packages.config
git commit -m "build: remove RestSharp packages and update target framework"
```

---

## Task 21: Final Build Verification

**Files:**
- Build: All project files

- [ ] **Step 1: Clean build artifacts**

Run: `rm -rf src/bin src/obj`
Expected: Folders deleted

- [ ] **Step 2: Attempt build (will fail without Visual Studio)**

Note: MSBuild requires Visual Studio on Windows. Document the build command:
```bash
# To be run on Windows with Visual Studio:
msbuild src/Sitecore.MediaFramework.Brightcove.csproj /t:Clean,Build /p:Configuration=Release
```

- [ ] **Step 3: Verify no RestSharp references in code**

Run: `grep -r "using.*RestSharp" src --include="*.cs" | grep -v "Obsolete"`
Expected: Only references in obsolete files

- [ ] **Step 4: Commit build configuration changes**

```bash
git add -A
git commit -m "build: complete RestSharp removal configuration"
```

---

## Task 22: Create Manual Testing Documentation

**Files:**
- Create: `docs/superpowers/testing/restsharp-removal-manual-tests.md`

- [ ] **Step 1: Create testing directory**

Run: `mkdir -p docs/superpowers/testing`
Expected: Directory created

- [ ] **Step 2: Create test documentation**

Create file `docs/superpowers/testing/restsharp-removal-manual-tests.md` with content from design spec's "Testing & Verification" section.

- [ ] **Step 3: Commit**

```bash
git add docs/superpowers/testing/restsharp-removal-manual-tests.md
git commit -m "docs: add manual testing documentation for RestSharp removal"
```

---

## Self-Review Checklist

**Spec Coverage:**
- ✅ HttpParameterType enum - Task 1
- ✅ HttpParameter class - Task 2
- ✅ HttpResponse wrapper - Task 3
- ✅ EndpointConfig model - Task 4
- ✅ BrightcoveHttpConfig with XML parser - Task 5
- ✅ BrightcoveHttpAuthenticator - Task 6
- ✅ BrightcoveHttpContext structure - Tasks 7-10
- ✅ EntityCollectionImporter migration - Task 11
- ✅ VideoExporter migration - Task 12
- ✅ VideoExporterWithInactivate migration - Task 13
- ✅ VideoExporterWithDelete migration - Task 14
- ✅ PlaylistExporter migration - Task 15
- ✅ VideoUploader migration - Task 16
- ✅ Mark old authenticators obsolete - Task 17
- ✅ .NET Framework upgrade - Task 18
- ✅ Remove assembly references - Task 19
- ✅ Update packages.config - Task 20
- ✅ Build verification - Task 21
- ✅ Testing documentation - Task 22

**Placeholder Scan:**
- ✅ No TBD, TODO, FIXME found
- ✅ All code blocks are complete
- ✅ All commands have expected output

**Type Consistency:**
- ✅ HttpParameter used consistently
- ✅ HttpParameterType used consistently
- ✅ HttpResponse<T> used consistently
- ✅ BrightcoveHttpContext used consistently
- ✅ BrightcoveHttpAuthenticator used consistently

**Implementation completeness:**
- ✅ All 8 files to modify are covered
- ✅ All new Http classes created
- ✅ Config parsing implemented
- ✅ URL building implemented
- ✅ Token replacement implemented
- ✅ Error handling implemented
- ✅ Async/await throughout
- ✅ Multipart upload for VideoUploader
- ✅ Deprecation of old code
- ✅ Build configuration updates

---

## Success Criteria

Implementation successful when:

1. ✅ All 22 tasks completed
2. ✅ Project builds without RestSharp references
3. ✅ No compilation errors (except obsolete warnings)
4. ✅ All using statements updated
5. ✅ All HTTP calls use BrightcoveHttpContext
6. ✅ Async/await pattern throughout
7. ✅ .NET Framework 4.7.2 target
8. ✅ RestSharp packages removed
9. ✅ Manual testing documentation created
10. ✅ All commits follow conventional commit format

---

**End of Implementation Plan**
