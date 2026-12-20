using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Fix
{
    /// <summary>Lists the descriptions that can be improved after a scan. Pure.</summary>
    public static class FixItemBuilder
    {
        /// <summary>Rules about the description of a table or column.</summary>
        private static readonly string[] DescriptionRuleIds = { "T01", "T02", "C01", "C02", "C04" };

        /// <summary>Returns one item per reported description: empty ones first, then existing ones, then those that cannot be updated.</summary>
        /// <param name="scan">Scan with its findings.</param>
        /// <param name="languageCode">LCID of the language to write.</param>
        public static IList<FixItem> Build(ScanResult scan, int languageCode)
        {
            if (scan == null) throw new ArgumentNullException(nameof(scan));

            return scan.Findings
                .Where(f => DescriptionRuleIds.Contains(f.RuleId))
                .GroupBy(f => new { f.TableLogicalName, f.ColumnLogicalName })
                .Select(g => CreateItem(scan.Tables.First(t => t.LogicalName == g.Key.TableLogicalName), g.Key.ColumnLogicalName, g.Select(f => f.RuleId), languageCode))
                .OrderBy(i => i.State)
                .ThenBy(i => i.Table.LogicalName, StringComparer.Ordinal)
                .ThenBy(i => i.Column?.LogicalName ?? string.Empty, StringComparer.Ordinal)
                .ToList();
        }

        private static FixItem CreateItem(TableInfo table, string columnName, IEnumerable<string> ruleIds, int languageCode)
        {
            var column = columnName == null ? null : table.Columns.First(c => c.LogicalName == columnName);
            var text = GetText(column == null ? table.Descriptions : column.Descriptions, languageCode);
            var reason = column == null ? GetBlockedReason(table.IsManaged, table.IsCustomizable) : GetBlockedReason(column.IsManaged, column.IsCustomizable);
            return new FixItem
            {
                Table = table,
                Column = column,
                RuleIds = string.Join(", ", ruleIds.Distinct().OrderBy(id => id, StringComparer.Ordinal)),
                CurrentText = text,
                BlockedReason = reason,
                State = reason != null ? FixState.CannotUpdate : text.Length == 0 ? FixState.Empty : FixState.ReplacesText
            };
        }

        private static string GetText(IEnumerable<LocalizedText> descriptions, int languageCode)
        {
            return descriptions.FirstOrDefault(d => d.LanguageCode == languageCode && !d.IsEmpty)?.Text ?? string.Empty;
        }

        internal static string GetBlockedReason(bool isManaged, bool isCustomizable)
        {
            return isManaged ? "managed" : isCustomizable ? null : "not customizable";
        }
    }
}
