using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class C02ColumnDescriptionTooShortTests
    {
        private readonly C02ColumnDescriptionTooShort rule = new C02ColumnDescriptionTooShort();

        [TestMethod]
        public void RealContractTitleDescription_IsReported()
        {
            var finding = rule.Check(SampleTables.ServiceContract().Columns[0]);

            Assert.AreEqual(Severity.Low, finding.Severity);
            StringAssert.Contains(finding.Message, "\"Contract Title\" has 14 characters");
        }

        [TestMethod]
        [DataRow("1234567890123456789", true)]
        [DataRow("12345678901234567890", false)]
        [DataRow("expected delivery date", true)]
        [DataRow("", false)]
        public void Description_IsChecked(string description, bool isReported)
        {
            var column = SampleTables.Column("cr123_date", "Expected Delivery Date", ColumnKind.DateTime);
            column.Description = SampleTables.Text(description);

            Assert.AreEqual(isReported, rule.Check(column) != null);
        }
    }
}
