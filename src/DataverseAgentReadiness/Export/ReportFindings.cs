using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Ui;

namespace DataverseAgentReadiness.Export
{
    /// <summary>One finding of a report.</summary>
    public sealed class ReportFinding
    {
        /// <summary>The finding.</summary>
        public Finding Finding { get; set; }

        /// <summary>Logical name of the table, or of every scanned table of the knowledge source; empty for the environment.</summary>
        public string Table { get; set; }

        /// <summary>Id of the knowledge source (K01 to K03). Null for any other finding, and for K02 when the table is in several sources.</summary>
        public Guid? KnowledgeSourceId { get; set; }

        /// <summary>What the finding is about, as shown on screen.</summary>
        public string Object { get; set; }
    }

    /// <summary>Lists the findings of a scan for the reports: each finding once, the most serious first. Pure.</summary>
    public static class ReportFindings
    {
        /// <summary>Returns the findings.</summary>
        public static IList<ReportFinding> Get(ScanResult scan)
        {
            return scan.Findings
                .Select(f => new ReportFinding { Finding = f, Table = GetTable(scan, f), Object = ResultRows.GetObjectName(scan, f), KnowledgeSourceId = GetKnowledgeSourceId(scan, f) })
                .OrderByDescending(f => f.Finding.Severity)
                .ThenBy(f => f.Finding.RuleId)
                .ThenBy(f => f.Table)
                .ThenBy(f => f.Finding.ColumnLogicalName)
                .ToList();
        }

        /// <summary>K02 is reported once per table, so its source is known only when the table is in a single one.</summary>
        private static Guid? GetKnowledgeSourceId(ScanResult scan, Finding finding)
        {
            if (finding.RuleId != "K02") return finding.KnowledgeSourceId;

            var sources = scan.Knowledge.GetSources(finding.TableLogicalName).ToList();
            return sources.Count == 1 ? sources[0].Id : (Guid?)null;
        }

        private static string GetTable(ScanResult scan, Finding finding)
        {
            if (!finding.KnowledgeSourceId.HasValue) return finding.TableLogicalName ?? string.Empty;

            var source = scan.Knowledge.Sources.First(s => s.Id == finding.KnowledgeSourceId);
            return string.Join("; ", scan.Tables.Select(t => t.LogicalName).Where(t => source.GetTables(t).Any()).OrderBy(t => t));
        }
    }
}
