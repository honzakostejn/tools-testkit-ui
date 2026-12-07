using System;
using System.Collections.Generic;
using System.Linq;
using OpenQA.Selenium;
using TALXIS.TestKit.Selectors.Browser;
using TALXIS.TestKit.Selectors.DTO.Locators;

namespace TALXIS.TestKit.Selectors.WebClientManagement
{
    /// <summary>
    /// The tabs and fields of a TALXIS Portal form: of the topmost form dialog when one is open, otherwise of the page.
    /// </summary>
    /// <remarks>
    /// Form tabs are command bar buttons with <c>data-id="tablist-{tab name}"</c> showing the tab label without its
    /// <c>#Icon#</c> prefix; hidden tabs are not rendered, the current one has <c>data-selected-top-level</c>. A field is a
    /// form cell (<c>.TALXIS__form__cell</c>) with the label as its label's title and the control's data-id starting with
    /// the logical name.
    /// </remarks>
    public class PortalFormManager
    {
        // Form scripts set states (e.g. the requirement level) after the form loads.
        internal static readonly TimeSpan StateTimeout = TimeSpan.FromSeconds(10);

        // Tabs and fields of a page (or of the record selected in its subgrid) can render well after the page loads.
        internal static readonly TimeSpan RenderTimeout = TimeSpan.FromSeconds(30);

        // A form that saves related records (e.g. the people of an organization) renders its tabs again afterwards, which
        // can take longer than the first render.
        private static readonly TimeSpan TabRenderTimeout = TimeSpan.FromSeconds(90);

        // How long a click on a tab is given to select it before the tab is clicked again.
        private static readonly TimeSpan TabClickSettleTime = TimeSpan.FromSeconds(3);

        // How long a tab is watched before it is taken as not selected (it can be replaced while it is being read).
        private static readonly TimeSpan TabStateCheckTime = TimeSpan.FromSeconds(1);

        public PortalFormManager(WebClient client)
        {
            Client = client ?? throw new ArgumentNullException(nameof(client));
        }

        public WebClient Client { get; }

        internal BrowserCommandResult<bool> SelectTab(string tab)
        {
            return Client.Execute(Client.GetNoRetryOptions($"Select Portal Tab: {tab}"), driver =>
            {
                PortalPageManager.WaitFor(driver, () => FindTab(driver, tab) != null, TabRenderTimeout);
                var selected = SelectTab(driver, tab, TabRenderTimeout);
                PortalPageManager.CloseMenus(driver);
                if (!selected)
                    throw new InvalidOperationException($"The '{tab}' tab did not become the selected one after clicking it.");

                return true;
            });
        }

        internal BrowserCommandResult<bool> IsTabShown(string tab, bool shown)
        {
            return Client.Execute(Client.GetNoRetryOptions($"Is Portal Tab Shown: {tab}"), driver =>
            {
                // Tabs are shown or hidden by scripts after the page loads.
                var reached = shown
                    ? PortalPageManager.WaitFor(driver, () => FindTab(driver, tab) != null, RenderTimeout)
                    : PortalPageManager.BecomesAbsent(driver, () => FindTab(driver, tab) != null, StateTimeout);
                PortalPageManager.CloseMenus(driver);
                return reached;
            });
        }

        internal BrowserCommandResult<bool> IsTabSelected(string tab)
        {
            return Client.Execute(Client.GetNoRetryOptions($"Is Portal Tab Selected: {tab}"), driver =>
            {
                var selected = PortalPageManager.WaitFor(driver, () => IsTabSelected(FindTab(driver, tab)), StateTimeout);
                PortalPageManager.CloseMenus(driver);
                return selected;
            });
        }

        internal BrowserCommandResult<bool> SetValue(string field, string value)
        {
            return Client.Execute(Client.GetNoRetryOptions($"Set Portal Field Value: {field}"), driver =>
            {
                // A field's control (a PCF) can render after its cell, e.g. right after a dialog opens; until then the
                // cell does not show whether it is a lookup, an option set or a text field.
                if (!WaitForField(driver, field, HasValueControl, RenderTimeout, editable: true))
                    throw new NoSuchElementException($"The '{field}' field shows no control to enter a value into.");

                var cell = FindEditableField(driver, field);
                var isDate = cell.FindElements(PortalFormElementsLocators.DateInput).Count > 0;
                try
                {
                    SetValue(driver, cell, value, () => FindEditableField(driver, field));
                }
                catch (StaleElementReferenceException) when (isDate)
                {
                    // The form of a dialog can render again while the calendar opens, which leaves the field's cell stale.
                    SetValue(driver, FindEditableField(driver, field), value, () => FindEditableField(driver, field));
                }

                return true;
            });
        }

