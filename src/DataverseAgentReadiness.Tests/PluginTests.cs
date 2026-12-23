using System;
using System.ComponentModel.Composition;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using XrmToolBox.Extensibility.Interfaces;

namespace DataverseAgentReadiness.Tests
{
    /// <summary>
    /// Checks the MEF export that XrmToolBox relies on to discover and display the tool.
    /// </summary>
    [TestClass]
    public class PluginTests
    {
        [TestMethod]
        public void Plugin_IsExportedAsXrmToolBoxPlugin()
        {
            var export = typeof(Plugin).GetCustomAttributes(typeof(ExportAttribute), false)
                .Cast<ExportAttribute>()
                .SingleOrDefault();

            Assert.IsNotNull(export);
            Assert.AreEqual(typeof(IXrmToolBoxPlugin), export.ContractType);
        }

        [TestMethod]
        [DataRow("Name")]
        [DataRow("Description")]
        [DataRow("SmallImageBase64")]
        [DataRow("BigImageBase64")]
        [DataRow("BackgroundColor")]
        [DataRow("PrimaryFontColor")]
        [DataRow("SecondaryFontColor")]
        public void Plugin_DeclaresRequiredMetadata(string key)
        {
            var value = typeof(Plugin).GetCustomAttributes(typeof(ExportMetadataAttribute), false)
                .Cast<ExportMetadataAttribute>()
                .Where(m => m.Name == key)
                .Select(m => m.Value as string)
                .SingleOrDefault();

            Assert.IsFalse(string.IsNullOrWhiteSpace(value), "Missing ExportMetadata '" + key + "'.");
        }

        [TestMethod]
        [DataRow(Plugin.SmallImageBase64, 32)]
        [DataRow(Plugin.BigImageBase64, 80)]
        public void Plugin_IconsAreValidImagesOfExpectedSize(string base64, int expectedSize)
        {
            using (var stream = new MemoryStream(Convert.FromBase64String(base64)))
            using (var image = Image.FromStream(stream))
            {
                Assert.AreEqual(expectedSize, image.Width);
                Assert.AreEqual(expectedSize, image.Height);
            }
        }

        // XrmToolBox looks for these interfaces on the control of the tool, so the tests go through GetControl().
        [TestMethod]
        public void Control_ExposesGitHubAndHelpLinksToTheHelpMenu()
        {
            using (var control = (System.Windows.Forms.Control)new Plugin().GetControl())
            {
                Assert.IsInstanceOfType(control, typeof(IGitHubPlugin));
                Assert.IsInstanceOfType(control, typeof(IHelpPlugin));

                var gitHub = (IGitHubPlugin)control;
                Assert.AreEqual("MAM365", gitHub.UserName);
                Assert.AreEqual("dataverse-agent-readiness", gitHub.RepositoryName);

                var help = (IHelpPlugin)control;
                Assert.AreEqual("https://github.com/MAM365/dataverse-agent-readiness#readme", help.HelpUrl);
                Assert.IsTrue(Uri.IsWellFormedUriString(help.HelpUrl, UriKind.Absolute));
            }
        }

        [TestMethod]
        public void Control_OpensAnAboutBoxWithVersionAndLinks()
        {
            StringAssert.Matches(DataverseAgentReadiness.Ui.AboutForm.Version, new Regex(@"^\d+\.\d+\.\d+$"));

            using (var control = (MainControl)new Plugin().GetControl())
            {
                string texts = null;
                control.ShowWindow = form =>
                {
                    Assert.IsInstanceOfType(form, typeof(DataverseAgentReadiness.Ui.AboutForm));
                    AssertDescriptionIsNotCutOff(form);
                    texts = string.Join("\n", All(form).Select(c => c.Text));
                    return System.Windows.Forms.DialogResult.Cancel;
                };

                Assert.IsInstanceOfType(control, typeof(IAboutPlugin));
                ((IAboutPlugin)(object)control).ShowAboutDialog();

                Assert.IsNotNull(texts, "The About box was not opened.");
                StringAssert.Contains(texts, "Version " + DataverseAgentReadiness.Ui.AboutForm.Version);
                StringAssert.Contains(texts, "https://github.com/MAM365/dataverse-agent-readiness");
                StringAssert.Contains(texts, "https://mustaphaamrani.com");
                StringAssert.Contains(texts, "No telemetry");
            }
        }

        private static void AssertDescriptionIsNotCutOff(System.Windows.Forms.Form form)
        {
            form.PerformLayout();
            var label = All(form).Single(c => c.Name == "lblDescription");
            Assert.AreEqual(Plugin.PluginDescription, label.Text);

            var needed = System.Windows.Forms.TextRenderer.MeasureText(label.Text, label.Font, new Size(label.Width, int.MaxValue), System.Windows.Forms.TextFormatFlags.WordBreak);
            Assert.IsTrue(label.Height >= needed.Height, "The description needs " + needed.Height + " px but has " + label.Height + ".");

            for (System.Windows.Forms.Control child = label; child != form; child = child.Parent)
                Assert.IsTrue(child.Parent.ClientRectangle.Contains(child.Bounds), child.Name + " does not fit in its parent.");
        }

        private static System.Collections.Generic.IEnumerable<System.Windows.Forms.Control> All(System.Windows.Forms.Control parent)
        {
            foreach (System.Windows.Forms.Control child in parent.Controls)
            {
                yield return child;
                foreach (var grandChild in All(child)) yield return grandChild;
            }
        }
    }
}
