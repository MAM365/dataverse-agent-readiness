using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class C01ColumnDescriptionEmptyTests
    {
        private readonly C01ColumnDescriptionEmpty rule = new C01ColumnDescriptionEmpty();

        [TestMethod]
        public void EmptyDescription_IsReportedAsAiFixable()
        {
            var finding = rule.Check(SampleTables.Column("cr123_name", "Name", ColumnKind.Text));

            Assert.AreEqual("C01", finding.RuleId);
            Assert.AreEqual(Severity.Medium, finding.Severity);
            Assert.AreEqual("cr123_name", finding.ColumnLogicalName);
            Assert.AreEqual(Fixability.Ai, finding.Fixability);
        }

        [TestMethod]
        public void EmptyDescription_OnColumnThatCannotBeCustomized_IsNotFixable()
        {
            var column = SampleTables.Column("cr123_name", "Name", ColumnKind.Text);
            column.IsCustomizable = false;

            Assert.AreEqual(Fixability.None, rule.Check(column).Fixability);
        }

        [TestMethod]
        public void RealContractTitleDescription_Passes()
        {
            Assert.AreEqual(0, rule.CheckColumns(SampleTables.ServiceContract()).Length);
        }
    }
}
