namespace TALXIS.TestKit.Bindings.Hooks
{
    using System;
    using System.Collections.Immutable;
    using System.Linq;
    using OpenQA.Selenium;
    using OpenQA.Selenium.BiDi;
    using OpenQA.Selenium.BiDi.Network;
    using Reqnroll;

    /// <summary>
    /// Adds the headers configured in <c>BrowserOptions.RequestHeaders</c> to the browser's matching requests, by
    /// intercepting them over WebDriver BiDi.
    /// </summary>
    [Binding]
    public class RequestHeaderHooks : PowerAppsStepDefiner
    {
        private IBiDi bidi;

        /// <summary>
        /// Starts intercepting the requests the configured headers apply to.
        /// </summary>
        [BeforeScenario(Order = 0)]
        public void AddConfiguredRequestHeaders()
        {
            var configured = TestConfig.BrowserOptions.RequestHeaders;
            if (configured == null || configured.Count == 0)
            {
                return;
            }

            var driver = Driver;
            if (driver is IWrapsDriver wrapper)
            {
                driver = wrapper.WrappedDriver;
            }

            // The BiDi calls block on purpose: the browser lives in thread-static state, so an awaiting hook that resumed on
            // another thread would make the next step start a second browser.
            bidi = driver.AsBiDiAsync().GetAwaiter().GetResult();

            // BiDi URL patterns allow no wildcards, so the intercept matches the origin and the handler checks the full prefix.
            var patterns = configured
                .Select(h => new Uri(h.UrlPrefix))
                .Select(u => (UrlPattern)new PatternUrlPattern { Protocol = u.Scheme, Hostname = u.Host })
                .ToImmutableArray();
            bidi.Network.AddInterceptAsync(
                ImmutableArray.Create(InterceptPhase.BeforeRequestSent),
                new AddInterceptOptions { UrlPatterns = patterns }).GetAwaiter().GetResult();

            bidi.Network.BeforeRequestSent.SubscribeAsync(async args =>
            {
                if (!args.IsBlocked)
                {
                    return;
                }

                var headers = args.Request.Headers.ToList();
                foreach (var header in configured.Where(h => args.Request.Url.StartsWith(h.UrlPrefix, StringComparison.OrdinalIgnoreCase)))
                {
                    headers.RemoveAll(h => string.Equals(h.Name, header.Name, StringComparison.OrdinalIgnoreCase));
                    headers.Add(new Header(header.Name, new StringBytesValue(header.Value)));
                }

                await bidi.Network.ContinueRequestAsync(args.Request.Request, new ContinueRequestOptions { Headers = headers.ToImmutableArray() });
            }).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Closes the BiDi session before the browser is disposed of.
        /// </summary>
        [AfterScenario(Order = 0)]
        public void StopAddingRequestHeaders()
        {
            try
            {
                if (bidi != null)
                {
                    bidi.DisposeAsync().AsTask().GetAwaiter().GetResult();
                }
            }
            catch (Exception ex) when (ex is WebDriverException || ex is ObjectDisposedException || ex is InvalidOperationException)
            {
                // The browser may already be gone after a failed scenario.
            }
            finally
            {
                bidi = null;
            }
        }
    }
}
