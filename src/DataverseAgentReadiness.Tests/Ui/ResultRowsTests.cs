using System.Linq;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Scoring;
using DataverseAgentReadiness.Tests.Fixtures;
using DataverseAgentReadiness.Ui;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Ui
{
    [TestClass]
    public class ResultRowsTests
    {
        [TestMethod]
        public void GetTables_PutsScoredTablesFirstAndCountsFindings()
        {
            var untouched = new TableInfo { LogicalName = "aaduser", CanEnableSyncToExternalSearchIndex = false };
            var rows = ResultRows.GetTables(Scan(SampleTables.SearchStatus, untouched, SampleTables.Account(), SampleTables.Project()));

            CollectionAssert.AreEqual(new[] { "mam_prj1", "account", "aaduser" }, rows.Select(r => r.Table.LogicalName).ToArray());
            CollectionAssert.AreEqual(new[] { "Not indexed", "Indexed", "Cannot be indexed" }, rows.Select(r => r.SearchStatus).ToArray());
            Assert.AreEqual(3, rows[0].High);
            Assert.AreEqual(11, rows[0].Medium);
            Assert.AreEqual(3, rows[1].High);
            Assert.AreEqual("No", rows[0].Knowledge);
        }

        [TestMethod]
        public void GetFindings_ReturnsOnlyTheTableMostSeriousFirst()
        {
            var scan = Scan(SampleTables.SearchStatus, SampleTables.Account(), SampleTables.Project());

            var rows = ResultRows.GetFindings(scan, scan.Tables[1]);

            Assert.AreEqual(14, rows.Count);
            Assert.AreEqual("C04", rows[0].RuleId);
            Assert.AreEqual("Column mam_amt_val", rows[0].Object);
            Assert.AreEqual("Yes (AI)", rows[0].Fixable);
            Assert.AreEqual("Table", rows.Single(r => r.RuleId == "T05").Object);
            Assert.AreEqual("No (manual)", rows.Single(r => r.RuleId == "T05").Fixable);
        }

        [TestMethod]
        public void GetEnvironment_ListsT09ThenNotEvaluatedItems()
        {
            var rows = ResultRows.GetEnvironment(Scan(new SearchStatusInfo { Status = SearchProvisioningStatus.NotProvisioned }, SampleTables.Project()));

            CollectionAssert.AreEqual(new[] { "T09", string.Empty }, rows.Select(r => r.RuleId).ToArray());
            Assert.AreEqual("T05", rows[1].Object);
            StringAssert.StartsWith(rows[1].Message, "Not evaluated: ");
            Assert.IsNull(rows[1].Severity);
        }

        [TestMethod]
        public void Texts_ShowScoreBandCounterAndPartialScan()
        {
            var scan = Scan(SampleTables.SearchStatus, SampleTables.Account(), SampleTables.Project());
            scan.Environment = new EnvironmentInfo { OrganizationName = "Contoso" };
            Assert.AreEqual(
                "Contoso | Scan duration: 0.0 s | Environment score: 18 / 100 - Not ready | Potentially sensitive columns exposed to search: 3 | Potentially sensitive columns in Quick Find on non-indexed tables: 0",
                ScoreFormatter.FormatStatus(scan));
            Assert.AreEqual("account - Not scored: no column in scope", ScoreFormatter.FormatTable(scan.Tables[0]));
            Assert.AreEqual(
                "mam_prj1 - Score 18 (Not ready): column descriptions 0, table description 0, naming 33, search readiness 50, knowledge n/a",
                ScoreFormatter.FormatTable(scan.Tables[1]));

            scan.WasCancelled = true;
            Assert.AreEqual("Environment score: 18 / 100 - Not ready (partial: scan cancelled)", ScoreFormatter.FormatEnvironment(scan));
        }

        [TestMethod]
        public void FormatTable_ShowsTheReasonOfTheCap()
        {
            var table = new TableInfo { LogicalName = "mam_contract", Score = new TableScore { Value = 74, Band = ScoreBand.PartiallyReady, Cap = ScoreCap.NotIndexed } };
            StringAssert.EndsWith(ScoreFormatter.FormatTable(table), ". Capped: table not indexed by Dataverse search");

            table.Score.Cap = ScoreCap.SearchNotProvisioned;
            StringAssert.EndsWith(ScoreFormatter.FormatTable(table), ". Capped: Dataverse search not provisioned");

            table.Score.Cap = ScoreCap.SensitiveColumns;
            StringAssert.EndsWith(ScoreFormatter.FormatTable(table), ". Capped: potentially sensitive columns (C06)");
        }

        private static ScanResult Scan(SearchStatusInfo search, params TableInfo[] tables)
        {
            var scan = new ScanResult { SearchStatus = search, Knowledge = new KnowledgeInfo(), Tables = tables.ToList() };
            new RuleEngine(new RuleSettings()).Evaluate(scan);
            new ScoreCalculator(new RuleSettings()).Calculate(scan);
            return scan;
        }
    }
}
