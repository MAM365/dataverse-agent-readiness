using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;

namespace DataverseAgentReadiness.Scoring
{
    /// <summary>
    /// Computes the table and environment scores from the findings of the rule engine (see docs/rules.md). Pure.
    /// A check that was not evaluated is left out: it counts neither as passed nor as failed.
    /// </summary>
    public sealed class ScoreCalculator
    {
        private const double DescriptionCoverageWeight = 40;
        private const double TableDescriptionWeight = 10;
        private const double NamingWeight = 15;
        private const double SearchReadinessWeight = 20;
        private const double KnowledgeWeight = 15;

        /// <summary>Highest score of a table with a C06 finding.</summary>
        public const int SensitiveCap = 60;

        /// <summary>
        /// Highest score of a table that Dataverse search does not index, or when search is not provisioned: just below "Agent ready", because Copilot Studio needs Dataverse search
        /// to use a table as knowledge (https://learn.microsoft.com/microsoft-copilot-studio/knowledge-add-dataverse).
        /// </summary>
        public const int NotSearchableCap = AgentReadyFrom - 1;

        private const int PartiallyReadyFrom = 50;
        private const int AgentReadyFrom = 75;

        private static readonly string[] DescriptionRules = { "C01", "C02", "C04" };

        private readonly RuleSettings settings;
        private readonly IDictionary<string, IRule> rules = RuleEngine.CreateCatalog().ToDictionary(r => r.Id);

