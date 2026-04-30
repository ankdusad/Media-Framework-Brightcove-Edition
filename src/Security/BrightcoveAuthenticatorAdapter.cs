namespace Sitecore.MediaFramework.Brightcove.Security
{
  using System.Collections.Generic;
  using System.Linq;
  using Sitecore.Data.Items;
  using RestSharp;
  using RestSharp.Authenticators;

  /// <summary>
  /// Adapter implementing IAuthenticator using BrightcoveAuthenticationHandler
  /// </summary>
  [System.Obsolete("Use BrightcoveHttpAuthenticator instead")]
  public class BrightcoveAuthenticatorAdapter : IAuthenticator
  {
    private readonly BrightcoveAuthenticationHandler handler;

    /// <summary>
    /// Initializes a new instance of BrightcoveAuthenticatorAdapter
    /// </summary>
    /// <param name="accountItem">Sitecore account item containing credentials</param>
    public BrightcoveAuthenticatorAdapter(Item accountItem)
    {
      this.handler = new BrightcoveAuthenticationHandler(accountItem);
    }

    /// <summary>
    /// Gets the PublisherId
    /// </summary>
    public string PublishedId
    {
      get { return this.handler.PublisherId; }
    }

    /// <summary>
    /// Gets the ReadToken
    /// </summary>
    public string ReadToken
    {
      get { return this.handler.ReadToken; }
    }

    /// <summary>
    /// Gets the WriteToken
    /// </summary>
    public string WriteToken
    {
      get { return this.handler.WriteToken; }
    }

    /// <summary>
    /// Authenticates the REST request using Brightcove tokens
    /// </summary>
    /// <param name="client">REST client</param>
    /// <param name="request">REST request to authenticate</param>
    public virtual void Authenticate(IRestClient client, IRestRequest request)
    {
      bool isGetRequest = request.Method == Method.GET;

      if (isGetRequest)
      {
        // GET requests: add token to URL segments
        request.AddUrlSegment("token", this.handler.ReadToken);
      }
      else
      {
        // POST/PUT requests: wrap body in multipart/form-data
        var body = request.Parameters.FirstOrDefault(p => p.Type == ParameterType.RequestBody);

        if (body != null && body.Value != null)
        {
          // Extract files from request
          List<FileAttachment> files = new List<FileAttachment>();
          foreach (var file in request.Files)
          {
            byte[] fileBytes;
            using (System.IO.MemoryStream ms = new System.IO.MemoryStream())
            {
              file.Writer(ms);
              fileBytes = ms.ToArray();
            }

            files.Add(new FileAttachment
            {
              Content = fileBytes,
              FileName = file.FileName,
              ParameterName = file.Name
            });
          }

          // Build multipart content
          string contentType;
          object multipartContent = this.handler.BuildMultipartContent(
            body.Value.ToString(),
            files,
            out contentType
          );

          // Update body parameter
          body.Name = contentType;
          body.Value = multipartContent;

          // Clear files collection (already included in body)
          request.Files.Clear();
        }
      }
    }
  }
}
