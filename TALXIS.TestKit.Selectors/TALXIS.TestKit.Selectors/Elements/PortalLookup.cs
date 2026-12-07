using TALXIS.TestKit.Selectors.Browser;
using TALXIS.TestKit.Selectors.WebClientManagement;

namespace TALXIS.TestKit.Selectors
{
    /// <summary>
    /// The lookup controls of a TALXIS Portal: of the topmost form dialog when one is open, otherwise of the page. A lookup is
    /// found by its label or logical name.
    /// </summary>
    public class PortalLookup : Element, ILookup
    {
        private readonly PortalFormManager _formManager;

        public PortalLookup(WebClient client) : base()
        {
            _formManager = new PortalFormManager(client);
        }

        /// <inheritdoc/>
        public void SearchInLookup(string searchCriteria, LookupItem control) => _formManager.SearchLookup(control.Name, searchCriteria);

        /// <inheritdoc/>
        /// <remarks>Takes the suggestion of the lookup whose search has the focus. The form manager counts positions from 1.</remarks>
        public void OpenRecord(int index) => _formManager.TakeLookupSuggestion(index + 1);
    }
}
