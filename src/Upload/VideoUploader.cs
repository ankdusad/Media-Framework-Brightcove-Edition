namespace Sitecore.MediaFramework.Brightcove.Upload
{
  using System;
  using System.Collections.Specialized;
  using System.Globalization;
  using System.IO;
  using System.Net.Http;
  using System.Text;
  using System.Threading.Tasks;
  using Newtonsoft.Json;

  using Sitecore.MediaFramework.Diagnostics;

  using Sitecore.Data.Items;
  using Sitecore.MediaFramework.Brightcove.Entities;
  using Sitecore.MediaFramework.Brightcove.Http;
  using Sitecore.MediaFramework.Upload;

  public class VideoUploader : UploadExecuterBase
  {
    protected override object UploadInternal(NameValueCollection parameters, byte[] fileBytes, Item accountItem)
    {
      return this.UploadInternalAsync(parameters, fileBytes, accountItem).GetAwaiter().GetResult();
    }

    protected virtual async Task<object> UploadInternalAsync(NameValueCollection parameters, byte[] fileBytes, Item accountItem)
    {
      try
      {
        var fileName = this.GetFileName(parameters);
        string name = Path.GetFileNameWithoutExtension(fileName);

        var videoToUpload = new VideoToUpload
        {
          Name = name,
          ShortDescription = name,
          StartDate = ((long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds).ToString(CultureInfo.InvariantCulture)
        };

        var authenticator = new BrightcoveHttpAuthenticator(accountItem);

        var config = BrightcoveHttpConfig.Load(Constants.SitecoreRestSharpService);
        if (!config.Endpoints.ContainsKey("update_data"))
        {
          throw new InvalidOperationException("Endpoint 'update_data' not found in configuration");
        }

        var endpoint = config.Endpoints["update_data"];
        var url = config.BaseUrl + endpoint.Url;

        // Build the PostData JSON
        var postData = new
        {
          method = "create_video",
          @params = new
          {
            token = authenticator.WriteToken,
            video = videoToUpload
          }
        };

        var jsonContent = JsonConvert.SerializeObject(postData);

        // Create multipart form content
        using (var httpClient = new HttpClient { Timeout = TimeSpan.FromHours(24) })
        using (var content = new MultipartFormDataContent())
        {
          // Add JSON part
          var jsonStringContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");
          content.Add(jsonStringContent, "json");

          // Add file part
          var fileContent = new ByteArrayContent(fileBytes);
          fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
          content.Add(fileContent, "file", fileName);

          LogHelper.Debug(string.Format("POST (multipart) {0}", url), this);

          var response = await httpClient.PostAsync(url, content);

          if (!response.IsSuccessStatusCode)
          {
            var errorBody = await response.Content.ReadAsStringAsync();
            LogHelper.Error(
              string.Format("Upload failed - HTTP {0}: {1}", (int)response.StatusCode, errorBody),
              this);
            return null;
          }

          var responseContent = await response.Content.ReadAsStringAsync();
          var resultData = JsonConvert.DeserializeObject<ResultData<string>>(responseContent);

          if (resultData != null && !string.IsNullOrEmpty(resultData.Result))
          {
            return new Video { Id = resultData.Result, Name = name };
          }

          return null;
        }
      }
      catch (Exception ex)
      {
        LogHelper.Error("Brightcove Upload is failed", this, ex);
        return null;
      }
    }
  }
}
