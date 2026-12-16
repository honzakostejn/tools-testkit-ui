using System;
using System.Linq;
using OpenQA.Selenium;
using TALXIS.TestKit.Selectors.DTO.Locators;

namespace TALXIS.TestKit.Selectors.WebClientManagement
{
    /// <summary>
    /// Brings a column of an ag-grid into view.
    /// </summary>
    /// <remarks>
    /// The grid renders only the columns that fit in its width, so in a narrow window the cells of the other columns are not
    /// on the page until the grid is scrolled sideways to them.
    /// </remarks>
    internal static class PortalGridColumns
    {
        private static readonly TimeSpan RenderTime = TimeSpan.FromMilliseconds(400);

        private const string ScrollScript =
            "var viewport = arguments[0].querySelector('.ag-body-horizontal-scroll-viewport') || arguments[0].querySelector('.ag-center-cols-viewport');"
            + "if (!viewport) { return false; }"
            + "var before = viewport.scrollLeft;"
            + "viewport.scrollLeft = arguments[1] ? 0 : before + Math.max(viewport.clientWidth * 0.8, 200);"
            + "return viewport.scrollLeft !== before;";

        /// <summary>
        /// Scrolls the grid sideways, from its start, until a cell of the column is rendered.
        /// </summary>
        /// <param name="root">The root element of the grid or subgrid.</param>
        /// <param name="columnKey">The <c>col-id</c> of the column.</param>
        /// <returns>Whether a cell of the column is rendered.</returns>
        internal static bool ScrollTo(IWebElement root, string columnKey)
        {
            if (HasCells(root, columnKey))
                return true;

            if ((root as IWrapsDriver)?.WrappedDriver is not IWebDriver driver)
                return false;

            var script = (IJavaScriptExecutor)driver;
            script.ExecuteScript(ScrollScript, root, true);
            while (true)
            {
                if (PortalPageManager.WaitFor(driver, () => HasCells(root, columnKey), RenderTime))
                    return true;

                if (!(bool)script.ExecuteScript(ScrollScript, root, false))
                    return HasCells(root, columnKey);
            }
        }

        /// <summary>
        /// Scrolls the grid sideways, from its start, until the header that shows the label is rendered.
        /// </summary>
        /// <param name="root">The root element of the grid or subgrid.</param>
        /// <param name="label">The text the header shows.</param>
        /// <returns>The header, or <see langword="null"/> when no column shows the label.</returns>
        internal static IWebElement ScrollToHeader(IWebElement root, string label)
        {
            IWebElement Find() => root.FindElements(PortalGridElementsLocators.Headers)
                .FirstOrDefault(header => PortalPageManager.NormalizeText(header.Text) == label);

            var found = Find();
            if (found != null || (root as IWrapsDriver)?.WrappedDriver is not IWebDriver driver)
                return found;

            var script = (IJavaScriptExecutor)driver;
            script.ExecuteScript(ScrollScript, root, true);
            while (true)
            {
                IWebElement header = null;
                if (PortalPageManager.WaitFor(driver, () => (header = Find()) != null, RenderTime))
                    return header;

                if (!(bool)script.ExecuteScript(ScrollScript, root, false))
                    return Find();
            }
        }

        private static bool HasCells(IWebElement root, string columnKey)
        {
            return root.FindElements(PortalGridElementsLocators.CellsOfColumn(columnKey)).Any();
        }
    }
}
