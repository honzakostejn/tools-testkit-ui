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
            return ClickCommand(command, FindPageRibbon, "the ribbon of the page");
        }

        internal BrowserCommandResult<bool> ClickGlobalCommand(string command)
        {
            return ClickCommand(command, driver => driver.FindElements(PortalPageElementsLocators.GlobalRibbon).FirstOrDefault(), "the global ribbon");
        }

        private BrowserCommandResult<bool> ClickCommand(string command, Func<IWebDriver, IWebElement> findRibbon, string ribbonName)
        {
            return Client.Execute(Client.GetNoRetryOptions($"Click Portal Command: {command}"), driver =>
            {
                var available = PortalPageManager.WaitFor(driver, () => FindCommand(driver, findRibbon, command) is { } found && !PortalPageManager.IsDisabled(found), CommandTimeout);
                PortalPageManager.CloseMenus(driver);
                if (!available)
                    throw new InvalidOperationException($"The '{command}' command is not available in {ribbonName}.");

                PortalPageManager.ClickWhenUnblocked(driver, () => FindCommand(driver, findRibbon, command), CommandTimeout, $"The '{command}' command in {ribbonName}");
                return true;
            });
        }

        // A record form that the page opens as a dialog over itself has its own ribbon, and the ribbon of the page below it is covered.
        private static IWebElement FindPageRibbon(IWebDriver driver)
        {
            var dialog = driver.FindElements(PortalFormElementsLocators.FormDialog).LastOrDefault();
            return dialog != null
                ? dialog.FindElements(PortalFormElementsLocators.DialogRibbon).FirstOrDefault()
                : driver.FindElements(PortalPageElementsLocators.Ribbon).FirstOrDefault();
        }

        private static IWebElement FindCommand(IWebDriver driver, Func<IWebDriver, IWebElement> findRibbon, string command)
        {
            var bar = findRibbon(driver);
            return bar == null ? null : PortalGridManager.FindCommandInBar(driver, bar, command);
        }
    }
}