        internal BrowserCommandResult<bool> SearchLookup(string field, string text)
        {
            return Client.Execute(Client.GetNoRetryOptions($"Search Portal Lookup: {field}"), driver =>
            {
                if (!WaitForField(driver, field, cell => cell.FindElements(PortalFormElementsLocators.LookupControl).Count > 0, RenderTimeout, editable: true))
                    throw new NoSuchElementException($"The '{field}' field is not a lookup.");

                PortalLookupControl.Search(driver, FindEditableField(driver, field), text);
                return true;
            });
        }

        internal BrowserCommandResult<bool> TakeLookupSuggestion(int position)
        {
            if (position < 1)
                throw new ArgumentOutOfRangeException(nameof(position), position, "A TALXIS Portal counts the positions of records from 1.");

            return Client.Execute(Client.GetNoRetryOptions($"Take Portal Lookup Suggestion: {position}"), driver =>
            {
                PortalLookupControl.TakeSuggestion(driver, position);
                return true;
            });
        }

        private static bool HasValueControl(IWebElement cell)
        {
            return cell.FindElements(PortalFormElementsLocators.LookupControl).Count > 0
                || cell.FindElements(PortalFormElementsLocators.OptionSetInput).Count > 0
                || cell.FindElements(PortalFormElementsLocators.TextInput).Count > 0;
        }

        internal BrowserCommandResult<string> GetHeaderTitle(TimeSpan timeout)
        {
            return Client.Execute(Client.GetNoRetryOptions("Get Portal Header Title"), driver =>
            {
                var title = string.Empty;
                PortalPageManager.WaitFor(
                    driver,
                    () =>
                    {
                        title = PortalPageManager.NormalizeText(driver.FindElements(PortalFormElementsLocators.HeaderTitle).FirstOrDefault(element => element.Displayed)?.Text ?? string.Empty);
                        return title.Length > 0;
                    },
                    timeout);
                return title;
            });
        }

        internal BrowserCommandResult<string> GetValue(string field, string expected, TimeSpan timeout)
        {
            return Client.Execute(Client.GetNoRetryOptions($"Get Portal Field Value: {field}"), driver =>
            {
                // Values may be filled in asynchronously (e.g. a nested form showing the selected record, onchange handlers).
                WaitForField(driver, field, cell => GetValue(cell) == expected, timeout);
                return GetValue(FindField(driver, field));
            });
        }

        internal BrowserCommandResult<bool> IsFieldShown(string field, bool shown)
        {
            return Client.Execute(Client.GetNoRetryOptions($"Is Portal Field Shown: {field}"), driver => shown
                ? PortalPageManager.WaitFor(driver, () => TryFindField(driver, field)?.Displayed == true, RenderTimeout)
                : PortalPageManager.BecomesAbsent(driver, () => TryFindField(driver, field)?.Displayed == true, StateTimeout));
        }

        internal BrowserCommandResult<bool> IsFieldRequired(string field, bool required)
        {
            return Client.Execute(Client.GetNoRetryOptions($"Is Portal Field Required: {field}"), driver =>
                WaitForField(driver, field, cell => IsRequired(cell) == required, StateTimeout));
        }

        internal BrowserCommandResult<bool> IsFieldEditable(string field, bool editable)
        {
            return Client.Execute(Client.GetNoRetryOptions($"Is Portal Field Editable: {field}"), driver =>
                WaitForField(driver, field, cell => (cell.Displayed && !IsReadOnly(cell)) == editable, StateTimeout));
        }

        internal BrowserCommandResult<bool> IsFieldEmpty(string field)
        {
            return Client.Execute(Client.GetNoRetryOptions($"Is Portal Field Empty: {field}"), driver =>
                WaitForField(driver, field, cell => GetValue(cell).Length == 0, StateTimeout));
        }

        internal BrowserCommandResult<bool> HasFieldError(string field, string message)
        {
            // The control renders the error inside the field's form cell; scripts validate asynchronously.
            return Client.Execute(Client.GetNoRetryOptions($"Has Portal Field Error: {field}"), driver =>
                WaitForField(driver, field, cell => cell.Text.Contains(message, StringComparison.Ordinal), StateTimeout));
        }

