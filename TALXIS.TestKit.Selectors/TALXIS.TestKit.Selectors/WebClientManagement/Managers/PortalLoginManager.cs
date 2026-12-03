using System;
using System.Linq;
using System.Security;
using System.Threading;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using TALXIS.TestKit.Selectors.Browser;
using TALXIS.TestKit.Selectors.DTO.Locators;

namespace TALXIS.TestKit.Selectors.WebClientManagement
{
    /// <summary>
    /// Signs in to a TALXIS Portal that authenticates through a B2C sign-in page (Azure AD B2C) or a B2B
    /// sign-in page (Microsoft Entra ID): fills in the form, waits for the redirect back to the portal and then for the
    /// portal to finish loading. The model-driven app login (<see cref="LoginManager"/>) does not apply: it expects the
    /// app picker.
    /// </summary>
    public class PortalLoginManager
    {
        private const int SignInAttempts = 2;
        private static readonly TimeSpan LoginTimeout = TimeSpan.FromSeconds(60);

        public PortalLoginManager(WebClient client)
        {
            Client = client ?? throw new ArgumentNullException(nameof(client));
        }

        public WebClient Client { get; }

        internal BrowserCommandResult<bool> LogIn(Uri portalUrl, SecureString username, SecureString password, SecureString otpToken = null)
        {
            if (username == null || username.Length == 0 || password == null || password.Length == 0)
                throw new ArgumentException("Signing in to a TALXIS Portal needs a username and a password. Set them in user secrets or environment variables.");

            return Client.Execute(Client.GetNoRetryOptions("Portal Login"), driver =>
            {
                for (var attempt = 1; !TrySignIn(driver, portalUrl, username, password, otpToken); attempt++)
                {
                    var shown = PageText(driver);
                    if (attempt == SignInAttempts)
                        throw new WebDriverTimeoutException($"Signing in did not redirect back to {portalUrl.Host}. Check the username and password. The page shows: {shown}");

                    // Azure AD B2C sometimes fails a sign-in with its own error (e.g. "ConnectionTimeOut: An exception has occurred.").
                    Console.WriteLine($"Signing in did not redirect back to {portalUrl.Host} (the page shows: {shown}); signing in again.");
                }

                // The data steps' driver.js depends on the portal's Xrm API.
                return PortalPageManager.WaitForReady(driver, LoginTimeout, "The portal did not finish loading after signing in.");
            });
        }

        // Signs in on the page the portal redirects to and returns whether the browser came back to the portal.
        private static bool TrySignIn(IWebDriver driver, Uri portalUrl, SecureString username, SecureString password, SecureString otpToken)
        {
            driver.Navigate().GoToUrl(portalUrl);

            // The portal redirects to the sign-in page once its MSAL client has loaded. The B2C page renders its form before
            // its scripts are ready: typing or clicking before then is refused or does not submit the form.
            var wait = new WebDriverWait(driver, LoginTimeout) { Message = "Neither the B2C (Azure AD B2C) nor the B2B (Microsoft Entra ID) sign-in page was displayed. Is the browser already signed in?" };
            wait.Until(d => IsB2BSignIn(d) || IsB2CSignIn(d));

            if (IsB2BSignIn(driver))
            {
                SignInWithB2B(driver, portalUrl, username, password, otpToken);
            }
            else
            {
                SignInWithB2C(driver, username, password);
            }

            try
            {
                new WebDriverWait(driver, LoginTimeout).Until(d => new Uri(d.Url).Host == portalUrl.Host);
                return true;
            }
            catch (WebDriverTimeoutException)
            {
                return false;
            }
        }

        private static bool IsB2BSignIn(IWebDriver driver)
        {
            return IsReady(driver, PortalLoginElementsLocators.B2BEmail);
        }

        private static bool IsB2CSignIn(IWebDriver driver)
        {
            return IsReady(driver, PortalLoginElementsLocators.B2CSignInName)
                && IsReady(driver, PortalLoginElementsLocators.B2CPassword)
                && IsReady(driver, PortalLoginElementsLocators.B2CSignIn);
        }

