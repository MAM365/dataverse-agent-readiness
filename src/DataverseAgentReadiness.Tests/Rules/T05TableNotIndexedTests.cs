using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class T05TableNotIndexedTests
    {
        private readonly T05TableNotIndexed rule = new T05TableNotIndexed();

        [TestMethod]
        public void TableAbsentFromRealSearchStatus_IsReported()
        {
            Assert.IsNotNull(rule.Check(SampleTables.Project()));
        }

        [TestMethod]
        public void TablePresentInRealSearchStatus_Passes()
        {
            Assert.IsNull(rule.Check(SampleTables.Account()));
        }

        [TestMethod]
        public void TableThatCanNeverBeIndexed_IsLeftToT06()
        {
            var table = SampleTables.Project();
            table.CanEnableSyncToExternalSearchIndex = false;

            Assert.IsNull(rule.Check(table));
        }

        [TestMethod]
        [DataRow(SearchProvisioningStatus.Provisioned, true)]
        [DataRow(SearchProvisioningStatus.NotProvisioned, false)]
        [DataRow(SearchProvisioningStatus.ProvisioningInProgress, false)]
        [DataRow(SearchProvisioningStatus.Unknown, false)]
        public void IsEvaluatedOnlyWhenSearchIsProvisioned(SearchProvisioningStatus status, bool isEvaluated)
        {
            Assert.AreEqual(isEvaluated, rule.GetNotEvaluatedReason(RuleTester.Context(status)) == null);
        }

        [TestMethod]
        public void UnreadSearchStatus_IsNotEvaluated()
        {
            Assert.IsNotNull(rule.GetNotEvaluatedReason(RuleTester.Context()));
        }

        [TestMethod]
        public void AppliesToMicrosoftTables()
        {
            Assert.IsTrue(rule.AppliesToMicrosoftTables);
        }
    }
}
