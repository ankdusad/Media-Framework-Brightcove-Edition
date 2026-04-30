namespace Sitecore.MediaFramework.Brightcove.Security
{
  using System;
  using System.Collections.Generic;
  using System.IO;
  using System.Linq;
  using System.Text;
  using Sitecore.Data.Items;

  /// <summary>
  /// Handles Brightcove authentication without RestSharp dependencies
  /// </summary>
  public class BrightcoveAuthenticationHandler
  {
    private const string BOUNDARY_PREFIX = "-------------------------------";

    private readonly string publisherId;
    private readonly string readToken;
    private readonly string writeToken;

    /// <summary>
    /// Initializes a new instance of BrightcoveAuthenticationHandler
    /// </summary>
    /// <param name="accountItem">Sitecore account item containing credentials</param>
    public BrightcoveAuthenticationHandler(Item accountItem)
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
    /// Gets the ReadToken
    /// </summary>
    public string ReadToken
    {
      get { return this.readToken; }
    }

    /// <summary>
    /// Gets the WriteToken
    /// WARNING: Contains sensitive authentication data - avoid logging
    /// </summary>
    public string WriteToken
    {
      get { return this.writeToken; }
    }

    /// <summary>
    /// Gets the appropriate authentication token based on HTTP method
    /// </summary>
    /// <param name="isGetRequest">True if GET request, false for POST/PUT</param>
    /// <returns>ReadToken for GET, WriteToken for POST/PUT</returns>
    public string GetAuthToken(bool isGetRequest)
    {
      return isGetRequest ? this.readToken : this.writeToken;
    }

    /// <summary>
    /// Builds multipart/form-data content for POST/PUT requests
    /// </summary>
    /// <param name="jsonBody">JSON body content</param>
    /// <param name="files">File attachments</param>
    /// <param name="contentType">Output: Content-Type header value</param>
    /// <returns>Multipart content as byte array or string</returns>
    public object BuildMultipartContent(string jsonBody, IEnumerable<FileAttachment> files, out string contentType)
    {
      string boundary = Guid.NewGuid().ToString("N");
      contentType = "multipart/form-data; boundary=" + BOUNDARY_PREFIX + boundary;

      var fileList = files != null ? files.ToList() : new List<FileAttachment>();

      if (fileList.Count == 0)
      {
        // No files - return string
        string content = GetMultipart(boundary, jsonBody) + GetFooter(boundary);
        return content;
      }
      else
      {
        // Has files - return byte array
        using (MemoryStream ms = new MemoryStream())
        {
          WriteStringTo(ms, GetMultipart(boundary, jsonBody));

          foreach (var file in fileList)
          {
            WriteStringTo(ms, GetMultipartFileHeader(boundary, file.FileName));
            ms.Write(file.Content, 0, file.Content.Length);
            WriteStringTo(ms, "\r\n\r\n");
          }

          WriteStringTo(ms, GetFooter(boundary));

          return ms.ToArray();
        }
      }
    }

    private static void WriteStringTo(Stream stream, string toWrite)
    {
      byte[] bytes = Encoding.UTF8.GetBytes(toWrite);
      stream.Write(bytes, 0, bytes.Length);
    }

    private static string GetFooter(string boundary)
    {
      return string.Format(BOUNDARY_PREFIX + "{0}--\r\n", boundary);
    }

    private static string GetMultipart(string boundary, string value)
    {
      return string.Format(BOUNDARY_PREFIX + "{0}\r\nContent-Disposition: form-data; name=\"json\"\r\n\r\n{1}\r\n\r\n", boundary, value);
    }

    private static string GetMultipartFileHeader(string boundary, string fileName)
    {
      // Sanitize filename to prevent injection
      string sanitizedFileName = fileName.Replace("\"", "").Replace("\r", "").Replace("\n", "");
      return string.Format(BOUNDARY_PREFIX + "{0}\r\nContent-Disposition: form-data; name=\"file\"; filename=\"{1}\";\r\nContent-Type: application/octet-stream\r\n\r\n", boundary, sanitizedFileName);
    }
  }
}