        /// <summary>Creates the calculator.</summary>
        /// <param name="settings">The settings the rules were run with.</param>
        public ScoreCalculator(RuleSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>Returns the band of a score.</summary>
        public static ScoreBand GetBand(int? score)
        {
            if (!score.HasValue) return ScoreBand.NotScored;
            if (score < PartiallyReadyFrom) return ScoreBand.NotReady;
            return score < AgentReadyFrom ? ScoreBand.PartiallyReady : ScoreBand.AgentReady;
        }

        /// <summary>Fills <see cref="TableInfo.Score"/> and <see cref="ScanResult.Score"/>. Run it after the rule engine.</summary>
        public void Calculate(ScanResult scan)
        {
            if (scan == null) throw new ArgumentNullException(nameof(scan));

            var checks = new Checks(scan);
            var context = new RuleContext(settings, scan.SearchStatus, scan.Knowledge);
            foreach (var table in scan.Tables)
                table.Score = ScoreTable(table, context, checks);

            scan.Score = ScoreEnvironment(scan);
        }

        private static EnvironmentScore ScoreEnvironment(ScanResult scan)
        {
            var scored = scan.Tables.Select(t => t.Score).Where(s => s.Value.HasValue).ToList();
            var totalWeight = scored.Sum(s => s.InScopeColumnCount);
            var value = totalWeight == 0 ? (int?)null : Round((double)scored.Sum(s => s.Value.Value * s.InScopeColumnCount) / totalWeight);

            var sensitive = scan.Findings.Where(f => f.RuleId == "C06").ToList();
            var search = scan.SearchStatus;
            var isIndexKnown = search?.Status == SearchProvisioningStatus.Provisioned || search?.Status == SearchProvisioningStatus.NotProvisioned;
            var exposedCount = isIndexKnown ? sensitive.Count(f => search.Tables.ContainsKey(f.TableLogicalName)) : (int?)null;

            return new EnvironmentScore
            {
                Value = value,
                Band = GetBand(value),
                ScoredTableCount = scored.Count,
                SensitiveColumnCount = sensitive.Count,
                ExposedSensitiveColumnCount = exposedCount,
                NonIndexedSensitiveColumnCount = sensitive.Count - exposedCount
            };
        }

        private TableScore ScoreTable(TableInfo table, RuleContext context, Checks checks)
        {
            var columns = table.Columns.Where(c => ColumnScope.IsInScope(c, settings)).ToList();
            var score = new TableScore
            {
                InScopeColumnCount = columns.Count,
                SensitiveColumnCount = table.Columns.Count(c => checks.HasFinding("C06", table, c))
            };

            // A Microsoft table is scored only through the columns added to it.
            if (table.Origin == ComponentOrigin.Microsoft && columns.Count == 0) return score;

            score.DescriptionCoverage = GetDescriptionCoverage(table, columns, checks);
            score.TableDescription = GetTableDescription(table, context, checks);
            score.Naming = GetNaming(table, columns, context, checks);
            score.SearchReadiness = GetSearchReadiness(table, context, checks);
            score.Knowledge = GetKnowledge(table, context, checks);
            score.Value = Combine(score);

            // The lowest cap comes last, so it wins when both apply.
            if (checks.IsSearchMissing) ApplyCap(score, NotSearchableCap, ScoreCap.SearchNotProvisioned);
            if (IsMissingFromIndex(table, context, checks)) ApplyCap(score, NotSearchableCap, ScoreCap.NotIndexed);
            if (score.SensitiveColumnCount > 0) ApplyCap(score, SensitiveCap, ScoreCap.SensitiveColumns);

            score.Band = GetBand(score.Value);
            return score;
        }

        private static void ApplyCap(TableScore score, int maximum, ScoreCap reason)
        {
            if (!(score.Value > maximum)) return;

            score.Value = maximum;
            score.Cap = reason;
        }

        /// <summary>True when search is provisioned and T05 fails, or would fail if the table could be indexed (T06).</summary>
        private bool IsMissingFromIndex(TableInfo table, RuleContext context, Checks checks)
        {
            return IsEvaluated("T05", table, context, checks)
                && (table.CanEnableSyncToExternalSearchIndex == false || checks.HasFinding("T05", table));
        }

        private static int? Combine(TableScore score)
        {
            var parts = new[]
            {
                Tuple.Create(score.DescriptionCoverage, DescriptionCoverageWeight),
                Tuple.Create(score.TableDescription, TableDescriptionWeight),
                Tuple.Create(score.Naming, NamingWeight),
                Tuple.Create(score.SearchReadiness, SearchReadinessWeight),
                Tuple.Create(score.Knowledge, KnowledgeWeight)
            }.Where(p => p.Item1.HasValue).ToList();

            return parts.Count == 0 ? (int?)null : Round(parts.Sum(p => p.Item1.Value * p.Item2) / parts.Sum(p => p.Item2));
        }

        private double? GetDescriptionCoverage(TableInfo table, IEnumerable<ColumnInfo> columns, Checks checks)
        {
            double passed = 0, total = 0;
            foreach (var column in columns)
            {
                var hasFailed = DescriptionRules.Any(id => checks.HasFinding(id, table, column));
                if (!hasFailed && DescriptionRules.Any(id => checks.IsNotEvaluated(id, table, column))) continue;

                // Numeric and code-like columns count double, described or not, so describing one is worth more.
                var weight = C04AmbiguousValueWithoutDescription.IsAmbiguous(column, settings) ? 2 : 1;
                total += weight;
                if (!hasFailed) passed += weight;
            }

            return total > 0 ? passed * 100 / total : (double?)null;
        }

        private double? GetTableDescription(TableInfo table, RuleContext context, Checks checks)
        {
            if (checks.HasFinding("T01", table)) return 0;
            if (checks.HasFinding("T02", table)) return 50;
            return IsEvaluated("T01", table, context, checks) && IsEvaluated("T02", table, context, checks) ? 100 : (double?)null;
        }

        private double? GetNaming(TableInfo table, IEnumerable<ColumnInfo> columns, RuleContext context, Checks checks)
        {
            var results = columns.Where(c => !checks.IsNotEvaluated("C03", table, c)).Select(c => !checks.HasFinding("C03", table, c)).ToList();
            if (IsEvaluated("T03", table, context, checks)) results.Add(!checks.HasFinding("T03", table));
            return GetPassRate(results);
        }

        private double? GetSearchReadiness(TableInfo table, RuleContext context, Checks checks)
        {
            if (checks.IsSearchMissing) return 0;

            var results = new List<bool>();
            var hasQuickFind = table.QuickFind != null && table.QuickFind.Exists && table.QuickFind.Error == null;

            // T04 and T05 are not reported on a table that can never be indexed (T06), but the table must not get those points.
            if (table.ChangeTrackingEnabled.HasValue && IsEvaluated("T04", table, context, checks)) results.Add(table.ChangeTrackingEnabled.Value);

            if (table.CanEnableSyncToExternalSearchIndex == false)
            {
                if (IsInScope("T05", table)) results.Add(false);
            }
            else if (IsEvaluated("T05", table, context, checks))
            {
                results.Add(!checks.HasFinding("T05", table));
            }

            if (hasQuickFind && IsEvaluated("T07", table, context, checks)) results.Add(!checks.HasFinding("T07", table));
            if (hasQuickFind && IsEvaluated("T08", table, context, checks)) results.Add(!checks.HasFinding("T08", table));
            return GetPassRate(results);
        }

        /// <summary>Only K01 counts: K02 and K03 are for information, because not every knowledge source supports synonyms and a glossary.</summary>
        private static double? GetKnowledge(TableInfo table, RuleContext context, Checks checks)
        {
            if (!context.IsUsedAsKnowledge(table)) return null;

            var sources = context.Knowledge.GetSources(table.LogicalName).ToList();
            if (sources.Any(s => checks.HasFinding("K01", s))) return 0;
            return sources.Any(s => checks.IsNotEvaluated("K01", s)) ? (double?)null : 100;
        }

        private bool IsInScope(string ruleId, TableInfo table) => TableScope.IsInScope(table, (ITableRule)rules[ruleId], settings);

        private bool IsEvaluated(string ruleId, TableInfo table, RuleContext context, Checks checks)
        {
            return IsInScope(ruleId, table) && rules[ruleId].GetNotEvaluatedReason(context) == null && !checks.IsNotEvaluated(ruleId, table);
        }

        private static double? GetPassRate(ICollection<bool> results)
        {
            return results.Count == 0 ? (double?)null : results.Count(passed => passed) * 100.0 / results.Count;
        }

        private static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);

