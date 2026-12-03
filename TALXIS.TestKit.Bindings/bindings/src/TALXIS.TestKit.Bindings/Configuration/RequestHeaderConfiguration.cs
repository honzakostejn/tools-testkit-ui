namespace TALXIS.TestKit.Bindings.Configuration
{
    /// <summary>
    /// A header the browser adds to every request whose URL starts with <see cref="UrlPrefix"/>.
    /// </summary>
    public class RequestHeaderConfiguration
    {
        /// <summary>
        /// Gets or sets the URL prefix the requests must start with, e.g. <c>https://securitytokens.services.talxis.com/</c>.
        /// </summary>
        public string UrlPrefix { get; set; }

        /// <summary>
        /// Gets or sets the name of the header.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the value of the header.
        /// </summary>
        public string Value { get; set; }
    }
}
