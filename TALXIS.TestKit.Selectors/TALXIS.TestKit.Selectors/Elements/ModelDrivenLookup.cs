using System;
using TALXIS.TestKit.Selectors.Browser;

namespace TALXIS.TestKit.Selectors
{
    /// <summary>
    /// The lookup controls of a model-driven app.
    /// </summary>
    public class ModelDrivenLookup : Element, ILookup
    {
        private readonly XrmApp _xrmApp;

        public ModelDrivenLookup(XrmApp xrmApp) : base()
        {
            _xrmApp = xrmApp ?? throw new ArgumentNullException(nameof(xrmApp));
        }

        /// <inheritdoc/>
        public void SearchInLookup(string searchCriteria, LookupItem control) => _xrmApp.Lookup.SearchInLookup(searchCriteria, control);

        /// <inheritdoc/>
        public void OpenRecord(int index) => _xrmApp.Lookup.OpenRecord(index);
    }
}
