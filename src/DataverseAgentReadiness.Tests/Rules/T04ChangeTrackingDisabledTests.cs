using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class T04ChangeTrackingDisabledTests
    {
        private readonly T04ChangeTrackingDisabled rule = new T04ChangeTrackingDisabled();

        [TestMethod]
        [DataRow(false, true)]
        [DataRow(true, false)]
        [DataRow(null, false)]
        public void OnlyDisabledChangeTracking_IsReported(bool? changeTracking, bool isReported)
        {
            var table = SampleTables.Project();
            table.ChangeTrackingEnabled = changeTracking;

            Assert.AreEqual(isReported, rule.Check(table) != null);
        }

        [TestMethod]
        [DataRow(false, false)]
        [DataRow(true, true)]
        [DataRow(null, true)]
        public void TableThatCanNeverBeIndexed_IsLeftToT06(bool? canBeIndexed, bool isReported)
        {
            var table = SampleTables.Project();
            table.ChangeTrackingEnabled = false;
            table.CanEnableSyncToExternalSearchIndex = canBeIndexed;

            Assert.AreEqual(isReported, rule.Check(table) != null);
        }
    }
}
