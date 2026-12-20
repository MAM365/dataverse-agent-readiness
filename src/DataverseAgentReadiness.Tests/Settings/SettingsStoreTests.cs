using System;
using System.IO;
using System.Linq;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Settings;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using XrmToolBox.Extensibility;

namespace DataverseAgentReadiness.Tests.Settings
{
    /// <summary>Uses the real SettingsManager of XrmToolBox in a temporary folder.</summary>
    [TestClass]
    public class SettingsStoreTests
    {
        private readonly SettingsStore store = new SettingsStore();

        [TestInitialize]
        public void ClearSettings() => TestSetup.ClearSettings();

        [TestCleanup]
        public void Clean() => TestSetup.ClearSettings();

        [TestMethod]
        public void WithoutFile_TheDefaultsAreUsed()
        {
            AssertEqual(new RuleSettings(), store.Load().ToRuleSettings());
            Assert.IsNull(store.LoadError);
        }

        [TestMethod]
        public void SavedRules_AreReadBack()
        {
            var rules = new RuleSettings
            {
                MinimumTableDescriptionLength = 40, MinimumColumnDescriptionLength = 25, MinimumKnowledgeDescriptionLength = 80,
                SensitiveWords = { "salaire", "t\u00e9l\u00e9phone" }, CodeWords = { "sku" }, MicrosoftPrefixes = { "contoso" }, PlaceholderNames = new string[0],
                AlwaysIncludedMicrosoftTables = { "msdyn_project" }, GeneratedKnowledgeDescriptions = { "Cette source <r\u00e9pond> & aide" }
            };
            var settings = new PluginSettings { IncludeSystemColumns = true };
            settings.SetRules(rules);
            store.Save(settings);

            var loaded = new SettingsStore().Load();
            AssertEqual(rules, loaded.ToRuleSettings());
            Assert.IsTrue(loaded.ToRuleSettings().IncludeSystemColumns);
        }

        [TestMethod]
        public void OnlyChangedRules_AreStored()
        {
            var settings = new PluginSettings();
            settings.SetRules(new RuleSettings { MinimumTableDescriptionLength = 40 });

            Assert.AreEqual(40, settings.MinimumTableDescriptionLength);
            Assert.IsNull(settings.MinimumColumnDescriptionLength);
            Assert.IsNull(settings.SensitiveWords);

            settings.SetRules(new RuleSettings());
            Assert.IsNull(settings.MinimumTableDescriptionLength);
        }

        [TestMethod]
        public void InvalidValuesInTheFile_AreIgnored()
        {
            var rules = new PluginSettings
            {
                MinimumTableDescriptionLength = -5, MinimumColumnDescriptionLength = 100000, GeneratedKnowledgeDescriptions = new[] { "", " ", "Text" }
            }.ToRuleSettings();

            Assert.AreEqual(30, rules.MinimumTableDescriptionLength);
            Assert.AreEqual(20, rules.MinimumColumnDescriptionLength);
            Assert.AreEqual("Text", rules.GeneratedKnowledgeDescriptions.Single());
        }

        [TestMethod]
        public void DamagedFile_GivesTheDefaultsAndAnErrorUntilSaved()
        {
            store.Save(new PluginSettings { IncludeSystemColumns = true });
            File.WriteAllText(Directory.GetFiles(Paths.SettingsPath).Single(), "<PluginSettings><oops");

            AssertEqual(new RuleSettings(), store.Load().ToRuleSettings());
            Assert.IsNotNull(store.LoadError);

            store.Save(new PluginSettings());
            store.Load();
            Assert.IsNull(store.LoadError);
        }

        [TestMethod]
        public void Solutions_AreKeptPerConnection()
        {
            Guid first = Guid.NewGuid(), second = Guid.NewGuid();
            store.SaveSolutions(first, new[] { "Samples", "Default" });
            store.SaveSolutions(second, new[] { "Other" });
            store.SaveSolutions(null, new[] { "Ignored" });
            store.Save(new PluginSettings());

            CollectionAssert.AreEqual(new[] { "Samples", "Default" }, store.LoadSolutions(first).ToArray());
            CollectionAssert.AreEqual(new[] { "Other" }, store.LoadSolutions(second).ToArray());
            Assert.AreEqual(0, store.LoadSolutions(Guid.NewGuid()).Count);
            Assert.AreEqual(0, store.LoadSolutions(null).Count);
        }

        private static void AssertEqual(RuleSettings expected, RuleSettings actual)
        {
            Assert.AreEqual(expected.MinimumTableDescriptionLength, actual.MinimumTableDescriptionLength);
            Assert.AreEqual(expected.MinimumColumnDescriptionLength, actual.MinimumColumnDescriptionLength);
            Assert.AreEqual(expected.MinimumKnowledgeDescriptionLength, actual.MinimumKnowledgeDescriptionLength);
            CollectionAssert.AreEqual(expected.SensitiveWords.ToArray(), actual.SensitiveWords.ToArray());
            CollectionAssert.AreEqual(expected.CodeWords.ToArray(), actual.CodeWords.ToArray());
            CollectionAssert.AreEqual(expected.PlaceholderNames.ToArray(), actual.PlaceholderNames.ToArray());
            CollectionAssert.AreEqual(expected.MicrosoftPrefixes.ToArray(), actual.MicrosoftPrefixes.ToArray());
            CollectionAssert.AreEqual(expected.AlwaysIncludedMicrosoftTables.ToArray(), actual.AlwaysIncludedMicrosoftTables.ToArray());
            CollectionAssert.AreEqual(expected.GeneratedKnowledgeDescriptions.ToArray(), actual.GeneratedKnowledgeDescriptions.ToArray());
        }
    }
}
