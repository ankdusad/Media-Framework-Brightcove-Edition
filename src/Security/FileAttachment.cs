namespace Sitecore.MediaFramework.Brightcove.Security
{
  /// <summary>
  /// Represents a file attachment without RestSharp dependencies
  /// </summary>
  public class FileAttachment
  {
    /// <summary>
    /// Gets or sets the file content bytes
    /// </summary>
    public byte[] Content { get; set; }

    /// <summary>
    /// Gets or sets the file name
    /// </summary>
    public string FileName { get; set; }

    /// <summary>
    /// Gets or sets the parameter name (e.g., "file")
    /// </summary>
    public string ParameterName { get; set; }
  }
}
