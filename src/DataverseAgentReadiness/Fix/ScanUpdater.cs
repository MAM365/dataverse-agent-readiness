using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Scoring;

namespace DataverseAgentReadiness.Fix
{
    /// <summary>Reads again the tables whose descriptions changed, and evaluates the scan again with the same settings.</summary>
    public static class ScanUpdater
    {
        /// <summary>Returns a new result. Everything except the definition of the given tables comes from the previous scan.</summary>
        public static ScanResult Update(ScanResult scan, IEnumerable<Guid> tableIds, IMetadataCollector metadata)
        {
            if (scan == null) throw new ArgumentNullException(nameof(scan));
            if (metadata == null) throw new ArgumentNullException(nameof(metadata));

            var ids = new HashSet<Guid>(tableIds);
            var ruleIds = new HashSet<string>(RuleEngine.CreateCatalog().Select(r => r.Id));
            var result = new ScanResult
            {
                Environment = scan.Environment,
                SearchStatus = scan.SearchStatus,
                Publishers = scan.Publishers,
                Knowledge = scan.Knowledge,
                Tables = scan.Tables.Select(t => ids.Contains(t.MetadataId) ? Read(t, scan, metadata) : t).ToList(),
                MissingTableCount = scan.MissingTableCount,
                RequestedTableCount = scan.RequestedTableCount,
                WasCancelled = scan.WasCancelled,
                StartedOnUtc = DateTime.UtcNow,
                Duration = scan.Duration,

                // The rule engine adds the issues of the rules again.
                Issues = scan.Issues.Where(i => i.RuleId == null && !ruleIds.Contains(i.Scope)).ToList()
            };

            new RuleEngine(scan.Settings).Evaluate(result);
            new ScoreCalculator(scan.Settings).Calculate(result);
            return result;
        }

        private static TableInfo Read(TableInfo table, ScanResult scan, IMetadataCollector metadata)
        {
            var latest = metadata.GetTable(table.MetadataId, scan.Environment.BaseLanguageCode);
            latest.QuickFind = table.QuickFind;
            return latest;
        }
    }
}
