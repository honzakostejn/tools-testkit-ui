using TALXIS.TestKit.Selectors.Browser;
using TALXIS.TestKit.Selectors.WebClientManagement;

namespace TALXIS.TestKit.Selectors
{
    /// <summary>
    /// The list of a TALXIS Portal view page, such as the organizations of the Aktivní page.
    /// </summary>
    public class PortalGrid : Element, IGrid
    {
        private readonly PortalListManager _listManager;

        public PortalGrid(WebClient client) : base()
        {
            _listManager = new PortalListManager(client);
        }

        /// <inheritdoc/>
        /// <remarks>Searches the columns the view shows.</remarks>
        public void Search(string text) => _listManager.Search(text);

        /// <inheritdoc/>
        /// <remarks>Clicks the name of the record: the link of the row's first column. The list manager counts positions from 1.</remarks>
        public void OpenRecord(int index) => _listManager.OpenRecord(index + 1);

        /// <inheritdoc/>
        /// <remarks>Clicks the cell until it renders its editor. The cell of a locked column renders none, and the step fails.</remarks>
        public void SetCellValue(string row, string column, string value) => _listManager.SetCellValue(row, column, value);
    }
}
