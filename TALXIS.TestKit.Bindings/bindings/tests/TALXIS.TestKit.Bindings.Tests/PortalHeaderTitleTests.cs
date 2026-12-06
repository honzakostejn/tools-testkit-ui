namespace TALXIS.TestKit.Bindings.Tests
{
    using Microsoft.VisualStudio.TestTools.UnitTesting;
    using TALXIS.TestKit.Selectors;

    [TestClass]
    public class PortalHeaderTitleTests
    {
        [TestInitialize]
        public void OpenPage()
        {
            PortalTestPage.Open();
            PortalTestPage.Run("""
                document.body.insertAdjacentHTML('beforeend',
                  '<div class="FormPage_formHeader_3de48"><div class="ms-Persona"><div class="ms-Persona-details"><div class="ms-Persona-primaryText">Acme s.r.o.</div></div></div></div>');
                """);
        }

        [TestMethod]
        public void ReadsTheHeaderTitleOfTheForm()
        {
            var title = new PortalApp(PortalTestPage.Client()).Entity.GetHeaderTitle();

            Assert.AreEqual("Acme s.r.o.", title);
        }
    }
}
