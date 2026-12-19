using System.Linq;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class C06SensitiveColumnSearchableTests
    {
        private static readonly string[] AccountContactColumns = { "emailaddress1", "telephone1", "telephone2" };

        private readonly C06SensitiveColumnSearchable rule = new C06SensitiveColumnSearchable();

        private Finding CheckProjectColumn(string logicalName, TableInfo table)
        {
            return rule.Evaluate(table, table.Columns.Single(c => c.LogicalName == logicalName), RuleTester.Context(SampleTables.SearchStatus));
        }

        [TestMethod]
        public void RealAccount_ReportsIndexedContactColumnsOnly()
        {
            var table = SampleTables.Account();
            table.QuickFind = null;

            CollectionAssert.AreEqual(AccountContactColumns, rule.CheckColumns(table));
        }

        [TestMethod]
        public void RealAccount_WithoutSearchStatus_ReportsQuickFindColumns()
        {
            CollectionAssert.AreEqual(AccountContactColumns, rule.CheckColumns(SampleTables.Account(), null));
        }

        [TestMethod]
        public void RealIban_OutsideQuickFindAndIndex_Passes()
        {
            Assert.IsNull(CheckProjectColumn("mam_iban", SampleTables.Project()));
        }

        [TestMethod]
        public void Iban_AddedToQuickFindOfTableNotIndexed_IsReportedAsFutureExposure()
        {
            var table = SampleTables.Project();
            table.QuickFind.ViewColumns.Add("mam_iban");

            var finding = CheckProjectColumn("mam_iban", table);

            Assert.AreEqual(Severity.High, finding.Severity);
            StringAssert.Contains(finding.Message, "\"iban\"");
            StringAssert.Contains(finding.Message, "will be indexed if");
        }

        [TestMethod]
        public void QuickFindColumn_OnTableThatCanNeverBeIndexed_Passes()
        {
            var table = SampleTables.Project();
            table.QuickFind.ViewColumns.Add("mam_iban");
            table.CanEnableSyncToExternalSearchIndex = false;

            Assert.IsNull(CheckProjectColumn("mam_iban", table));
        }

        [TestMethod]
        public void SecuredColumn_IsReportedWhateverItsName()
        {
            var table = SampleTables.Project();
            table.Columns.Single(c => c.LogicalName == "mam_newcolumn").IsSecured = true;

            StringAssert.Contains(CheckProjectColumn("mam_newcolumn", table).Message, "column security is enabled");
        }

        [TestMethod]
        public void ChecksSystemColumnsToo()
        {
            Assert.IsTrue(rule.AppliesToAllReadableColumns);
        }
    }
}