        /// <summary>
        /// Finds a tab by its label or name, in the topmost dialog when one with tabs is open, otherwise on the page. Tabs
        /// moved into the tab bar's overflow menu are found by opening it.
        /// </summary>
        /// <returns>The tab button or overflow menu item, or null when the tab is not displayed.</returns>
        internal static IWebElement FindTab(IWebDriver driver, string labelOrName)
        {
            var scope = GetTopmostModalWithTabs(driver) ?? (ISearchContext)driver;
            var bars = scope.FindElements(PortalTabElementsLocators.Bars).Where(bar => bar.Displayed).ToList();

            var tab = bars.SelectMany(bar => bar.FindElements(PortalTabElementsLocators.Tab)).FirstOrDefault(button => IsTab(button, labelOrName));
            if (tab != null)
                return tab;

            foreach (var overflow in bars.SelectMany(bar => bar.FindElements(PortalPageElementsLocators.OverflowButton)).Where(button => button.Displayed))
            {
                overflow.Click();
                var menuItem = driver.FindElements(PortalTabElementsLocators.MenuTab).FirstOrDefault(item => IsTab(item, labelOrName));
                if (menuItem != null)
                    return menuItem;

                PortalPageManager.CloseMenus(driver);
            }

            return null;
        }

        /// <summary>
        /// Gets a value indicating whether a tab is the current one.
        /// </summary>
        internal static bool IsTabSelected(IWebElement tab)
        {
            return tab != null && (tab.GetAttribute("data-selected-top-level") == "true" || tab.GetAttribute("data-selected") == "true");
        }

        /// <summary>
        /// Selects a tab, clicking it again while it is not selected: the tabs re-render while the page loads, and a page can
        /// drop a click on a tab while it is still loading the current one. The tab is looked up again for every check and click.
        /// </summary>
        /// <returns>Whether the tab became the selected one.</returns>
        internal static bool SelectTab(IWebDriver driver, string labelOrName, TimeSpan timeout)
        {
            // Checked through WaitFor, which looks a tab up again when it was replaced while being read.
            bool IsSelectedWithin(TimeSpan wait) => PortalPageManager.WaitFor(driver, () => IsTabSelected(FindTab(driver, labelOrName)), wait);

            var deadline = DateTime.UtcNow + timeout;
            while (!IsSelectedWithin(TabStateCheckTime))
            {
                var remaining = deadline - DateTime.UtcNow;
                if (remaining <= TimeSpan.Zero)
                    return false;

                PortalPageManager.ClickWhenUnblocked(driver, () => FindTab(driver, labelOrName), remaining, $"The '{labelOrName}' tab");
                IsSelectedWithin(remaining < TabClickSettleTime ? remaining : TabClickSettleTime);
            }

            return true;
        }

        /// <summary>
        /// Finds a field of the topmost form dialog (or of the page when no form dialog is open) by its label or logical name.
        /// </summary>
        /// <returns>The form cell of the field.</returns>
        internal static IWebElement FindField(IWebDriver driver, string labelOrName)
        {
            return PortalPageManager.WaitUntil(
                driver,
                d => GetFormScope(d).FindElement(PortalFormElementsLocators.FieldCell(labelOrName)),
                RenderTimeout,
                $"The field '{labelOrName}' was not found on the form.");
        }

        /// <summary>
        /// Finds a field like <see cref="FindField"/> without waiting for it.
        /// </summary>
        /// <returns>The form cell of the field, or null when it is not rendered.</returns>
        internal static IWebElement TryFindField(IWebDriver driver, string labelOrName)
        {
            return GetFormScope(driver).FindElements(PortalFormElementsLocators.FieldCell(labelOrName)).FirstOrDefault();
        }

        /// <summary>
        /// Finds a field to enter a value into. A form can show an attribute twice, e.g. in its header and in its body, and a
        /// header copy can be locked; the copy with an editable control is preferred, otherwise the first one is found.
        /// </summary>
        /// <returns>The form cell of the field.</returns>
        internal static IWebElement FindEditableField(IWebDriver driver, string labelOrName)
        {
            return PortalPageManager.WaitUntil(
                driver,
                d => PreferEditable(GetFormScope(d).FindElements(PortalFormElementsLocators.FieldCell(labelOrName))),
                RenderTimeout,
                $"The field '{labelOrName}' was not found on the form.");
        }

        private static IWebElement TryFindEditableField(IWebDriver driver, string labelOrName)
        {
            return PreferEditable(GetFormScope(driver).FindElements(PortalFormElementsLocators.FieldCell(labelOrName)));
        }

        private static IWebElement PreferEditable(IReadOnlyCollection<IWebElement> cells)
        {
            return cells.FirstOrDefault(IsEditable) ?? cells.FirstOrDefault();
        }

