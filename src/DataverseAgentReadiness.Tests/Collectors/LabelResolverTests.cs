using System.Linq;
using DataverseAgentReadiness.Collectors;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;

namespace DataverseAgentReadiness.Tests.Collectors
{
    [TestClass]
    public class LabelResolverTests
    {
        [TestMethod]
        public void Resolve_NullLabel_ReturnsEmpty()
        {
            Assert.IsTrue(LabelResolver.Resolve(null, 1033).IsEmpty);
        }

        [TestMethod]
        public void Resolve_UsesUserLocalizedLabelFirst()
        {
            var label = new Label(new LocalizedLabel("Projet", 1036), new[] { new LocalizedLabel("Project", 1033), new LocalizedLabel("Projet", 1036) });

            var result = LabelResolver.Resolve(label, 1033);

            Assert.AreEqual("Projet", result.Text);
            Assert.AreEqual(1036, result.LanguageCode);
        }

        [TestMethod]
        public void Resolve_FallsBackToBaseLanguage_WhenUserLabelIsEmpty()
        {
            var label = new Label(new LocalizedLabel(string.Empty, 1036), new[] { new LocalizedLabel("Project", 1033) });

            var result = LabelResolver.Resolve(label, 1033);

            Assert.AreEqual("Project", result.Text);
            Assert.AreEqual(1033, result.LanguageCode);
        }

        [TestMethod]
        public void GetAll_ReturnsEveryLanguageWithAText()
        {
            var label = new Label { LocalizedLabels = { new LocalizedLabel("Project", 1033), new LocalizedLabel(" ", 1031), new LocalizedLabel("Projet", 1036) } };

            CollectionAssert.AreEqual(new[] { 1033, 1036 }, LabelResolver.GetAll(label).Select(t => t.LanguageCode).ToArray());
            Assert.AreEqual(0, LabelResolver.GetAll(null).Count);
        }

        [TestMethod]
        public void Resolve_ReturnsEmpty_WhenNoLabelInBaseLanguage()
        {
            var label = new Label { LocalizedLabels = { new LocalizedLabel("Projekt", 1031) } };

            Assert.IsTrue(LabelResolver.Resolve(label, 1033).IsEmpty);
        }
    }
}
