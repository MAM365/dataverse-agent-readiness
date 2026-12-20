using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Ui
{
    /// <summary>
    /// Formats collected data and findings as plain text for the Details tab. Pure.
    /// </summary>
    public static class ScanSummaryFormatter
    {
        /// <summary>Formats a scan result.</summary>
        public static string Format(ScanResult scan)
        {
            var text = new StringBuilder();
            var environment = scan.Environment;

            text.AppendLine("Environment: " + environment?.OrganizationName + " (base language " + environment?.BaseLanguageCode + ")");
            text.AppendLine("Dataverse search: " + FormatSearch(scan.SearchStatus));
            text.AppendLine("Tables collected: " + scan.Tables.Count + " of " + scan.RequestedTableCount + (scan.WasCancelled ? " (cancelled, partial result)" : string.Empty)
                + " in " + scan.Duration.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s");
            if (scan.MissingTableCount > 0)
                text.AppendLine("Excluded: " + scan.MissingTableCount + " solution component(s) that match no existing table");
            if (scan.Score != null)
            {
                text.AppendLine(ScoreFormatter.FormatEnvironment(scan));
                foreach (var line in ScoreFormatter.FormatSensitiveColumns(scan))
                    text.AppendLine(line);
            }

            AppendFindingTotals(text, scan);
            AppendKnowledge(text, scan.Knowledge);
            text.AppendLine();

            foreach (var table in scan.Tables.OrderBy(t => t.LogicalName))
            {
                AppendTable(text, table, scan.SearchStatus, scan.GetFindings(table));
            }

            if (scan.Issues.Any())
            {
                text.AppendLine("Not evaluated:");
                foreach (var issue in scan.Issues)
                    text.AppendLine("  - " + issue.Scope + ": " + issue.Message);
            }

            return text.ToString();
        }

        private static void AppendKnowledge(StringBuilder text, KnowledgeInfo knowledge)
        {
            text.AppendLine("Agent knowledge sources: " + (knowledge == null ? "not evaluated" : knowledge.Sources.Count.ToString(CultureInfo.InvariantCulture)));
            if (knowledge == null) return;

            foreach (var source in knowledge.Sources.OrderBy(s => s.Name))
            {
                var termCount = 0;
                knowledge.GlossaryTermCounts?.TryGetValue(source.Id, out termCount);
                text.AppendLine("  " + source.Name + " (" + source.SearchType + "): " + string.Join(", ", source.Tables.Select(t => t.TableLogicalName)));
                foreach (var usage in source.Usages)
                    text.AppendLine("    Description in agent " + usage.AgentName + ": " + (string.IsNullOrWhiteSpace(usage.Description) ? "(empty)" : usage.Description));
                text.AppendLine("    Glossary terms: " + (knowledge.GlossaryTermCounts == null ? "not evaluated" : termCount.ToString(CultureInfo.InvariantCulture)));
                text.AppendLine("    Columns with synonyms: " + (knowledge.SynonymColumns == null ? "not evaluated" : FormatSynonyms(source, knowledge)));
            }

            if (knowledge.IgnoredSources.Count == 0) return;

            text.AppendLine("Ignored sources (not linked to an agent): " + knowledge.IgnoredSources.Count.ToString(CultureInfo.InvariantCulture));
            foreach (var source in knowledge.IgnoredSources.OrderBy(s => s.Name))
                text.AppendLine("  " + source.Name + ": " + string.Join(", ", source.Tables.Select(t => t.TableLogicalName)));
        }

        private static string FormatSynonyms(KnowledgeSource source, KnowledgeInfo knowledge)
        {
            var columns = source.Tables
                .Where(t => knowledge.SynonymColumns.ContainsKey(t.Id))
                .SelectMany(t => knowledge.SynonymColumns[t.Id].Select(c => t.TableLogicalName + "." + c))
                .ToList();
            return columns.Count == 0 ? "none" : string.Join(", ", columns);
        }

        private static string FormatSearch(SearchStatusInfo search)
        {
            if (search == null) return "not evaluated";
            if (search.Status == SearchProvisioningStatus.NotProvisioned) return "not provisioned in this environment";
            return search.Status + " (" + search.RawStatus + "), " + search.Tables.Count + " table(s) indexed";
        }

        private static void AppendTable(StringBuilder text, TableInfo table, SearchStatusInfo search, IEnumerable<Finding> findings)
        {
            text.AppendLine(table.LogicalName + " - " + table.DisplayName.Text
                + (table.IsCustom ? " [custom]" : string.Empty) + (table.IsManaged ? " [managed]" : string.Empty) + " - " + table.Origin);
            if (table.Score != null) text.AppendLine("  " + ScoreFormatter.FormatTable(table));
            text.AppendLine("  Description: " + (table.Description.IsEmpty ? "(empty)" : table.Description.Text));
            text.AppendLine("  Change tracking: " + FormatBool(table.ChangeTrackingEnabled)
                + " | Can be indexed: " + FormatBool(table.CanEnableSyncToExternalSearchIndex)
                + " | Search enabled: " + FormatBool(table.SyncToExternalSearchIndex));

            var columns = table.Columns.Where(c => c.AttributeOf == null).ToList();
            var customColumns = columns.Where(c => c.IsCustom).OrderBy(c => c.LogicalName).ToList();
            text.AppendLine("  Columns: " + columns.Count + ", " + columns.Count(c => c.Description.IsEmpty) + " without description");
            text.AppendLine("  Custom columns: " + customColumns.Count + ", "
                + customColumns.Count(c => c.Description.IsEmpty) + " without description");
            foreach (var column in customColumns)
            {
                text.AppendLine("    " + column.LogicalName + " - " + column.DisplayName.Text
                    + (column.IsPrimaryName ? " [primary name]" : string.Empty) + ": "
                    + (column.Description.IsEmpty ? "(empty)" : "\"" + column.Description.Text + "\""));
            }

            var quickFind = table.QuickFind;
            if (quickFind == null || !quickFind.Exists)
            {
                text.AppendLine("  Quick Find view: none");
            }
            else
            {
                text.AppendLine("  Quick Find view: " + quickFind.ViewName + (quickFind.Error != null ? " - " + quickFind.Error : string.Empty));
                text.AppendLine("    Find columns: " + string.Join(", ", quickFind.FindColumns)
                    + (quickFind.RelatedFindColumns.Any() ? " | related: " + string.Join(", ", quickFind.RelatedFindColumns) : string.Empty));
                text.AppendLine("    View columns: " + string.Join(", ", quickFind.ViewColumns)
                    + (quickFind.RelatedViewColumns.Any() ? " | related: " + string.Join(", ", quickFind.RelatedViewColumns) : string.Empty));
            }

            SearchTableStatus indexed = null;
            if (search != null && search.Tables.TryGetValue(table.LogicalName, out indexed))
                text.AppendLine("  Search index: " + indexed.EntityStatus + ", " + indexed.IndexedColumns.Count + " column(s): " + string.Join(", ", indexed.IndexedColumns));
            else
                text.AppendLine("  Search index: " + (search == null ? "not evaluated" : "not indexed"));

            var orderedFindings = findings.OrderByDescending(f => f.Severity).ThenBy(f => f.RuleId).ThenBy(f => f.ColumnLogicalName).ToList();
            text.AppendLine("  Findings: " + orderedFindings.Count);
            foreach (var finding in orderedFindings)
            {
                text.AppendLine("    " + finding.RuleId + " " + finding.Severity
                    + (finding.ColumnLogicalName == null ? string.Empty : " " + finding.ColumnLogicalName) + ": " + finding.Message);
            }

            text.AppendLine();
        }

        private static void AppendFindingTotals(StringBuilder text, ScanResult scan)
        {
            text.AppendLine("Tables by origin: "
                + string.Join(", ", scan.Tables.GroupBy(t => t.Origin).OrderBy(g => g.Key).Select(g => g.Key + " " + g.Count())));
            text.AppendLine("Findings: " + scan.Findings.Count);
            text.AppendLine("Findings by rule: "
                + string.Join(", ", scan.Findings.GroupBy(f => f.RuleId).OrderBy(g => g.Key).Select(g => g.Key + " " + g.Count())));
            foreach (var finding in scan.Findings.Where(f => f.IsEnvironment))
                text.AppendLine("  " + finding.RuleId + " " + finding.Severity + ": " + finding.Message);
        }

        private static string FormatBool(bool? value) => value.HasValue ? (value.Value ? "yes" : "no") : "n/a";
    }
}
