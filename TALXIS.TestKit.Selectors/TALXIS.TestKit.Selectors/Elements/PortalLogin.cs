using System;
using System.Security;
using TALXIS.TestKit.Selectors.Browser;
using TALXIS.TestKit.Selectors.WebClientManagement;

namespace TALXIS.TestKit.Selectors
{
    /// <summary>
    /// Signs in to a TALXIS Portal through the sign-in page it redirects to: the B2B sign-in (Microsoft Entra ID) or the B2C
    /// sign-in (Azure AD B2C).
    /// </summary>
    public class PortalLogin : Element, ILogin
    {
        private readonly PortalLoginManager _loginManager;
        private readonly PortalNavigationManager _navigationManager;

        public PortalLogin(WebClient client) : base()
        {
            _loginManager = new PortalLoginManager(client);
            _navigationManager = new PortalNavigationManager(client);
        }

        /// <inheritdoc/>
        /// <remarks><paramref name="otpToken"/> is the secret key of the one-time codes, used when the sign-in policy asks for one.</remarks>
        public void LogIn(Uri url, SecureString username, SecureString password, SecureString otpToken = null)
        {
            _loginManager.LogIn(url, username, password, otpToken);
        }

        /// <inheritdoc/>
        /// <remarks>The portal offers the apps in the app switcher it shows after signing in.</remarks>
        public void LogIn(Uri url, SecureString username, SecureString password, SecureString otpToken, string appName)
        {
            _loginManager.LogIn(url, username, password, otpToken);
            _navigationManager.OpenApp(appName);
        }
    }
}
