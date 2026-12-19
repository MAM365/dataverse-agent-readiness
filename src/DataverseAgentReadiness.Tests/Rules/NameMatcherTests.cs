using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class NameMatcherTests
    {
        private readonly RuleSettings settings = new RuleSettings();

        [TestMethod]
        [DataRow("cr123_IBANNumber", "Account", "iban")]
        [DataRow("cr123_value", "Customer IBAN", "iban")]
        [DataRow("cr123_e_mail", "Contact", "email")]
        [DataRow("cr123_dateofbirth", "Date", "birth")]
        [DataRow("cr123_classname", "Class", null)]
        [DataRow("cr123_cubicmeters", "Volume", null)]
        [DataRow("iban_volume", "Volume", null)]
        public void FindWord_MatchesShortWordsWholeAndLongWordsAnywhere(string schemaName, string displayName, string expected)
        {
            Assert.AreEqual(expected, NameMatcher.FindWord(SampleTables.Column(schemaName, displayName, ColumnKind.Text), settings.SensitiveWords));
        }

        [TestMethod]
        [DataRow("New column", true)]
        [DataRow("New Column 1", true)]
        [DataRow("New Table", true)]
        [DataRow("new table2", true)]
        [DataRow("cr123_Project", true)]
        [DataRow("amt_val", true)]
        [DataRow("prj1", true)]
        [DataRow("Office365 licence", false)]
        [DataRow("ISO9001", false)]
        [DataRow("Address 1", false)]
        [DataRow("New column header", false)]
        [DataRow("Project", false)]
        [DataRow("", false)]
        public void FindTechnicalNameReason_DetectsTechnicalAndPlaceholderNames(string displayName, bool isTechnical)
        {
            Assert.AreEqual(isTechnical, NameMatcher.FindTechnicalNameReason(displayName, "cr123_Project", settings.PlaceholderNames) != null);
        }

        [TestMethod]
        public void FindTechnicalNameReason_UsesConfiguredPlaceholders()
        {
            Assert.IsNotNull(NameMatcher.FindTechnicalNameReason("Nouvelle colonne 2", "cr123_x", new[] { "Nouvelle colonne" }));
        }
    }
}
