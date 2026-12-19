using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class T01TableDescriptionEmptyTests
    {
        private readonly T01TableDescriptionEmpty rule = new T01TableDescriptionEmpty();

        [TestMethod]
        public void EmptyDescription_IsReportedAsAiFixable()
        {
            var finding = rule.Check(SampleTables.Project());

            Assert.AreEqual("T01", finding.RuleId);
            Assert.AreEqual(Severity.High, finding.Severity);
            Assert.AreEqual("mam_prj1", finding.TableLogicalName);
            Assert.AreEqual(Fixability.Ai, finding.Fixability);
        }

        [TestMethod]
        public void EmptyDescription_OnTableThatCannotBeCustomized_IsNotFixable()
        {
            var table = SampleTables.Project();
            table.IsCustomizable = false;

            Assert.AreEqual(Fixability.None, rule.Check(table).Fixability);
        }

        [TestMethod]
        public void AnyDescription_Passes()
        {
            var table = SampleTables.Project();
            table.Description = SampleTables.Text("Project");

            Assert.IsNull(rule.Check(table));
        }
    }
}
