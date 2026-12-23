using System.Linq;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Scoring;
using DataverseAgentReadiness.Tests.Fixtures;
using DataverseAgentReadiness.Ui;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Scoring
{
    [TestClass]
    public class ScoreCalculatorTests
    {
        private static readonly RuleSettings Settings = new RuleSettings();

        [TestMethod]
        public void PerfectTable_Scores100WithoutKnowledge()
        {
            var score = Score(GoodTable());

            Assert.AreEqual(100, score.Value);
            Assert.AreEqual(ScoreBand.AgentReady, score.Band);
            Assert.AreEqual(2, score.InScopeColumnCount);
            Assert.IsNull(score.Knowledge);
        }

        [TestMethod]
        public void RealProjectTable_ScoresEachPart()
        {
            var score = Score(SampleTables.Project(), SampleTables.SearchStatus);

            Assert.AreEqual(0, score.DescriptionCoverage);
            Assert.AreEqual(0, score.TableDescription);
            Assert.AreEqual(100.0 / 3, score.Naming.Value, 0.001); // 2 of 6 names: IBAN and Stat.
            Assert.AreEqual(50, score.SearchReadiness);
            Assert.AreEqual(18, score.Value); // (15 x 33.3 + 20 x 50) / 85
            Assert.AreEqual(ScoreBand.NotReady, score.Band);
        }

        [TestMethod]
        public void SearchNotProvisioned_CountsSearchReadinessAsZeroAndCapsAt74()
        {
            var score = Score(GoodTable(), new SearchStatusInfo { Status = SearchProvisioningStatus.NotProvisioned });

            Assert.AreEqual(0, score.SearchReadiness);
            Assert.AreEqual(74, score.Value); // 76 (65 / 85) before the cap.
            Assert.AreEqual(ScoreCap.SearchNotProvisioned, score.Cap);
            Assert.AreEqual(ScoreBand.PartiallyReady, score.Band);
        }

        [TestMethod]
        public void SearchNotProvisioned_WithASensitiveColumn_TheLowestCapWins()
        {
            var table = GoodTable();
            table.QuickFind.FindColumns.Add("mam_iban");
            table.Columns.Add(Described("mam_iban", "Bank Account", ColumnKind.Text));

            var score = Score(table, new SearchStatusInfo { Status = SearchProvisioningStatus.NotProvisioned });

            Assert.AreEqual(60, score.Value);
            Assert.AreEqual(ScoreCap.SensitiveColumns, score.Cap);
        }

        [TestMethod]
        public void SearchStatusUnknown_LeavesT05Out()
        {
            var table = GoodTable();
            table.ChangeTrackingEnabled = false;

            Assert.AreEqual(200.0 / 3, ScoreWithoutSearchStatus(table).SearchReadiness.Value, 0.001); // T04 fails, T07 and T08 pass.
        }

        [TestMethod]
        public void TableThatCannotBeIndexed_CountsT05AsFailed()
        {
            var table = GoodTable();
            table.CanEnableSyncToExternalSearchIndex = false;

            Assert.AreEqual(75, Score(table).SearchReadiness);
            Assert.AreEqual(75, ScoreWithoutSearchStatus(table).SearchReadiness);
        }

        [TestMethod]
        public void TableThatCannotBeIndexed_CountsHiddenT04AsFailed()
        {
            var table = GoodTable();
            table.ChangeTrackingEnabled = false;
            table.CanEnableSyncToExternalSearchIndex = false;

            var scan = Scan(Indexed(table), table);

            CollectionAssert.AreEqual(new[] { "T06" }, scan.Findings.Select(f => f.RuleId).ToArray());
            Assert.AreEqual(50, scan.Tables[0].Score.SearchReadiness); // T04 and T05 fail, T07 and T08 pass.
        }

        [TestMethod]
        public void UnreadableQuickFind_LeavesT07AndT08Out()
        {
            var table = GoodTable();
            table.QuickFind = null;
            table.ChangeTrackingEnabled = false;

            Assert.AreEqual(50, Score(table).SearchReadiness);
        }

        [TestMethod]
        public void NumericColumn_CountsDouble()
        {
            var table = GoodTable();
            table.Columns.Single(c => c.Kind == ColumnKind.Decimal).Description = LocalizedText.Empty;
            Assert.AreEqual(100.0 / 3, Score(table).DescriptionCoverage.Value, 0.001);

            table = GoodTable();
            table.Columns.Single(c => c.Kind == ColumnKind.Text).Description = LocalizedText.Empty;
            Assert.AreEqual(200.0 / 3, Score(table).DescriptionCoverage.Value, 0.001);
        }

        [TestMethod]
        public void ShortTableDescription_Scores50()
        {
            var table = GoodTable();
            table.Description = SampleTables.Text("Too short");

            Assert.AreEqual(50, Score(table).TableDescription);
        }

        [TestMethod]
        public void SensitiveColumn_CapsTheScoreAt60()
        {
            var table = GoodTable();
            table.QuickFind.FindColumns.Add("mam_iban");
            table.Columns.Add(Described("mam_iban", "Bank Account", ColumnKind.Text));

            var score = Score(table);

            Assert.AreEqual(60, score.Value);
            Assert.AreEqual(ScoreCap.SensitiveColumns, score.Cap);
            Assert.AreEqual(ScoreBand.PartiallyReady, score.Band);
            Assert.AreEqual(1, score.SensitiveColumnCount);
        }

        [TestMethod]
        public void TableMissingFromTheIndex_IsCappedAt74()
        {
            var score = Score(GoodTable(), SampleTables.SearchStatus); // 94 before the cap.

            Assert.AreEqual(74, score.Value);
            Assert.AreEqual(ScoreCap.NotIndexed, score.Cap);
            Assert.AreEqual(ScoreBand.PartiallyReady, score.Band);
        }

        [TestMethod]
        public void BothCaps_TheLowestWins()
        {
            var table = GoodTable();
            table.QuickFind.FindColumns.Add("mam_iban");
            table.Columns.Add(Described("mam_iban", "Bank Account", ColumnKind.Text));

            var score = Score(table, SampleTables.SearchStatus);

            Assert.AreEqual(60, score.Value);
            Assert.AreEqual(ScoreCap.SensitiveColumns, score.Cap);
        }

        [TestMethod]
        public void TableThatCannotBeIndexed_IsCappedAt74()
        {
            var table = GoodTable();
            table.CanEnableSyncToExternalSearchIndex = false;

            Assert.AreEqual(74, Score(table, SampleTables.SearchStatus).Value);
        }

        [TestMethod]
        public void TableMissingFromTheIndex_DoesNotRaiseALowScore()
        {
            var score = Score(SampleTables.Project(), SampleTables.SearchStatus);

            Assert.AreEqual(18, score.Value);
            Assert.AreEqual(ScoreCap.None, score.Cap);
        }

        [TestMethod]
        public void SearchStatusUnknown_DoesNotCapTheScore()
        {
            var score = ScoreWithoutSearchStatus(GoodTable());

            Assert.AreEqual(100, score.Value);
            Assert.AreEqual(ScoreCap.None, score.Cap);
        }

        [TestMethod]
        public void SensitiveColumns_AreSplitByIndexedAndNonIndexedTables()
        {
            var search = SampleTables.SearchStatus;
            AssertSensitiveColumns(Scan(search, SampleTables.Account(), ProjectWithSecuredQuickFindColumn()), 3, 1);
        }

        [TestMethod]
        public void SensitiveColumns_WhenSearchIsNotProvisioned_AreNotExposed()
        {
            var search = new SearchStatusInfo { Status = SearchProvisioningStatus.NotProvisioned };
            AssertSensitiveColumns(Scan(search, ProjectWithSecuredQuickFindColumn()), 0, 1);
        }

        [TestMethod]
        public void SensitiveColumns_WhenTheSearchStatusIsUnknown_AreNotSplit()
        {
            var scan = Scan(null, ProjectWithSecuredQuickFindColumn());

            AssertSensitiveColumns(scan, null, null);
            Assert.AreEqual(1, scan.Score.SensitiveColumnCount);
            Assert.AreEqual("Potentially sensitive columns (search status not evaluated): 1", ScoreFormatter.FormatSensitiveColumns(scan).Single());
        }

        private static void AssertSensitiveColumns(ScanResult scan, int? exposed, int? notIndexed)
        {
            Assert.AreEqual(exposed, scan.Score.ExposedSensitiveColumnCount);
            Assert.AreEqual(notIndexed, scan.Score.NonIndexedSensitiveColumnCount);
        }

        private static TableInfo ProjectWithSecuredQuickFindColumn()
        {
            var table = SampleTables.Project();
            table.Columns.First(c => table.QuickFind.ViewColumns.Concat(table.QuickFind.FindColumns).Contains(c.LogicalName)).IsSecured = true;
            return table;
        }

        [TestMethod]
        public void SensitiveColumn_DoesNotRaiseALowScore()
        {
            var table = SampleTables.Project();
            table.QuickFind.ViewColumns.Add("mam_iban");

            var score = Score(table, SampleTables.SearchStatus);

            Assert.AreEqual(18, score.Value);
            Assert.AreEqual(ScoreCap.None, score.Cap);
        }

        [TestMethod]
        public void MicrosoftTableWithoutAddedColumns_IsNotScoredButItsSensitiveColumnsCount()
        {
            var scan = Scan(SampleTables.SearchStatus, SampleTables.Account(), SampleTables.Project());

            var account = scan.Tables[0].Score;
            Assert.IsNull(account.Value);
            Assert.AreEqual(ScoreBand.NotScored, account.Band);
            Assert.AreEqual(3, account.SensitiveColumnCount);
            Assert.AreEqual(3, scan.Score.SensitiveColumnCount);
            Assert.AreEqual(18, scan.Score.Value);
            Assert.AreEqual(1, scan.Score.ScoredTableCount);
        }

        [TestMethod]
        public void MicrosoftTableWithAnAddedColumn_IsScoredWithTheRulesThatApply()
        {
            var table = SampleTables.Account();
            table.Columns.Add(Described("mam_segment", "Segment", ColumnKind.Text));

            var score = Score(table, SampleTables.SearchStatus);

            Assert.AreEqual(1, score.InScopeColumnCount);
            Assert.AreEqual(100, score.DescriptionCoverage);
            Assert.IsNull(score.TableDescription);
            Assert.AreEqual(100, score.Naming);
            Assert.AreEqual(100, score.SearchReadiness);
            Assert.AreEqual(60, score.Value);
            Assert.AreEqual(ScoreCap.SensitiveColumns, score.Cap);
        }

        [TestMethod]
        public void MicrosoftTable_IsScoredWhenSystemColumnsAreIncluded()
        {
            var settings = new RuleSettings { IncludeSystemColumns = true };
            var scan = new ScanResult { SearchStatus = SampleTables.SearchStatus, Tables = { SampleTables.Account() } };
            new RuleEngine(settings).Evaluate(scan);
            new ScoreCalculator(settings).Calculate(scan);

            Assert.AreEqual(5, scan.Tables[0].Score.InScopeColumnCount);
            Assert.IsNotNull(scan.Tables[0].Score.Value);
        }

        [TestMethod]
        public void CustomerTableWithoutColumns_IsScoredWithoutWeight()
        {
            var empty = GoodTable();
            empty.LogicalName = "mam_empty";
            empty.Columns.Clear();
            var scan = Scan(SampleTables.SearchStatus, empty);

            Assert.IsNull(empty.Score.DescriptionCoverage);
            Assert.IsNotNull(empty.Score.Value);
            Assert.IsNull(scan.Score.Value);
            Assert.AreEqual(ScoreBand.NotScored, scan.Score.Band);
        }

        [TestMethod]
        public void EnvironmentScore_IsWeightedByInScopeColumns()
        {
            var good = GoodTable();
            var scan = Scan(Indexed(good), good, SampleTables.Project());

            // (100 x 2 columns + 18 x 5 columns) / 7
            Assert.AreEqual(18, scan.Tables[1].Score.Value);
            Assert.AreEqual(41, scan.Score.Value);
            Assert.AreEqual(2, scan.Score.ScoredTableCount);
        }

        [TestMethod]
        public void RuleThatFailed_IsLeftOut()
        {
            var table = GoodTable();
            var column = table.Columns.Single(c => c.Kind == ColumnKind.Text);
            var scan = new ScanResult { SearchStatus = Indexed(table), Tables = { table } };
            scan.Findings.Add(new Finding { RuleId = "C01", TableLogicalName = table.LogicalName, ColumnLogicalName = table.Columns.Single(c => c != column).LogicalName });
            scan.Issues.Add(new CollectionIssue { RuleId = "C02", TableLogicalName = table.LogicalName, ColumnLogicalName = column.LogicalName });
            scan.Issues.Add(new CollectionIssue { RuleId = "T01", TableLogicalName = table.LogicalName });
            scan.Issues.Add(new CollectionIssue { RuleId = "T04", TableLogicalName = table.LogicalName });

            new ScoreCalculator(Settings).Calculate(scan);

            Assert.AreEqual(0, table.Score.DescriptionCoverage);
            Assert.IsNull(table.Score.TableDescription);
            Assert.AreEqual(100, table.Score.SearchReadiness);
        }

        [TestMethod]
        [DataRow(null, ScoreBand.NotScored)]
        [DataRow(0, ScoreBand.NotReady)]
        [DataRow(49, ScoreBand.NotReady)]
        [DataRow(50, ScoreBand.PartiallyReady)]
        [DataRow(74, ScoreBand.PartiallyReady)]
        [DataRow(75, ScoreBand.AgentReady)]
        [DataRow(100, ScoreBand.AgentReady)]
        public void GetBand_UsesTheSpecLimits(int? score, ScoreBand expected)
        {
            Assert.AreEqual(expected, ScoreCalculator.GetBand(score));
        }

        private static TableScore Score(TableInfo table, SearchStatusInfo search = null) => Scan(search ?? Indexed(table), table).Tables[0].Score;

        private static TableScore ScoreWithoutSearchStatus(TableInfo table) => Scan(null, table).Tables[0].Score;

        private static ScanResult Scan(SearchStatusInfo search, params TableInfo[] tables)
        {
            var scan = new ScanResult { SearchStatus = search, Tables = tables.ToList() };
            new RuleEngine(Settings).Evaluate(scan);
            new ScoreCalculator(Settings).Calculate(scan);
            return scan;
        }

        private static SearchStatusInfo Indexed(TableInfo table)
        {
            return new SearchStatusInfo { Status = SearchProvisioningStatus.Provisioned, Tables = { [table.LogicalName] = new SearchTableStatus() } };
        }

        private static TableInfo GoodTable()
        {
            return new TableInfo
            {
                LogicalName = "mam_contract",
                SchemaName = "mam_Contract",
                DisplayName = SampleTables.Text("Contract"),
                Description = SampleTables.Text("A service agreement signed with a customer."),
                IsCustom = true,
                IsCustomizable = true,
                ChangeTrackingEnabled = true,
                CanEnableSyncToExternalSearchIndex = true,
                PrimaryNameAttribute = "mam_title",
                Columns = { Described("mam_title", "Title", ColumnKind.Text), Described("mam_amount", "Amount", ColumnKind.Decimal) },
                QuickFind = new QuickFindInfo { Exists = true, FindColumns = { "mam_title", "mam_summary" } }
            };
        }

        private static ColumnInfo Described(string name, string displayName, ColumnKind kind)
        {
            var column = SampleTables.Column(name, displayName, kind);
            column.Description = SampleTables.Text("A complete description of " + displayName + ".");
            return column;
        }
    }
}
