using System.Linq;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Scoring;
using DataverseAgentReadiness.Tests.Fixtures;
using DataverseAgentReadiness.Ui;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Scoring
{
    /// <summary>Rules, score and display of tables used as agent knowledge, run together.</summary>
    [TestClass]
    public class KnowledgeScoringTests
    {
        [TestMethod]
        public void SourceFindings_AreCountedOnceButShownUnderEachTable()
        {
            var scan = Scan(SampleKnowledge.Info(SampleKnowledge.Source("All", "Short", "mam_prj1", "mam_servicecontract")));

            Assert.AreEqual(1, scan.Findings.Count(f => f.RuleId == "K01"));
            Assert.AreEqual(1, scan.Findings.Count(f => f.RuleId == "K03"));
            foreach (var table in scan.Tables.Where(t => t.LogicalName != "account"))
            {
                var row = ResultRows.GetFindings(scan, table).Single(r => r.RuleId == "K01");
                Assert.AreEqual("Knowledge source All (Dataverse search)", row.Object);
                Assert.AreEqual(0, table.Score.Knowledge);
            }

            Assert.AreEqual(0, ResultRows.GetEnvironment(scan).Count);
            Assert.AreEqual(3, ResultRows.GetFindings(scan, Table(scan, "account")).Count);
        }

        [TestMethod]
        public void KnowledgeColumn_SaysYesOrNo()
        {
            var rows = ResultRows.GetTables(Scan(SampleKnowledge.Info(SampleKnowledge.Source("All", "Short", "mam_prj1"))));

            Assert.AreEqual("Yes", rows.Single(r => r.Table.LogicalName == "mam_prj1").Knowledge);
            Assert.AreEqual("No", rows.Single(r => r.Table.LogicalName == "account").Knowledge);
        }

        [TestMethod]
        public void MissingSynonymsAndGlossary_DoNotChangeTheScore()
        {
            var source = SampleKnowledge.Source("Projects", SampleKnowledge.GoodDescription, "mam_prj1");
            var without = Scan(SampleKnowledge.Info(source));

            var complete = SampleKnowledge.Info(source).WithSynonyms(source, SampleTables.Project().Columns.Select(c => c.LogicalName).ToArray());
            complete.GlossaryTermCounts[source.Id] = 3;
            var with = Scan(complete);

            Assert.IsTrue(without.Findings.Any(f => f.RuleId == "K02") && without.Findings.Any(f => f.RuleId == "K03"));
            Assert.IsFalse(with.Findings.Any(f => f.RuleId == "K02" || f.RuleId == "K03"));
            Assert.AreEqual(100, Table(without, "mam_prj1").Score.Knowledge);
            Assert.AreEqual(30, Table(without, "mam_prj1").Score.Value); // (15 x 33.3 + 20 x 50 + 15 x 100) / 100
            Assert.AreEqual(30, Table(with, "mam_prj1").Score.Value);
        }

        [TestMethod]
        public void OneSourceWithAShortDescription_FailsTheTable()
        {
            var scan = Scan(SampleKnowledge.Info(
                SampleKnowledge.Source("Good", SampleKnowledge.GoodDescription, "mam_prj1"),
                SampleKnowledge.Source("Bad", "Short", "mam_prj1")));

            Assert.AreEqual(0, Table(scan, "mam_prj1").Score.Knowledge);
            Assert.AreEqual(15, Table(scan, "mam_prj1").Score.Value); // (15 x 33.3 + 20 x 50) / 100
        }

        [TestMethod]
        public void SourceWithoutScannedTable_IsIgnored()
        {
            var scan = Scan(SampleKnowledge.Info(SampleKnowledge.Source("Other", null, "contact")));

            Assert.IsFalse(scan.Findings.Any(f => f.RuleId.StartsWith("K")));
            Assert.IsTrue(scan.Tables.All(t => t.Score.Knowledge == null));
        }

        [TestMethod]
        public void MissingColumnDescription_IsHighOnlyOnKnowledgeTables()
        {
            var used = Scan(SampleKnowledge.Info(SampleKnowledge.Source("All", SampleKnowledge.GoodDescription, "mam_prj1")));
            var unused = Scan(new KnowledgeInfo());

            Assert.IsTrue(used.Findings.Where(f => f.RuleId == "C01").All(f => f.Severity == Severity.High));
            Assert.IsTrue(unused.Findings.Where(f => f.RuleId == "C01").All(f => f.Severity == Severity.Medium));
        }

        [TestMethod]
        public void EnvironmentWithoutSource_HasNothingNotEvaluated()
        {
            var scan = Scan(new KnowledgeInfo());

            Assert.AreEqual(0, scan.Issues.Count);
            Assert.AreEqual(18, Table(scan, "mam_prj1").Score.Value);
        }

        [TestMethod]
        public void UnreadableSources_AreNotEvaluatedAndLeaveTheScoreUnchanged()
        {
            var scan = Scan(null);

            CollectionAssert.IsSubsetOf(new[] { "K01", "K02", "K03" }, scan.Issues.Select(i => i.Scope).ToArray());
            Assert.AreEqual(18, Table(scan, "mam_prj1").Score.Value);
            Assert.IsTrue(ResultRows.GetTables(scan).All(r => r.Knowledge == "Not evaluated"));
            StringAssert.Contains(ScanSummaryFormatter.Format(scan), "Agent knowledge sources: not evaluated");
        }

        [TestMethod]
        public void Details_ListEachSource()
        {
            var source = SampleKnowledge.Source("Projects", null, "mam_prj1");
            var text = ScanSummaryFormatter.Format(Scan(SampleKnowledge.Info(source).WithSynonyms(source, "mam_iban")));

            StringAssert.Contains(text, "Agent knowledge sources: 1");
            StringAssert.Contains(text, "  Projects (Dataverse search): mam_prj1");
            StringAssert.Contains(text, "    Description in agent Helper: (empty)");
            StringAssert.Contains(text, "    Glossary terms: 0");
            StringAssert.Contains(text, "    Columns with synonyms: mam_prj1.mam_iban");
        }

        [TestMethod]
        public void IgnoredSources_AreListedButChangeNothing()
        {
            var ignored = SampleKnowledge.Source("msft_system", null, "mam_prj1", "account");
            ignored.Usages.Clear();
            var scan = Scan(new KnowledgeInfo { IgnoredSources = { ignored } });

            Assert.IsFalse(scan.Findings.Any(f => f.RuleId.StartsWith("K")));
            Assert.IsTrue(scan.Findings.Where(f => f.RuleId == "C01").All(f => f.Severity == Severity.Medium));
            Assert.AreEqual(18, Table(scan, "mam_prj1").Score.Value);
            Assert.IsTrue(ResultRows.GetTables(scan).All(r => r.Knowledge == "No"));
            var text = ScanSummaryFormatter.Format(scan);
            StringAssert.Contains(text, "Agent knowledge sources: 0");
            StringAssert.Contains(text, "Ignored sources (not linked to an agent): 1");
            StringAssert.Contains(text, "  msft_system: mam_prj1, account");
        }

        private static TableInfo Table(ScanResult scan, string name) => scan.Tables.Single(t => t.LogicalName == name);

        private static ScanResult Scan(KnowledgeInfo knowledge)
        {
            var scan = new ScanResult
            {
                SearchStatus = SampleTables.SearchStatus,
                Knowledge = knowledge,
                Tables = { SampleTables.Account(), SampleTables.Project(), SampleTables.ServiceContract() }
            };
            new RuleEngine(new RuleSettings()).Evaluate(scan);
            new ScoreCalculator(new RuleSettings()).Calculate(scan);
            return scan;
        }
    }
}
