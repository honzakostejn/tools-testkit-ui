using System;
using TALXIS.TestKit.Selectors.Browser;

namespace TALXIS.TestKit.Selectors
{
    /// <summary>
    /// The command bar of a model-driven app's page.
    /// </summary>
    public class ModelDrivenCommandBar : Element, ICommandBar
    {
        private readonly XrmApp _xrmApp;

        public ModelDrivenCommandBar(XrmApp xrmApp) : base()
        {
            _xrmApp = xrmApp ?? throw new ArgumentNullException(nameof(xrmApp));
        }

        /// <inheritdoc/>
        public void ClickCommand(string command) => _xrmApp.CommandBar.ClickCommand(command);

        /// <inheritdoc/>
        public void ClickGlobalCommand(string command) => throw ModelDrivenApp.NotSupported("Clicking a command of the global ribbon");
    }
}
