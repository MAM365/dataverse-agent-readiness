using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class C03ColumnNameTechnicalTests
    {
        private readonly C03ColumnNameTechnical rule = new C03ColumnNameTechnical();

        [TestMethod]
        public void RealTable_ReportsUnderscoresAndPlaceholder()
        {
            CollectionAssert.AreEqual(new[] { "mam_amt_val", "mam_newcolumn", "mam_ref_code" }, rule.CheckColumns(SampleTables.Project()));
        }

        [TestMethod]
        public void RealServiceContractPlaceholder_IsReported()
        {
            StringAssert.Contains(rule.Check(SampleTables.ServiceContract().Columns[0]).Message, "placeholder");
        }
    }
}
