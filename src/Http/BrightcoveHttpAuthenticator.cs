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
