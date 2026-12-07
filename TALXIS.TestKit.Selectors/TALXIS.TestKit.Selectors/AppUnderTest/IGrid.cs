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
    }
}
