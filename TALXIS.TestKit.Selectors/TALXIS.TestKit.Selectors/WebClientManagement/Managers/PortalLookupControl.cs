using System;
using System.Collections.Generic;
using System.Linq;
using OpenQA.Selenium;
using TALXIS.TestKit.Selectors.DTO.Locators;

namespace TALXIS.TestKit.Selectors.WebClientManagement
{
    /// <summary>
    /// Drives the lookup control of a TALXIS Portal field: searches its records and takes one of them.
    /// </summary>
    /// <remarks>
    /// A single-value lookup shows its search input only while it is empty. The suggestions are listed outside the field's
    /// cell, and the search keeps the focus while they are shown.
    /// </remarks>
    internal static class PortalLookupControl
    {
        private static readonly TimeSpan Timeout = PortalFormManager.RenderTimeout;
        private static readonly TimeSpan ReopenInterval = TimeSpan.FromSeconds(3);

        internal static void SetValue(IWebDriver driver, IWebElement cell, string value, Func<IWebElement> findCell, Func<IWebElement, bool> hasTakenValue = null, Action reopen = null)
        {
            FindEmptyInput(driver, findCell, value, reopen).SendKeys(value);

            // Lookups may display another column than the searched name (e.g. a record number), so prefer a suggestion
            // showing the value and otherwise take the only suggestion. Several suggestions without the value may still
            // be those of a shorter search, so wait for the search to narrow them down.
            PortalPageManager.WaitUntil(
                driver,
                d =>
                {
                    var options = FindSuggestions(d);
                    return options.FirstOrDefault(o => o.Text.Contains(value, StringComparison.Ordinal)) ?? (options.Count == 1 ? options[0] : null);
                },
                Timeout,
                $"No record matching '{value}' was suggested in the lookup.").Click();

            WaitForValue(driver, findCell, hasTakenValue, $"The lookup did not take the record matching '{value}'.");
        }

        internal static void Search(IWebDriver driver, IWebElement cell, string text)
        {
            var input = FindEmptyInput(driver, () => cell, text);
            input.Click();
            input.SendKeys(text);
        }

        internal static void TakeSuggestion(IWebDriver driver, int position)
        {
            var cell = FindCellBeingSearched(driver);
            PortalPageManager.WaitUntil(driver, d => FindSuggestions(d).ElementAtOrDefault(position - 1), Timeout, $"The lookup did not suggest a record at position {position}.").Click();
            WaitForValue(driver, () => cell, null, $"The lookup did not take the record at position {position}.");
        }

        // The cell is looked up again on every poll: a grid renders its rows again while the form around it is still loading,
        // which leaves the element found earlier detached and the editor closed. The caller's reopen opens the editor again.
        private static IWebElement FindEmptyInput(IWebDriver driver, Func<IWebElement> findCell, string text, Action reopen = null)
        {
            foreach (var removeButton in findCell()?.FindElements(PortalFormElementsLocators.LookupRemove) ?? Enumerable.Empty<IWebElement>())
                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", removeButton);

            var lastReopened = DateTime.UtcNow;
            return PortalPageManager.WaitUntil(
                driver,
                _ =>
                {
                    var input = findCell()?.FindElements(PortalFormElementsLocators.LookupInput).FirstOrDefault();
                    if (input == null && reopen != null && DateTime.UtcNow - lastReopened > ReopenInterval)
                    {
                        lastReopened = DateTime.UtcNow;
                        reopen();
                    }

                    return input;
                },
                Timeout,
                $"The lookup offered no search for '{text}'.");
        }

        private static List<IWebElement> FindSuggestions(IWebDriver driver)
        {
            return driver.FindElements(PortalFormElementsLocators.LookupSuggestions).Where(o => o.Displayed && !string.IsNullOrWhiteSpace(o.Text)).ToList();
        }

        // A form shows the chosen record as a value of the lookup. The caller of a lookup that shows it otherwise, such as the
        // cell of a grid, which turns it into text once the cell leaves its editing, says how to tell that it took it.
        private static void WaitForValue(IWebDriver driver, Func<IWebElement> findCell, Func<IWebElement, bool> hasTakenValue, string message)
        {
            hasTakenValue ??= cell => cell.FindElements(PortalFormElementsLocators.LookupValue).Count > 0;
            PortalPageManager.WaitUntil(driver, _ => hasTakenValue(findCell()), Timeout, message);
        }

        private static IWebElement FindCellBeingSearched(IWebDriver driver)
        {
            var focused = driver.SwitchTo().ActiveElement();
            var cell = focused.FindElements(PortalFormElementsLocators.CellOfControl).FirstOrDefault();
            if (cell == null || !cell.FindElements(PortalFormElementsLocators.LookupInput).Contains(focused))
                throw new InvalidOperationException("No lookup is being searched: search a lookup before taking one of its records.");

            return cell;
        }
    }
}
