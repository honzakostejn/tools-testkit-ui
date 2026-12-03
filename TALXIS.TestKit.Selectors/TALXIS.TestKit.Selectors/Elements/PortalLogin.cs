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

        public PortalLogin(WebClient client) : base()
        {
            _loginManager = new PortalLoginManager(client);
        }

        /// <inheritdoc/>
        /// <remarks><paramref name="otpToken"/> is the secret key of the one-time codes, used when the sign-in policy asks for one.</remarks>
        public void LogIn(Uri url, SecureString username, SecureString password, SecureString otpToken = null)
        {
            _loginManager.LogIn(url, username, password, otpToken);
        }
    }
}
