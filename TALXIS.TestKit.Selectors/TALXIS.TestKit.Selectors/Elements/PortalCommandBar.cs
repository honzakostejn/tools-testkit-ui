using TALXIS.TestKit.Selectors.Browser;
using TALXIS.TestKit.Selectors.WebClientManagement;

namespace TALXIS.TestKit.Selectors
{
    /// <summary>
    /// The ribbons of a TALXIS Portal page: the ribbon of the page itself (the homepage view ribbon above the grid of a view
    /// page, the form ribbon of a record page) and the global ribbon of the header. The ribbons of subgrids are
    /// <see cref="PortalSubGrid"/>'s.
    /// </summary>
    public class PortalCommandBar : Element, ICommandBar
    {
        private readonly PortalCommandBarManager _commandBarManager;

        public PortalCommandBar(WebClient client) : base()
        {
            _commandBarManager = new PortalCommandBarManager(client);
        }

        /// <inheritdoc/>
        public void ClickCommand(string command) => _commandBarManager.ClickCommand(command);

        /// <inheritdoc/>
        public void ClickGlobalCommand(string command) => _commandBarManager.ClickGlobalCommand(command);
    }
}
