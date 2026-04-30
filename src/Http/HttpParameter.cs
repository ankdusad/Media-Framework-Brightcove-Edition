namespace Sitecore.MediaFramework.Brightcove.Http
{
    /// <summary>
    /// Represents an HTTP parameter for request building
    /// </summary>
    public class HttpParameter
    {
        /// <summary>
        /// Type of parameter (URL segment, query string, or request body)
        /// </summary>
        public HttpParameterType Type { get; set; }

        /// <summary>
        /// Parameter name
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Parameter value
        /// </summary>
        public object Value { get; set; }
    }
}
