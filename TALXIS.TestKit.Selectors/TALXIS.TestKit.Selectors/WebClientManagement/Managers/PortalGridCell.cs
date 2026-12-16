using System;
using System.Linq;
using OpenQA.Selenium;
using OpenQA.Selenium.Interactions;
using TALXIS.TestKit.Selectors.DTO.Locators;

namespace TALXIS.TestKit.Selectors.WebClientManagement
{
    /// <summary>
    /// Edits a cell of an editable grid (ag-grid) of a TALXIS Portal, in a subgrid or in the list of a view page.
    /// </summary>
    /// <remarks>
    /// A cell shows its value as text and renders the editor of its column in place of the text once it is double-clicked
    /// (a single click only focuses it; F2 edits a focused cell). A locked cell renders no editor. The editors of option
    /// sets, lookups and dates are the ones of the form fields, so such a value is entered as it is in a form. A lookup
    /// cell, once a record is chosen, leaves its editing and shows the record as text instead of as a value of the lookup.
    /// A text editor takes the value and Enter, which commits it. Cells of a row sit in one element per pinned part of the
    /// row, all with the same <c>row-id</c>.
    /// </remarks>
    internal static class PortalGridCell
    {
        private static readonly TimeSpan EditTimeout = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan EditorAppearTime = TimeSpan.FromSeconds(2);
        private const int ClickAttempts = 3;

        /// <summary>
        /// Enters a value into the cell of a column in the row that shows the given text.
        /// </summary>
        /// <param name="driver">The web driver.</param>
        /// <param name="root">The root element of the grid or subgrid.</param>
        /// <param name="row">The text one of the cells of the row shows, such as the name of the record.</param>
        /// <param name="column">The column header label or the column's logical name.</param>
        /// <param name="value">The value, entered as into a form field.</param>
        internal static void SetValue(IWebDriver driver, IWebElement root, string row, string column, string value)
        {
            var columnKey = PortalGridManager.ResolveColumnKey(root, column);
            IWebElement FindCell() => FindCellOfRow(root, row, columnKey);
            var description = $"The '{column}' cell of the '{row}' row";

            PortalGridColumns.ScrollTo(root, columnKey);
            PortalPageManager.WaitUntil(driver, _ => FindCell(), EditTimeout, $"{description} is not displayed.");
            MakeEditable(driver, FindCell, description);

            var cell = FindCell();
            if (cell.FindElements(PortalFormElementsLocators.LookupControl).Count > 0)
            {
                PortalLookupControl.SetValue(driver, cell, value, FindCell, ShowsChosenRecord, () => StartEditing(driver, FindCell, 0));
            }
            else if (cell.FindElements(PortalFormElementsLocators.OptionSetInput).Count > 0)
            {
                ChooseOption(driver, cell, value);
            }
            else if (IsTextEditor(cell))
            {
                var input = cell.FindElement(PortalFormElementsLocators.TextInput);
                input.SendKeys(Keys.Control + "a");
                input.SendKeys(value);
                input.SendKeys(Keys.Enter);
            }
            else
            {
                PortalFormManager.SetValue(driver, cell, value, FindCell);
            }

            PortalPageManager.WaitFor(driver, () => FindCell() is { } committed && !HasEditor(committed), EditTimeout);
        }

        private static IWebElement FindCellOfRow(IWebElement root, string row, string columnKey)
        {
            var rowId = root.FindElements(PortalGridElementsLocators.Rows)
                .Where(candidate => candidate.FindElements(PortalGridElementsLocators.RowCells).Any(cell => PortalPageManager.NormalizeText(cell.Text) == row))
                .Select(candidate => candidate.GetAttribute("row-id"))
                .FirstOrDefault(id => id != null);

            return rowId == null
                ? null
                : root.FindElements(PortalGridElementsLocators.RowsWithRowId(rowId))
                    .SelectMany(part => part.FindElements(PortalGridElementsLocators.CellOfColumn(columnKey)))
                    .FirstOrDefault();
        }

        private static void MakeEditable(IWebDriver driver, Func<IWebElement> findCell, string description)
        {
            for (var attempt = 0; attempt < ClickAttempts; attempt++)
            {
                if (findCell() is { } cell && HasEditor(cell))
                    return;

                StartEditing(driver, findCell, attempt);
                if (PortalPageManager.WaitFor(driver, () => findCell() is { } started && HasEditor(started), EditorAppearTime))
                    return;
            }

            throw new InvalidOperationException($"{description} did not become editable; the column can be locked.");
        }

        // The first and the last attempt double-click the cell. The one between presses F2 in the cell the double click
        // left focused, in case the two clicks were taken as two single ones.
        private static void StartEditing(IWebDriver driver, Func<IWebElement> findCell, int attempt)
        {
            try
            {
                var cell = findCell();
                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", cell);
                var actions = new Actions(driver);
                if (attempt == 1)
                    actions.SendKeys(Keys.F2).Perform();
                else
                    actions.DoubleClick(cell).Perform();
            }
            catch (Exception ex) when (ex is StaleElementReferenceException or ElementClickInterceptedException or MoveTargetOutOfBoundsException)
            {
                // The grid rendered again while the cell was clicked: the next attempt finds the cell anew.
            }
        }

        // The option set of a cell opens its list as soon as the cell is edited, and a click on its input would close it.
        private static void ChooseOption(IWebDriver driver, IWebElement cell, string value)
        {
            if (cell.FindElements(PortalFormElementsLocators.OptionSetOpen).Count == 0)
                cell.FindElement(PortalFormElementsLocators.OptionSetInput).Click();

            PortalPageManager.WaitUntil(driver, d => d.FindElements(PortalFormElementsLocators.OptionSetOption(value)).FirstOrDefault(o => o.Displayed), EditTimeout, $"The option '{value}' was not offered.")
                .Click();
        }

        // A lookup cell that took a record leaves its editing and shows the record as text, where an empty one shows "---".
        private static bool ShowsChosenRecord(IWebElement cell)
        {
            var text = PortalPageManager.NormalizeText(cell.Text);
            return cell.FindElements(PortalFormElementsLocators.LookupControl).Count == 0 && text.Length > 0 && text != "---";
        }

        private static bool IsTextEditor(IWebElement cell)
        {
            return cell.FindElements(PortalFormElementsLocators.LookupControl).Count == 0
                && cell.FindElements(PortalFormElementsLocators.OptionSetInput).Count == 0
                && cell.FindElements(PortalFormElementsLocators.DateInput).Count == 0
                && cell.FindElements(PortalFormElementsLocators.TextInput).Count > 0;
        }

        private static bool HasEditor(IWebElement cell)
        {
            return cell.FindElements(PortalFormElementsLocators.LookupControl).Count > 0
                || cell.FindElements(PortalFormElementsLocators.OptionSetInput).Count > 0
                || cell.FindElements(PortalFormElementsLocators.DateInput).Count > 0
                || cell.FindElements(PortalFormElementsLocators.TextInput).Count > 0;
        }
    }
}
