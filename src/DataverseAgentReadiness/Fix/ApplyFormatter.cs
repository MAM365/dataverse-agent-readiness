using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Fix
{
    /// <summary>Texts of the confirmation and of the result. Pure.</summary>
    public static class ApplyFormatter
    {
        private const string Line = "\r\n";

        /// <summary>Lists every change with its old and new text.</summary>
        public static string FormatChanges(IEnumerable<DescriptionChange> changes)
        {
            return string.Join(Line + Line, changes.Select(c => c + Line
                + "  Old: " + (c.OldText.Length == 0 ? "(empty)" : c.OldText) + Line
                + "  New: " + c.NewText));
        }

        /// <summary>Returns the number of new and replaced descriptions and the tables that are published.</summary>
        public static string FormatCounts(ICollection<DescriptionChange> changes)
        {
            var tables = GetTables(changes);
            return "Descriptions to write: " + changes.Count + " (new: " + changes.Count(c => c.OldText.Length == 0)
                + ", replacing existing text: " + changes.Count(c => c.OldText.Length > 0) + ")" + Line
                + "Tables to publish: " + tables.Count + " (" + string.Join(", ", tables) + ")";
        }

        /// <summary>Returns the number of descriptions per status, e.g. "Updated: 1 | Skipped: 2".</summary>
        public static string FormatStatuses(IEnumerable<ApplyResult> results)
        {
            return string.Join(" | ", results.GroupBy(r => r.Status).OrderBy(g => g.Key).Select(g => GetName(g.Key) + ": " + g.Count()));
        }

        /// <summary>Returns the scores before and after, then the result of every description.</summary>
        /// <param name="results">Result of every change.</param>
        /// <param name="oldScores">Scores before, see <see cref="GetScores"/>.</param>
        /// <param name="updated">Scan after the changes; null when it could not be updated.</param>
        /// <param name="scanError">Why the scan could not be updated; may be null.</param>
        public static string FormatResults(ICollection<ApplyResult> results, IDictionary<string, int?> oldScores, ScanResult updated, string scanError)
        {
            var text = new StringBuilder();
            text.Append(FormatStatuses(results)).Append(Line);
            if (updated != null)
            {
                var newScores = GetScores(updated);
                text.Append(Line).Append("Scores").Append(Line);
                foreach (var name in new[] { string.Empty }.Concat(GetTables(results.Select(r => r.Change))).Where(n => oldScores.ContainsKey(n) && newScores.ContainsKey(n)))
                    text.Append("  ").Append(name.Length == 0 ? "Whole scan" : name).Append(": ").Append(Format(oldScores[name])).Append(" -> ").Append(Format(newScores[name])).Append(Line);
            }
            else if (scanError != null)
            {
                text.Append(Line).Append("The scores could not be updated. Scan again to see them. ").Append(scanError).Append(Line);
            }

            foreach (var group in results.GroupBy(r => r.Status).OrderBy(g => g.Key))
            {
                text.Append(Line).Append(GetName(group.Key)).Append(Line);
                foreach (var result in group)
                    text.Append("  ").Append(result.Change).Append(result.Message == null ? string.Empty : ": " + result.Message).Append(Line);
            }

            return text.ToString();
        }

        /// <summary>Returns the score of every table by logical name, and the score of the scan under an empty name.</summary>
        public static IDictionary<string, int?> GetScores(ScanResult scan)
        {
            var scores = scan.Tables.ToDictionary(t => t.LogicalName, t => t.Score?.Value);
            scores[string.Empty] = scan.Score?.Value;
            return scores;
        }

        private static IList<string> GetTables(IEnumerable<DescriptionChange> changes) => changes.Select(c => c.TableName).Distinct().OrderBy(n => n, StringComparer.Ordinal).ToList();

        private static string Format(int? score) => score?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "not scored";

        private static string GetName(ApplyStatus status)
        {
            switch (status)
            {
                case ApplyStatus.Updated: return "Updated and published";
                case ApplyStatus.NotPublished: return "Saved, not published";
                case ApplyStatus.CheckNeeded: return "Check needed";
                case ApplyStatus.NotStarted: return "Not started";
                default: return status.ToString();
            }
        }
    }
}
