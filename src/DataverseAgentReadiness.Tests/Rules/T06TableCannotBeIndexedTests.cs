using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class T06TableCannotBeIndexedTests
    {
        private readonly T06TableCannotBeIndexed rule = new T06TableCannotBeIndexed();

        [TestMethod]
        public void TableThatCanNeverBeIndexed_IsReportedAsInformation()
        {
            var table = SampleTables.Project();
            table.CanEnableSyncToExternalSearchIndex = false;

            var finding = rule.Check(table);

            Assert.AreEqual(Severity.Info, finding.Severity);
            Assert.AreEqual(Fixability.None, finding.Fixability);
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(null)]
        public void OtherTables_Pass(bool? canBeIndexed)
        {
            var table = SampleTables.Project();
            table.CanEnableSyncToExternalSearchIndex = canBeIndexed;

            Assert.IsNull(rule.Check(table));
        }
    }
}
