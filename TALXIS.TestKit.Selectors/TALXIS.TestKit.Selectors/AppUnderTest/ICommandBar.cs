namespace TALXIS.TestKit.Selectors
{
    /// <summary>
    /// The command bars (ribbons) of the open page. A model-driven app has one command bar per page; a TALXIS Portal has
    /// several: the global ribbon in the header, the ribbon of the page (the homepage view ribbon of a view page, the form
    /// ribbon of a record page) and the ribbons of subgrids (<see cref="ISubGrid"/>).
    /// </summary>
    public interface ICommandBar
    {
        /// <summary>
        /// Clicks a command of the page's command bar, waiting until it is available.
        /// </summary>
        /// <param name="command">The command's label (or, in a TALXIS Portal, its button id, command id or icon file name).</param>
        void ClickCommand(string command);

        /// <summary>
        /// Clicks a command of the global ribbon (e.g. the settings), waiting until it is available. Not supported in a
        /// model-driven app: the global commands of its header have steps of their own (the Plus icon's quick create).
        /// </summary>
        /// <param name="command">The command's label, button id, command id or icon file name.</param>
        void ClickGlobalCommand(string command);
    }
}
