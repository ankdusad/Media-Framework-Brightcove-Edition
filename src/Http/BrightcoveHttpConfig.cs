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
      var configPath = HttpContext.Current?.Server.MapPath(
        "~/App_Config/Include/Sitecore.RestSharp.Brightcove.config")
        ?? System.Web.Hosting.HostingEnvironment.MapPath(
          "~/App_Config/Include/Sitecore.RestSharp.Brightcove.config");

      if (string.IsNullOrEmpty(configPath))
      {
        throw new InvalidOperationException(
          "Unable to resolve config file path - no HTTP context available");
      }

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
          Method = e.Attribute("method")?.Value ?? GetMethodFromElementName(e.Name.LocalName)
        })
        .Where(e => !string.IsNullOrEmpty(e.Name) && !string.IsNullOrEmpty(e.Url))
        .GroupBy(e => e.Name)
        .ToDictionary(g => g.Key, g => g.First());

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
