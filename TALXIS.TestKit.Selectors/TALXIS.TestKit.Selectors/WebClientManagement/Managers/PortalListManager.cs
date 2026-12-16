using System;
using System.Linq;
using OpenQA.Selenium;
using OpenQA.Selenium.Interactions;
using TALXIS.TestKit.Selectors.Browser;
using TALXIS.TestKit.Selectors.DTO.Locators;

namespace TALXIS.TestKit.Selectors.WebClientManagement
{
    /// <summary>
    /// The list of a TALXIS Portal view page: its search and its records.
    /// </summary>
    /// <remarks>
    /// The search is a Fluent text field in the page's command bar. The portal disables and replaces it while the list loads,
    /// and re-renders it as it searches, so text typed key by key loses all but its last characters: the text is entered as
    /// one input event and submitted with Enter. A record is opened by clicking the link in the first column of its row.
    /// </remarks>
    public class PortalListManager
    {
        private static readonly TimeSpan LoadTimeout = TimeSpan.FromSeconds(60);

        private static readonly TimeSpan OverflowOpenTimeout = TimeSpan.FromSeconds(2);

        private static readonly TimeSpan RowsSettleTime = TimeSpan.FromSeconds(2);

        // How long the search is given to start loading, after which it is taken as already done.
        private static readonly TimeSpan SearchStartTimeout = TimeSpan.FromSeconds(3);

        private const string EnterText =
            "const setter = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value').set;"
            + "arguments[0].focus(); setter.call(arguments[0], arguments[1]);"
            + "arguments[0].dispatchEvent(new Event('input', { bubbles: true }));";

        public PortalListManager(WebClient client)
        {
            Client = client ?? throw new ArgumentNullException(nameof(client));
        }

        public WebClient Client { get; }

        internal BrowserCommandResult<bool> Search(string text)
        {
            return Client.Execute(Client.GetNoRetryOptions($"Search Portal List: {text}"), driver =>
            {
                PortalPageManager.WaitUntil(driver, d => FindRow(d, 0), LoadTimeout, "The list did not load its records.");

                var viaOverflow = false;
                if (!PortalPageManager.WaitFor(driver, () => TryEnterSearch(driver, text, out viaOverflow), LoadTimeout))
                    throw new NoSuchElementException("The page shows no search of a list that accepts text.");

                if (viaOverflow)
                    WaitForListToSettle(driver);
                else
                    WaitForSearchToFinish(driver);

                return true;
            });
        }

        internal BrowserCommandResult<bool> OpenRecord(int position)
        {
            if (position < 1)
                throw new ArgumentOutOfRangeException(nameof(position), position, "A TALXIS Portal counts the positions of records from 1.");

            return Client.Execute(Client.GetNoRetryOptions($"Open Portal List Record: {position}"), driver =>
            {
                PortalPageManager.ClickWhenUnblocked(driver, () => FindRecordLink(driver, position), LoadTimeout, $"The name of the record at position {position} of the list");
                PortalPageManager.WaitUntil(driver, d => d.FindElements(PortalFormElementsLocators.HeaderTitle).FirstOrDefault(title => title.Displayed), LoadTimeout, "The record did not open.");
                return true;
            });
        }

        internal BrowserCommandResult<bool> SetCellValue(string row, string column, string value)
        {
            return Client.Execute(Client.GetNoRetryOptions($"Set Portal List Cell: {column} of {row}"), driver =>
            {
                var root = PortalPageManager.WaitUntil(driver, d => d.FindElements(PortalGridElementsLocators.ListRoot).FirstOrDefault(e => e.Displayed), LoadTimeout, "The page shows no list.");
                PortalGridCell.SetValue(driver, root, row, column, value);
                return true;
            });
        }

        private static IWebElement FindRow(IWebDriver driver, int index)
        {
            return driver.FindElements(PortalGridElementsLocators.ListRow(index)).FirstOrDefault(row => row.Displayed);
        }

        private static IWebElement FindSearch(IWebDriver driver)
        {
            return driver.FindElements(PortalGridElementsLocators.ListSearchInput).FirstOrDefault(input => input.Displayed);
        }

