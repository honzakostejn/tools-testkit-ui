namespace TALXIS.TestKit.Selectors
{
    /// <summary>
    /// The grid of the open page: in a model-driven app the grid of a view, in a TALXIS Portal the list of a view page.
    /// </summary>
    public interface IGrid
    {
        /// <summary>
        /// Searches the records of the grid, returning once the search has been applied.
        /// </summary>
        /// <param name="text">The text to search for.</param>
        void Search(string text);

        /// <summary>
        /// Opens a record of the grid, returning once the record is open (a TALXIS Portal).
        /// </summary>
        /// <param name="index">The zero-based index of the record among the records the grid shows.</param>
        void OpenRecord(int index);

        /// <summary>
        /// Enters a value into a cell of an editable grid, as into a field of a form, and returns once the cell has taken it.
        /// </summary>
        /// <param name="row">The text one of the row's cells shows, such as the name of the record.</param>
        /// <param name="column">The column's header label or logical name.</param>
        /// <param name="value">The value to enter.</param>
        void SetCellValue(string row, string column, string value);
    }
}
