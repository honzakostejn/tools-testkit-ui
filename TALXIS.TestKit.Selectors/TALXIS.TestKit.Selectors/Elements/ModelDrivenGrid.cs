using System;
using TALXIS.TestKit.Selectors.Browser;

namespace TALXIS.TestKit.Selectors
{
    /// <summary>
    /// The grid of a model-driven view.
    /// </summary>
    public class ModelDrivenGrid : Element, IGrid
    {
        private readonly XrmApp _xrmApp;

        public ModelDrivenGrid(XrmApp xrmApp) : base()
        {
            _xrmApp = xrmApp ?? throw new ArgumentNullException(nameof(xrmApp));
        }

        /// <inheritdoc/>
        public void Search(string text)
        {
            _xrmApp.Grid.Search(text);
            _xrmApp._client.Browser.Driver.WaitForTransaction();
        }

        /// <inheritdoc/>
        public void OpenRecord(int index) => _xrmApp.Grid.OpenRecord(index);

        /// <inheritdoc/>
        public void SetCellValue(string row, string column, string value) => throw ModelDrivenApp.NotSupported("Editing a cell of a grid");
    }
}
