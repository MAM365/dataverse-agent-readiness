using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class T07QuickFindOnlyPrimaryNameTests
    {
        private readonly T07QuickFindOnlyPrimaryName rule = new T07QuickFindOnlyPrimaryName();

        [TestMethod]
        public void RealTableSearchingOnlyItsPrimaryName_IsReported()
        {
            Assert.IsNotNull(rule.Check(SampleTables.Project()));
        }

        [TestMethod]
        public void RelatedTableFindColumns_DoNotCount()
        {
            var table = SampleTables.Project();
            table.QuickFind.RelatedFindColumns.Add("owner.fullname");

            Assert.IsNotNull(rule.Check(table));
        }

        [TestMethod]
        public void OtherFindColumn_Passes()
        {
            var table = SampleTables.Project();
            table.QuickFind.FindColumns.Add("mam_ref_code");

            Assert.IsNull(rule.Check(table));
        }

        [TestMethod]
        public void MissingOrUnreadableView_IsSkipped()
        {
            var table = SampleTables.Project();

            table.QuickFind = null;
            Assert.IsNull(rule.Check(table));
            table.QuickFind = new QuickFindInfo { Exists = false };
            Assert.IsNull(rule.Check(table));
            table.QuickFind = new QuickFindInfo { Exists = true, Error = "bad xml" };
            Assert.IsNull(rule.Check(table));
        }

        [TestMethod]
        public void AppliesToMicrosoftTables()
        {
            Assert.IsTrue(rule.AppliesToMicrosoftTables);
        }
    }
}