        // The Azure AD B2C page asks for the username and the password on one form.
        private static void SignInWithB2C(IWebDriver driver, SecureString username, SecureString password)
        {
            driver.FindElement(PortalLoginElementsLocators.B2CSignInName).SendKeys(username.ToUnsecureString());
            driver.FindElement(PortalLoginElementsLocators.B2CPassword).SendKeys(password.ToUnsecureString());
            driver.FindElement(PortalLoginElementsLocators.B2CSignIn).Click();
        }

        // The B2B page (Microsoft Entra ID) asks for the email, then the password, then optionally a one-time
        // code (chosen among the verification methods) and the "stay signed in" prompt, until the browser is back on the portal.
        private static void SignInWithB2B(IWebDriver driver, Uri portalUrl, SecureString username, SecureString password, SecureString otpToken)
        {
            OnFreshElement(() => driver.FindElement(PortalLoginElementsLocators.B2BEmail).SendKeys(username.ToUnsecureString() + Keys.Enter));

            new WebDriverWait(driver, LoginTimeout) { Message = "The B2B (Microsoft Entra ID) sign-in page did not ask for the password." }
                .Until(d => IsReady(d, PortalLoginElementsLocators.B2BPassword));
            OnFreshElement(() => driver.FindElement(PortalLoginElementsLocators.B2BPassword).SendKeys(password.ToUnsecureString() + Keys.Enter));

            var deadline = DateTime.UtcNow + LoginTimeout;
            var codeEntered = false;
            while (DateTime.UtcNow < deadline && new Uri(driver.Url).Host != portalUrl.Host)
            {
                if (!codeEntered && IsReady(driver, PortalLoginElementsLocators.B2BOneTimeCode))
                {
                    var key = otpToken?.ToUnsecureString();
                    if (string.IsNullOrWhiteSpace(key))
                    {
                        throw new InvalidOperationException("The sign-in asks for a one-time code, but the user has no 'otptoken' (the secret key of the one-time codes) configured.");
                    }

                    OnFreshElement(() => driver.FindElement(PortalLoginElementsLocators.B2BOneTimeCode).SendKeys(LoginManager.GenerateOneTimeCode(key) + Keys.Enter));
                    codeEntered = true;
                }
                else if (!codeEntered && IsReady(driver, PortalLoginElementsLocators.B2BVerificationCodeOption))
                {
                    ClickIfStillShown(driver, PortalLoginElementsLocators.B2BVerificationCodeOption);
                }
                else if (IsReady(driver, PortalLoginElementsLocators.B2BStaySignedIn))
                {
                    ClickIfStillShown(driver, PortalLoginElementsLocators.B2BStaySignedIn);
                }

                Thread.Sleep(500);
            }
        }

        private static string PageText(IWebDriver driver)
        {
            var text = driver.FindElements(By.TagName("body")).FirstOrDefault()?.Text ?? string.Empty;
            return text.Length > 300 ? text.Substring(0, 300) : text;
        }

        // The prompt can go away on its own between seeing it and clicking it, and then there is nothing left to click.
        private static void ClickIfStillShown(IWebDriver driver, By element)
        {
            try
            {
                driver.FindElement(element).Click();
            }
            catch (Exception e) when (e is NoSuchElementException or StaleElementReferenceException)
            {
            }
        }

        // Runs an action on an element it finds itself, again when the page re-renders between finding and using the element.
        private static void OnFreshElement(Action action)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    action();
                    return;
                }
                catch (StaleElementReferenceException) when (attempt < 3)
                {
                    Thread.Sleep(300);
                }
            }
        }

        private static bool IsReady(IWebDriver driver, By element)
        {
            try
            {
                return driver.FindElements(element).FirstOrDefault() is { Displayed: true, Enabled: true };
            }
            catch (StaleElementReferenceException)
            {
                // The sign-in page re-rendered between finding the element and reading it: not ready yet.
                return false;
            }
        }
    }
}
