using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>
    /// Finds words in the schema name (without publisher prefix) and display name of a column, and detects technical display names.
    /// </summary>
    public static class NameMatcher
    {
        private const int LongestWholeWord = 4;

        private static readonly Regex WordPattern = new Regex(@"\p{Lu}+(?!\p{Ll})|\p{Lu}?\p{Ll}+|\d+");
        private static readonly Regex WordWithNumberPattern = new Regex(@"^\p{L}*\p{Ll}\d+$");
        private static readonly Regex TrailingNumberPattern = new Regex(@"\s*\d+$");

        /// <summary>Returns the first listed word found as a whole word in the column names, or null.</summary>
        public static string FindWholeWord(ColumnInfo column, IEnumerable<string> words)
        {
            var found = new HashSet<string>(Names(column).SelectMany(SplitWords), StringComparer.OrdinalIgnoreCase);
            return words.FirstOrDefault(found.Contains);
        }

        /// <summary>
        /// Returns the first listed word found in the column names, or null. Short words must match a whole word, so that
        /// "ssn" is not found in "classname"; longer ones can be part of a word.
        /// </summary>
        public static string FindWord(ColumnInfo column, IEnumerable<string> words)
        {
            var compactNames = Names(column).Select(n => string.Concat(SplitWords(n))).ToList();
            return words.FirstOrDefault(word => word.Length <= LongestWholeWord
                ? FindWholeWord(column, new[] { word }) != null
                : compactNames.Any(n => n.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0));
        }

        /// <summary>Returns why a display name looks technical, or null when it looks fine or is empty.</summary>
        /// <param name="displayName">Display name of the table or column.</param>
        /// <param name="schemaName">Schema name, including the publisher prefix.</param>
        /// <param name="placeholderNames">Default names such as "New column".</param>
        public static string FindTechnicalNameReason(string displayName, string schemaName, IEnumerable<string> placeholderNames)
        {
            var name = (displayName ?? string.Empty).Trim();
            if (name.Length == 0) return null;

            if (placeholderNames.Contains(TrailingNumberPattern.Replace(name, string.Empty), StringComparer.OrdinalIgnoreCase))
                return "is a default placeholder";
            if (string.Equals(name, schemaName, StringComparison.OrdinalIgnoreCase)) return "is the schema name";
            if (name.Contains("_")) return "contains an underscore";
            if (WordWithNumberPattern.IsMatch(name)) return "is a single word followed by a number";
            return null;
        }

        private static IEnumerable<string> Names(ColumnInfo column)
        {
            var schemaName = column.SchemaName ?? column.LogicalName ?? string.Empty;
            yield return column.IsCustom ? schemaName.Substring(schemaName.IndexOf('_') + 1) : schemaName;
            yield return column.DisplayName.Text;
        }

        private static IEnumerable<string> SplitWords(string name) => WordPattern.Matches(name).Cast<Match>().Select(m => m.Value);
    }
}