        // A narrow window collapses the command bar: the search is then not on the page at all, and the "..." button of the bar
        // lists it in a menu. The buttons of the page are tried in turn, because the ribbon can collapse as well.
        private static IWebElement FindSearchInOverflow(IWebDriver driver)
        {
            IWebElement FindOpenSearch() => driver.FindElements(PortalGridElementsLocators.ListOverflowSearchInput).FirstOrDefault(input => input.Displayed);

            var open = FindOpenSearch();
            if (open != null)
                return open;

            foreach (var button in driver.FindElements(PortalGridElementsLocators.ListOverflowButton).Where(candidate => candidate.Displayed))
            {
                button.Click();
                if (PortalPageManager.WaitFor(driver, () => FindOpenSearch() != null, OverflowOpenTimeout))
                    return FindOpenSearch();

                new Actions(driver).SendKeys(Keys.Escape).Perform();
            }

            return null;
        }

        private static IWebElement FindRecordLink(IWebDriver driver, int position)
        {
            var nameCell = FindRow(driver, position - 1)?.FindElements(PortalGridElementsLocators.RowCells).FirstOrDefault(IsDataCell);
            return nameCell?.FindElements(PortalGridElementsLocators.RecordLink).FirstOrDefault(link => link.Displayed);
        }

        // The columns of a grid that start with underscores are the portal's own (e.g. the selection column).
        private static bool IsDataCell(IWebElement cell)
        {
            return !(cell.GetAttribute("col-id") ?? string.Empty).StartsWith("__", StringComparison.Ordinal);
        }

        private static bool TryEnterSearch(IWebDriver driver, string text, out bool viaOverflow)
        {
            viaOverflow = false;
            try
            {
                var onBar = FindSearch(driver);
                var input = onBar ?? FindSearchInOverflow(driver);
                if (input == null || !input.Enabled)
                    return false;

                viaOverflow = onBar == null;

                ((IJavaScriptExecutor)driver).ExecuteScript(EnterText, input, text);
                if (input.GetAttribute("value") != text)
                    return false;

                input.SendKeys(Keys.Enter);
                return true;
            }
            catch (ElementNotInteractableException)
            {
                // The box was disabled or replaced after it was found.
                return false;
            }
        }

        // The field in the menu of a collapsed command bar is not the one on the bar, so it says nothing about the search. The
        // grid is watched instead: its loading overlay has to go, and its first rows have to stop changing.
        private static void WaitForListToSettle(IWebDriver driver)
        {
            bool IsLoading() => driver.FindElements(PortalGridElementsLocators.GridLoadingOverlay).Any(overlay => overlay.Displayed);
            string Rows() => string.Join("|", Enumerable.Range(0, 3).Select(index => FindRow(driver, index)?.Text ?? string.Empty));

            PortalPageManager.WaitFor(driver, IsLoading, SearchStartTimeout);
            if (!PortalPageManager.WaitFor(driver, () => !IsLoading(), LoadTimeout))
                throw new WebDriverTimeoutException("The list did not finish searching.");

            var last = Rows();
            var unchangedSince = DateTime.UtcNow;
            var settled = PortalPageManager.WaitFor(
                driver,
                () =>
                {
                    var current = Rows();
                    if (current != last)
                    {
                        last = current;
                        unchangedSince = DateTime.UtcNow;
                    }

                    return DateTime.UtcNow - unchangedSince >= RowsSettleTime;
                },
                LoadTimeout);
            if (!settled)
                throw new WebDriverTimeoutException("The rows of the list kept changing after the search.");
        }

        private static void WaitForSearchToFinish(IWebDriver driver)
        {
            PortalPageManager.WaitFor(driver, () => FindSearch(driver)?.Enabled == false, SearchStartTimeout);
            if (!PortalPageManager.WaitFor(driver, () => FindSearch(driver)?.Enabled == true, LoadTimeout))
                throw new WebDriverTimeoutException("The list did not finish searching.");
        }
    }
}
