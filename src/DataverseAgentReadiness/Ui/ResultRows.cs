using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Ui
{
    /// <summary>One row of the Tables grid.</summary>
    public sealed class TableRow
    {
        /// <summary>The table.</summary>
        public TableInfo Table { get; set; }

        /// <summary>Number of High findings.</summary>
        public int High { get; set; }

        /// <summary>Number of Medium findings.</summary>
        public int Medium { get; set; }

        /// <summary>Number of Low findings.</summary>
        public int Low { get; set; }

        /// <summary>Dataverse search status of the table.</summary>
        public string SearchStatus { get; set; }

        /// <summary>Whether agents use the table as knowledge.</summary>
        public string Knowledge { get; set; }
    }

    /// <summary>One row of a findings grid.</summary>
    public sealed class FindingRow
    {
        /// <summary>Rule id; empty for an item that could not be collected.</summary>
        public string RuleId { get; set; }

        /// <summary>Severity; null for an item that was not evaluated.</summary>
        public Severity? Severity { get; set; }

        /// <summary>What the row is about.</summary>
        public string Object { get; set; }

        /// <summary>What is wrong.</summary>
        public string Message { get; set; }

        /// <summary>What to do about it.</summary>
        public string Remediation { get; set; }

        /// <summary>Whether the tool can fix it.</summary>
        public string Fixable { get; set; }
    }

    /// <summary>Builds the rows of the result grids. Pure.</summary>
    public static class ResultRows
    {
        /// <summary>Text shown for anything that could not be evaluated.</summary>
        public const string NotEvaluated = "Not evaluated";

        /// <summary>Returns one row per table: lowest scores first, then tables without a score, those with the most serious findings first.</summary>
        public static IList<TableRow> GetTables(ScanResult scan)
        {
            return scan.Tables
                .Select(t => CreateTableRow(scan, t))
                .OrderBy(r => r.Table.Score?.Value ?? int.MaxValue)
                .ThenByDescending(r => r.High)
                .ThenByDescending(r => r.Medium)
                .ThenByDescending(r => r.Low)
                .ThenBy(r => r.Table.LogicalName)
                .ToList();
        }

        /// <summary>Returns the findings of one table, most serious first.</summary>
        public static IList<FindingRow> GetFindings(ScanResult scan, TableInfo table)
        {
            return scan.GetFindings(table)
                .OrderByDescending(f => f.Severity)
                .ThenBy(f => f.RuleId)
                .ThenBy(f => f.ColumnLogicalName)
                .Select(f => ToRow(f, GetObjectName(scan, f)))
                .ToList();
        }

        /// <summary>Returns the environment findings, then everything that was not evaluated.</summary>
        public static IList<FindingRow> GetEnvironment(ScanResult scan)
        {
            return scan.Findings
                .Where(f => f.IsEnvironment)
                .Select(f => ToRow(f, GetObjectName(scan, f)))
                .Concat(scan.Issues.Select(i => new FindingRow { RuleId = i.RuleId ?? string.Empty, Object = i.Scope, Message = NotEvaluated + ": " + i.Message }))
                .ToList();
        }

        private static TableRow CreateTableRow(ScanResult scan, TableInfo table)
        {
            var findings = scan.GetFindings(table).ToList();
            return new TableRow
            {
                Table = table,
                High = findings.Count(f => f.Severity == Severity.High),
                Medium = findings.Count(f => f.Severity == Severity.Medium),
                Low = findings.Count(f => f.Severity == Severity.Low),
                SearchStatus = GetSearchStatus(table, scan.SearchStatus),
                Knowledge = scan.Knowledge == null ? NotEvaluated : scan.Knowledge.GetSources(table.LogicalName).Any() ? "Yes" : "No"
            };
        }

        /// <summary>Returns what a finding is about.</summary>
        public static string GetObjectName(ScanResult scan, Finding finding)
        {
            if (finding.IsEnvironment) return "Environment";
            if (!finding.KnowledgeSourceId.HasValue) return finding.ColumnLogicalName == null ? "Table" : "Column " + finding.ColumnLogicalName;

            var source = scan.Knowledge.Sources.First(s => s.Id == finding.KnowledgeSourceId);
            return "Knowledge source " + source.Name + " (" + source.SearchType + ")";
        }

        private static FindingRow ToRow(Finding finding, string objectName)
        {
            return new FindingRow
            {
                RuleId = finding.RuleId,
                Severity = finding.Severity,
                Object = objectName,
                Message = finding.Message,
                Remediation = finding.Remediation,
                Fixable = finding.Fixability == Fixability.Ai ? "Yes (AI)" : finding.Fixability == Fixability.Manual ? "No (manual)" : "No"
            };
        }

        private static string GetSearchStatus(TableInfo table, SearchStatusInfo search)
        {
            if (table.CanEnableSyncToExternalSearchIndex == false) return "Cannot be indexed";
            switch (search?.Status)
            {
                case SearchProvisioningStatus.Provisioned: return search.Tables.ContainsKey(table.LogicalName) ? "Indexed" : "Not indexed";
                case SearchProvisioningStatus.NotProvisioned: return "Not provisioned";
                case SearchProvisioningStatus.ProvisioningInProgress: return "Being provisioned";
                default: return NotEvaluated;
            }
        }
    }
}
