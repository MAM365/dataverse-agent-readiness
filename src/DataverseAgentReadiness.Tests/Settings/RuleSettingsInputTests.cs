using System.Linq;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Settings;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Settings
{
    [TestClass]
    public class RuleSettingsInputTests
    {
        [TestMethod]
        public void ParseList_TrimsAndRemovesEmptyLinesAndDuplicates()
        {
            CollectionAssert.AreEqual(new[] { "email", "phone" }, RuleSettingsInput.ParseList(" email \r\n\r\nphone\nEMAIL\n ").ToArray());
            Assert.AreEqual(0, RuleSettingsInput.ParseList(null).Count);
        }

        [TestMethod]
        public void DefaultSettings_AreValid()
        {
            Assert.AreEqual(0, RuleSettingsInput.Validate(new RuleSettings()).Count);
        }

        [TestMethod]
        public void InvalidEntries_AreNamed()
        {
            var errors = RuleSettingsInput.Validate(new RuleSettings
            {
                SensitiveWords = new[] { "email", "national id" }, MicrosoftPrefixes = new[] { "msdyn_" }, AlwaysIncludedMicrosoftTables = new[] { "my table" }
            });

            Assert.AreEqual(3, errors.Count);
            Assert.AreEqual("Sensitive words: use letters and digits only, without spaces (national id).", errors[0]);
            StringAssert.Contains(errors[1], "msdyn_");
            StringAssert.Contains(errors[2], "my table");
        }
    }
}
