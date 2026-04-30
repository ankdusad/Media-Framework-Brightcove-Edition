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
