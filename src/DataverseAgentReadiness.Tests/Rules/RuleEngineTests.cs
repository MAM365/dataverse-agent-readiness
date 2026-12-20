using System;
using System.Linq;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Rules
{
    [TestClass]
    public class RuleEngineTests
    {
        private sealed class FailingRule : TableRule
        {
            public override string Id => "X01";

            public override Severity Severity => Severity.Low;

            public override Finding Evaluate(TableInfo table, RuleContext context) => throw new InvalidOperationException("broken");
        }

        [TestMethod]
        public void Catalog_HasEachRuleOnce()
        {
            CollectionAssert.AreEqual(
                new[] { "T01", "T02", "T03", "T04", "T05", "T06", "T07", "T08", "T09", "C01", "C02", "C03", "C04", "C05", "C06", "K01", "K02", "K03" },
                RuleEngine.CreateCatalog().Select(r => r.Id).ToArray());
        }

        [TestMethod]
        public void RealProjectTable_TriggersExpectedRules()
        {
            var scan = new ScanResult { SearchStatus = SampleTables.SearchStatus, Tables = { SampleTables.Project() } };

            CollectionAssert.AreEquivalent(
                new[]
                {
                    "T01", "T03", "T05", "T07",
                    "C01 mam_amt_val", "C01 mam_iban", "C01 mam_newcolumn", "C01 mam_ref_code", "C01 mam_stat",
                    "C03 mam_amt_val", "C03 mam_newcolumn", "C03 mam_ref_code",
                    "C04 mam_amt_val", "C04 mam_ref_code"
                },
                RuleTester.RunAll(scan).ToArray());
            Assert.AreEqual(0, scan.Issues.Count);
            Assert.AreEqual(ComponentOrigin.Customer, scan.Tables[0].Origin);
        }

        [TestMethod]
        public void RealAccount_TriggersOnlyC06()
        {
            var scan = new ScanResult { SearchStatus = SampleTables.SearchStatus, Tables = { SampleTables.Account() } };

            CollectionAssert.AreEquivalent(new[] { "C06 emailaddress1", "C06 telephone1", "C06 telephone2" }, RuleTester.RunAll(scan).ToArray());
        }

        [TestMethod]
        public void TechnicalMicrosoftTable_GetsIndexingAndQuickFindRulesOnlyWhenAlwaysIncluded()
        {
            var table = new TableInfo
            {
                LogicalName = "workqueue",
                SchemaName = "workqueue",
                IsCustom = true,
                IsManaged = true,
                IsCustomizable = true,
                IsValidForAdvancedFind = true,
                IsUserOwned = true,
                CanEnableSyncToExternalSearchIndex = true,
                ChangeTrackingEnabled = false,
                PrimaryNameAttribute = "name",
                QuickFind = new QuickFindInfo { Exists = true, FindColumns = { "name" } }
            };
            var scan = new ScanResult { SearchStatus = SampleTables.SearchStatus, Tables = { table } };

            Assert.AreEqual(0, RuleTester.RunAll(scan).Count);
            Assert.AreEqual(ComponentOrigin.Microsoft, table.Origin);

            var settings = new RuleSettings { AlwaysIncludedMicrosoftTables = { "WorkQueue" } };
            new RuleEngine(settings).Evaluate(scan);

            CollectionAssert.AreEquivalent(new[] { "T05", "T07" }, scan.Findings.Select(f => f.RuleId).ToArray());
        }

        [TestMethod]
        public void CustomerColumnOnMicrosoftTable_IsChecked()
        {
            var table = SampleTables.Account();
            table.Columns.Add(SampleTables.Column("mam_score", "Score", ColumnKind.WholeNumber));
            var scan = new ScanResult { SearchStatus = SampleTables.SearchStatus, Tables = { table } };

            var findings = RuleTester.RunAll(scan);

            CollectionAssert.IsSubsetOf(new[] { "C01 mam_score", "C04 mam_score" }, findings.ToArray());
            Assert.IsFalse(findings.Contains("C01 emailaddress1"));
        }

        [TestMethod]
        public void SearchNotProvisioned_ReportsT09OnceAndT05AsNotEvaluatedOnce()
        {
            var scan = new ScanResult
            {
                SearchStatus = new SearchStatusInfo { Status = SearchProvisioningStatus.NotProvisioned },
                Tables = { SampleTables.Project(), SampleTables.ServiceContract() }
            };

            var findings = RuleTester.RunAll(scan);

            Assert.AreEqual(1, findings.Count(f => f == "T09"));
            Assert.IsFalse(findings.Contains("T05"));
            Assert.AreEqual("T05", scan.Issues.Single().Scope);
        }

        [TestMethod]
        public void FailingRule_IsRecordedAndOthersContinue()
        {
            var scan = new ScanResult { Tables = { SampleTables.Project() } };

            new RuleEngine(new RuleSettings(), new IRule[] { new FailingRule(), new T01TableDescriptionEmpty() }).Evaluate(scan);

            Assert.AreEqual("X01 on mam_prj1", scan.Issues.Single().Scope);
            Assert.AreEqual("T01", scan.Findings.Single().RuleId);
        }
    }
}
