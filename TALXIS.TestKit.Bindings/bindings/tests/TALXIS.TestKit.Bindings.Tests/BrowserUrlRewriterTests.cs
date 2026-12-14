namespace TALXIS.TestKit.Bindings.Tests
{
    using System;
    using System.Collections.Generic;
    using Microsoft.Extensions.Configuration;
    using Microsoft.VisualStudio.TestTools.UnitTesting;
    using TALXIS.TestKit.Bindings.Configuration;

    /// <summary>
    /// The address the browser opens for an address of the portal under test.
    /// </summary>
    [TestClass]
    public class BrowserUrlRewriterTests
    {
        [TestMethod]
        public void OpensTheAddressAsItIsWithoutARewriter()
        {
            var address = new Uri("https://portal.example.test/start?appid=1");

            Assert.AreSame(address, Configure().ToBrowserUrl(address));
        }

        [TestMethod]
        public void OpensTheAddressTheRewriterReturns()
        {
            var configuration = Configure();
            configuration.BrowserUrlRewriter = url => new UriBuilder(url) { Host = "other.example.test" }.Uri;

            Assert.AreEqual("https://other.example.test/start?appid=1", configuration.ToBrowserUrl(new Uri("https://portal.example.test/start?appid=1")).AbsoluteUri);
        }

        [TestMethod]
        public void DoesNotRewriteTheTestUrl()
        {
            var configuration = Configure();
            configuration.BrowserUrlRewriter = url => new UriBuilder(url) { Host = "other.example.test" }.Uri;

            Assert.AreEqual("portal.example.test", configuration.GetTestUrl().Host);
        }

        private static TestConfiguration Configure()
        {
            var values = new Dictionary<string, string?> { ["Url"] = "https://portal.example.test/start" };
            return new TestConfiguration(new ConfigurationBuilder().AddInMemoryCollection(values).Build());
        }
    }
}
