using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class ColumnScopeTests
    {
        private readonly RuleSettings settings = new RuleSettings();

        [TestMethod]
        public void CustomColumn_IsInScope()
        {
            Assert.IsTrue(ColumnScope.IsInScope(SampleTables.Column("cr123_name", "Name", ColumnKind.Text), settings));
        }

        [TestMethod]
        public void HelperUnreadableAndPrimaryKeyColumns_AreNeverChecked()
        {
            var helper = SampleTables.Column("cr123_ownername", "Owner", ColumnKind.Text);
            helper.AttributeOf = "cr123_owner";
            var unreadable = SampleTables.Column("cr123_hidden", "Hidden", ColumnKind.Text);
            unreadable.IsValidForRead = false;
            var primaryKey = SampleTables.Column("cr123_projectid", "Project", ColumnKind.UniqueIdentifier);
            primaryKey.IsPrimaryId = true;

            foreach (var column in new[] { helper, unreadable, primaryKey })
            {
                Assert.IsFalse(ColumnScope.IsReadable(column), column.LogicalName);
                Assert.IsFalse(ColumnScope.IsInScope(column, settings), column.LogicalName);
            }
        }

        [TestMethod]
        public void BaseCurrencyColumn_IsOutOfScope()
        {
            Assert.IsFalse(ColumnScope.IsInScope(SampleTables.Column("cr123_total_base", "Total (Base)", ColumnKind.Money), settings));
        }

        [TestMethod]
        public void SystemColumns_AreInScopeOnlyOnRequest_ExceptAuditColumns()
        {
            var email = SampleTables.SystemColumn("emailaddress1", "Email", ColumnKind.Text);
            var createdOn = SampleTables.SystemColumn("createdon", "Created On", ColumnKind.DateTime);
            Assert.IsFalse(ColumnScope.IsInScope(email, settings));

            settings.IncludeSystemColumns = true;

            Assert.IsTrue(ColumnScope.IsInScope(email, settings));
            Assert.IsFalse(ColumnScope.IsInScope(createdOn, settings));
        }
    }
}
