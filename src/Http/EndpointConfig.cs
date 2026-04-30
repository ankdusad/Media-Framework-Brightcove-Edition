namespace Sitecore.MediaFramework.Brightcove.Http
{
  /// <summary>
  /// Configuration for a single HTTP endpoint from XML
  /// </summary>
  public class EndpointConfig
  {
    /// <summary>
    /// Endpoint name (e.g., "read_page", "create_video")
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// URL template with optional {token} placeholders
    /// </summary>
    public string Url { get; set; }

    /// <summary>
    /// HTTP method (GET, POST, PUT, DELETE)
    /// </summary>
    public string Method { get; set; }
  }
}
