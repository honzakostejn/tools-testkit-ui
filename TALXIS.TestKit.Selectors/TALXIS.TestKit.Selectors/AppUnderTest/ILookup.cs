namespace TALXIS.TestKit.Selectors
{
    /// <summary>
    /// The lookup controls of the open page, on a form or on a dialog.
    /// </summary>
    public interface ILookup
    {
        /// <summary>
        /// Searches the records of a lookup. Searching for an empty text lists the records the lookup offers. A TALXIS Portal
        /// clears the value the lookup holds first, since it shows its search only while the lookup is empty.
        /// </summary>
        /// <param name="searchCriteria">The text to search for.</param>
        /// <param name="control">The lookup field: its logical name in a model-driven app, its label or logical name in a TALXIS Portal.</param>
        void SearchInLookup(string searchCriteria, LookupItem control);

        /// <summary>
        /// Takes a record from the records that the last search listed, returning once the lookup holds it (a TALXIS Portal).
        /// </summary>
        /// <param name="index">The zero-based index of the record among the listed records.</param>
        void OpenRecord(int index);
    }
}
