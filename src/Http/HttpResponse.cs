using System.Net;

namespace Sitecore.MediaFramework.Brightcove.Http
{
  /// <summary>
  /// Generic HTTP response wrapper
  /// </summary>
  /// <typeparam name="T">Response data type</typeparam>
  public class HttpResponse<T>
  {
    /// <summary>
    /// Deserialized response data
    /// </summary>
    public T Data { get; set; }

    /// <summary>
    /// HTTP status code
    /// </summary>
    public HttpStatusCode StatusCode { get; set; }

    /// <summary>
    /// Whether the request succeeded (2xx status)
    /// </summary>
    public bool IsSuccessful { get; set; }

    /// <summary>
    /// Error message if request failed
    /// </summary>
    public string ErrorMessage { get; set; }
  }
}
