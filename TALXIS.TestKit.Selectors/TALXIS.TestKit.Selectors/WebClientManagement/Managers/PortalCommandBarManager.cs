using System;
using System.Linq;
using OpenQA.Selenium;
using TALXIS.TestKit.Selectors.Browser;
using TALXIS.TestKit.Selectors.DTO.Locators;

namespace TALXIS.TestKit.Selectors.WebClientManagement
{
    /// <summary>
    /// The ribbons of a TALXIS Portal page that belong to the page rather than to a control: the ribbon of the page (the
    /// homepage view ribbon of a view page, whose commands, e.g. New, apply to the view, or the form ribbon of a record
    /// page) and the global ribbon of the header.
    /// </summary>
    public class PortalCommandBarManager
    {
        private static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(30);

        public PortalCommandBarManager(WebClient client)
        {
            Client = client ?? throw new ArgumentNullException(nameof(client));
        }

        public WebClient Client { get; }

        internal BrowserCommandResult<bool> ClickCommand(string command)
        {
            return ClickCommand(command, PortalPageElementsLocators.Ribbon, "the ribbon of the page");
        }

        internal BrowserCommandResult<bool> ClickGlobalCommand(string command)
        {
            return ClickCommand(command, PortalPageElementsLocators.GlobalRibbon, "the global ribbon");
        }

        private BrowserCommandResult<bool> ClickCommand(string command, By ribbon, string ribbonName)
        {
            return Client.Execute(Client.GetNoRetryOptions($"Click Portal Command: {command}"), driver =>
            {
                var available = PortalPageManager.WaitFor(driver, () => FindCommand(driver, ribbon, command) is { } found && !PortalPageManager.IsDisabled(found), CommandTimeout);
                PortalPageManager.CloseMenus(driver);
                if (!available)
                    throw new InvalidOperationException($"The '{command}' command is not available in {ribbonName}.");

                PortalPageManager.ClickWhenUnblocked(driver, () => FindCommand(driver, ribbon, command), CommandTimeout, $"The '{command}' command in {ribbonName}");
                return true;
            });
        }

        private static IWebElement FindCommand(IWebDriver driver, By ribbon, string command)
        {
            var bar = driver.FindElements(ribbon).FirstOrDefault();
            return bar == null ? null : PortalGridManager.FindCommandInBar(driver, bar, command);
        }
    }
}