        private static bool IsEditable(IWebElement cell)
        {
            return !IsReadOnly(cell)
                && (cell.FindElements(PortalFormElementsLocators.LookupInput).Count > 0
                || cell.FindElements(PortalFormElementsLocators.LookupRemove).Count > 0
                || cell.FindElements(PortalFormElementsLocators.OptionSetInput).Count > 0
                || cell.FindElements(PortalFormElementsLocators.DateInput).Count > 0
                || cell.FindElements(PortalFormElementsLocators.TextInput).Count > 0);
        }

        /// <summary>
        /// Gets a value indicating whether a field is marked as required.
        /// </summary>
        internal static bool IsRequired(IWebElement cell)
        {
            return cell.FindElements(PortalFormElementsLocators.RequiredIndicator).Count > 0;
        }

        /// <summary>
        /// Gets a value indicating whether a field is read-only (shown with a lock icon).
        /// </summary>
        internal static bool IsReadOnly(IWebElement cell)
        {
            return cell.FindElements(PortalFormElementsLocators.LockIcon).Count > 0;
        }

        /// <summary>
        /// Gets the displayed value of a field.
        /// </summary>
        /// <returns>The value, or an empty string.</returns>
        internal static string GetValue(IWebElement cell)
        {
            var lookupValue = cell.FindElements(PortalFormElementsLocators.LookupValue);
            if (lookupValue.Count > 0)
                return lookupValue[0].GetAttribute("title") ?? lookupValue[0].Text;

            var input = cell.FindElements(PortalFormElementsLocators.ValueInput);
            if (input.Count > 0)
                return input[0].GetAttribute("value") ?? string.Empty;

            // Read-only controls may show their value as text.
            var control = cell.FindElements(PortalFormElementsLocators.ReadOnlyValue).FirstOrDefault();
            return control != null ? PortalPageManager.NormalizeText(control.Text) : string.Empty;
        }

        /// <summary>
        /// Sets the value of a text, multi-line text, lookup, option set or date field.
        /// </summary>
        /// <param name="driver">The web driver.</param>
        /// <param name="cell">The form cell of the field.</param>
        /// <param name="value">The value; for lookups the search text (e.g. the record name).</param>
        /// <param name="findCell">Finds the cell again; a lookup waits for its value in the cell as found anew, because the form can render again once the value is chosen.</param>
        internal static void SetValue(IWebDriver driver, IWebElement cell, string value, Func<IWebElement> findCell = null)
        {
            if (cell.FindElements(PortalFormElementsLocators.LookupControl).Count > 0)
            {
                PortalLookupControl.SetValue(driver, cell, value, findCell ?? (() => cell));
                return;
            }

            if (cell.FindElements(PortalFormElementsLocators.OptionSetInput).Count > 0)
            {
                SetOptionSetValue(driver, cell, value);
                return;
            }

            if (cell.FindElements(PortalFormElementsLocators.DateInput).Count > 0)
            {
                PortalDatePicker.Pick(driver, cell, value);
                return;
            }

            var input = cell.FindElement(PortalFormElementsLocators.TextInput);
            input.Clear();
            input.SendKeys(value);

            // Text fields save their value on blur.
            input.SendKeys(Keys.Tab);
        }

        // Finds the field first, so that a missing field fails with its own message rather than as a state that was not
        // reached, then waits for its state, looking the field up again when it re-renders.
        private static bool WaitForField(IWebDriver driver, string field, Func<IWebElement, bool> state, TimeSpan timeout, bool editable = false)
        {
            FindField(driver, field);
            return PortalPageManager.WaitFor(driver, () => (editable ? TryFindEditableField(driver, field) : TryFindField(driver, field)) is { } cell && state(cell), timeout);
        }

        private static ISearchContext GetFormScope(IWebDriver driver)
        {
            return (ISearchContext)driver.FindElements(PortalFormElementsLocators.FormDialog).LastOrDefault() ?? driver;
        }

        private static IWebElement GetTopmostModalWithTabs(IWebDriver driver)
        {
            var modal = PortalPageManager.GetTopmostModal(driver);
            return modal != null && modal.FindElements(PortalTabElementsLocators.Bars).Count > 0 ? modal : null;
        }

        private static bool IsTab(IWebElement element, string labelOrName)
        {
            return element.GetAttribute("data-id") == PortalTabElementsLocators.TabIdPrefix + labelOrName
                || PortalPageManager.NormalizeText(element.Text) == labelOrName;
        }

        private static void SetOptionSetValue(IWebDriver driver, IWebElement cell, string value)
        {
            cell.FindElement(PortalFormElementsLocators.OptionSetInput).Click();
            PortalPageManager.WaitUntil(driver, d => d.FindElement(PortalFormElementsLocators.OptionSetOption(value)), RenderTimeout, $"The option '{value}' was not offered.")
                .Click();
        }
    }
}