        /// <summary>Fast lookup of what each rule reported, or could not evaluate.</summary>
        private sealed class Checks
        {
            private readonly HashSet<string> findings;
            private readonly HashSet<string> notEvaluated;

            public Checks(ScanResult scan)
            {
                findings = new HashSet<string>(scan.Findings.Select(f => Key(f.RuleId, f.TableLogicalName, f.ColumnLogicalName, f.KnowledgeSourceId)));
                notEvaluated = new HashSet<string>(scan.Issues.Where(i => i.RuleId != null).Select(i => Key(i.RuleId, i.TableLogicalName, i.ColumnLogicalName, i.KnowledgeSourceId)));
                IsSearchMissing = scan.Findings.Any(f => f.RuleId == "T09");
            }

            public bool IsSearchMissing { get; }

            public bool HasFinding(string ruleId, TableInfo table, ColumnInfo column = null) => findings.Contains(Key(ruleId, table.LogicalName, column?.LogicalName));

            public bool IsNotEvaluated(string ruleId, TableInfo table, ColumnInfo column = null) => notEvaluated.Contains(Key(ruleId, table.LogicalName, column?.LogicalName));

            public bool HasFinding(string ruleId, KnowledgeSource source) => findings.Contains(Key(ruleId, null, null, source.Id));

            public bool IsNotEvaluated(string ruleId, KnowledgeSource source) => notEvaluated.Contains(Key(ruleId, null, null, source.Id));

            private static string Key(string ruleId, string table, string column, Guid? sourceId = null) => ruleId + "|" + table + "|" + column + "|" + sourceId;
        }
    }
}
