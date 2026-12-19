using System;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class TableScopeTests
    {
        private static readonly ITableRule QuickFindRule = new T07QuickFindOnlyPrimaryName();
        private static readonly ITableRule DescriptionRule = new T01TableDescriptionEmpty();

        private readonly RuleSettings settings = new RuleSettings();

        [TestMethod]
        [DataRow(ComponentOrigin.Customer)]
        [DataRow(ComponentOrigin.Managed)]
        public void OtherTables_GetEveryRule(ComponentOrigin origin)
        {
            var table = new TableInfo { LogicalName = "cr123_project", IsCustom = true, Origin = origin };

            Assert.IsTrue(TableScope.IsInScope(table, QuickFindRule, settings));
            Assert.IsTrue(TableScope.IsInScope(table, DescriptionRule, settings));
        }

        [TestMethod]
        public void UserFacingMicrosoftTable_GetsOnlyRulesThatSupportMicrosoftTables()
        {
            Assert.IsTrue(TableScope.IsInScope(SampleTables.Account(), QuickFindRule, settings));
            Assert.IsFalse(TableScope.IsInScope(SampleTables.Account(), DescriptionRule, settings));
        }

        [TestMethod]
        public void MicrosoftTableFailingOneCondition_IsOutOfScopeUnlessAlwaysIncluded()
        {
            var changes = new Action<TableInfo>[]
            {
                t => t.IsCustom = true,
                t => t.IsValidForAdvancedFind = false,
                t => t.IsCustomizable = false,
                t => t.CanEnableSyncToExternalSearchIndex = false,
                t => t.IsUserOwned = false,
                t => t.IsIntersect = true
            };

            for (var i = 0; i < changes.Length; i++)
            {
                var table = SampleTables.Account();
                changes[i](table);

                Assert.IsFalse(TableScope.IsInScope(table, QuickFindRule, settings), "Condition " + i);
                Assert.IsTrue(TableScope.IsInScope(table, QuickFindRule, new RuleSettings { AlwaysIncludedMicrosoftTables = { "account" } }), "Condition " + i);
            }
        }

        [TestMethod]
        public void AlwaysIncludedList_IsEmptyByDefaultAndDoesNotAddOtherRules()
        {
            Assert.AreEqual(0, settings.AlwaysIncludedMicrosoftTables.Count);

            settings.AlwaysIncludedMicrosoftTables.Add("account");

            Assert.IsFalse(TableScope.IsInScope(SampleTables.Account(), DescriptionRule, settings));
        }
    }
}
