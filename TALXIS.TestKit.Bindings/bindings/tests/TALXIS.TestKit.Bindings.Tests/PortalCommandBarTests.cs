namespace TALXIS.TestKit.Bindings.Tests
{
    using Microsoft.VisualStudio.TestTools.UnitTesting;
    using TALXIS.TestKit.Selectors;

    [TestClass]
    public class PortalCommandBarTests
    {
        // The global ribbon offers a command with the same command id as the ribbon of the page.
        private const string GlobalRibbon =
            "<header class=\"TALXIS__portal__header\"><div class=\"TALXIS__ribbon Navbar_ribbon\">"
            + "<button role=\"menuitem\" data-id=\"user.settings\" data-command=\"settings\" onclick=\"clicks.push(this.textContent)\">Settings</button>"
            + "<button role=\"menuitem\" data-command=\"new\" onclick=\"clicks.push(this.textContent)\">Global new</button>"
            + "</div></header>";

        [TestInitialize]
        public void OpenPage() => PortalTestPage.Open();

        [TestMethod]
        public void ClicksACommandOfTheHomepageViewRibbonNotOfTheGlobalRibbon()
        {
            ShowPage("TALXIS__portal__view-page", "New", "Refresh");
            var commandBar = new PortalApp(PortalTestPage.Client()).CommandBar;

            commandBar.ClickCommand("New");
            commandBar.ClickCommand("refresh");

            Assert.AreEqual("New,Refresh", PortalTestPage.Clicks());
        }

        [TestMethod]
        public void ClicksACommandOfTheFormRibbonOfARecordPage()
        {
            ShowPage("FormPage_root_3de48", "Save", "Save and close");
            var commandBar = new PortalApp(PortalTestPage.Client()).CommandBar;

            commandBar.ClickCommand("Save and close");

            Assert.AreEqual("Save and close", PortalTestPage.Clicks());
        }

        [TestMethod]
        public void ClicksACommandOfTheRibbonOfAFormDialogNotOfThePageBehindIt()
        {
            ShowPage("FormPage_root_3de48", "Save", "Save and close");
            PortalTestPage.Run(
                "document.body.insertAdjacentHTML('beforeend', '<div role=\"dialog\"><div class=\"TALXIS__ribbon\">"
                + "<button role=\"menuitem\" data-command=\"save\" onclick=\"clicks.push(\\'Dialog \\' + this.textContent)\">Save</button>"
                + "</div><section class=\"TALXIS__form\"></section></div>');");
            var commandBar = new PortalApp(PortalTestPage.Client()).CommandBar;

            commandBar.ClickCommand("Save");

            Assert.AreEqual("Dialog Save", PortalTestPage.Clicks());
        }

        [TestMethod]
        public void ClicksACommandOfTheGlobalRibbon()
        {
            ShowPage("TALXIS__portal__view-page", "New", "Refresh");
            var commandBar = new PortalApp(PortalTestPage.Client()).CommandBar;

            commandBar.ClickGlobalCommand("user.settings");

            Assert.AreEqual("Settings", PortalTestPage.Clicks());
        }

        private static void ShowPage(string sectionClass, string first, string second)
        {
            PortalTestPage.Run(
                "document.body.insertAdjacentHTML('beforeend', '" + GlobalRibbon
                + "<main class=\"TALXIS__portal__content\"><section class=\"" + sectionClass + "\"><div class=\"TALXIS__ribbon\">"
                + "<button role=\"menuitem\" data-id=\"new.button\" data-command=\"new\" onclick=\"clicks.push(this.textContent)\">" + first + "</button>"
                + "<button role=\"menuitem\" data-command=\"refresh\" onclick=\"clicks.push(this.textContent)\">" + second + "</button>"
                + "</div></section></main>');");
        }
    }
}
