using System;
using TALXIS.TestKit.Selectors.Browser;
using TALXIS.TestKit.Selectors.WebClientManagement;

namespace TALXIS.TestKit.Selectors
{
    /// <summary>
    /// The tabs and fields of a TALXIS Portal form: of the topmost form dialog when one is open, otherwise of the page. Tabs
    /// are found by their label without the <c>#Icon#</c> prefix or by their name, fields by their label or logical name.
    /// </summary>
    public class PortalEntity : Element, IEntity
    {
        private const string RefreshCommand = "Mscrm.Modern.refreshCommand";
        private static readonly TimeSpan ReloadInterval = TimeSpan.FromSeconds(3);

        private readonly PortalFormManager _formManager;
        private readonly PortalCommandBarManager _commandBarManager;

        public PortalEntity(WebClient client) : base()
        {
            _formManager = new PortalFormManager(client);
            _commandBarManager = new PortalCommandBarManager(client);
        }

        /// <inheritdoc/>
        public void SelectTab(string tab) => _formManager.SelectTab(tab);

        /// <inheritdoc/>
        public bool IsTabShown(string tab, bool shown) => _formManager.IsTabShown(tab, shown).Value;

        /// <inheritdoc/>
        public bool IsTabSelected(string tab) => _formManager.IsTabSelected(tab).Value;

        /// <inheritdoc/>
        /// <remarks>Sets text fields, option sets (by the option's label), lookups and date fields (the value is yyyy-MM-dd).</remarks>
        public void SetValue(string field, string value) => _formManager.SetValue(field, value);

        /// <inheritdoc/>
        public bool HasValue(string field, string value, out string actual)
        {
            actual = _formManager.GetValue(field, value, PortalFormManager.RenderTimeout).Value;
            return actual == value;
        }

        /// <inheritdoc/>
        /// <remarks>Clicks the refresh command of the form's ribbon, which the ribbon shows in its overflow menu when the page
        /// is narrow. The form is refreshed in place, without loading the page again.</remarks>
        public void Reload() => _commandBarManager.ClickCommand(RefreshCommand);

        /// <inheritdoc/>
        /// <remarks>Refreshes the form between checks.</remarks>
        public bool WaitForValue(string field, string value, TimeSpan timeout, out string actual)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (true)
            {
                actual = _formManager.GetValue(field, value, ReloadInterval).Value;
                if (actual == value)
                    return true;

                if (DateTime.UtcNow >= deadline)
                    return false;

                Reload();
            }
        }

        /// <inheritdoc/>
        public string GetHeaderTitle() => _formManager.GetHeaderTitle(PortalFormManager.RenderTimeout).Value;

        /// <inheritdoc/>
        public bool IsFieldShown(string field, bool shown) => _formManager.IsFieldShown(field, shown).Value;

        /// <inheritdoc/>
        public bool IsFieldRequired(string field, bool required) => _formManager.IsFieldRequired(field, required).Value;

        /// <inheritdoc/>
        public bool IsFieldEditable(string field, bool editable) => _formManager.IsFieldEditable(field, editable).Value;

        /// <inheritdoc/>
        public bool IsFieldEmpty(string field) => _formManager.IsFieldEmpty(field).Value;
    }
}
