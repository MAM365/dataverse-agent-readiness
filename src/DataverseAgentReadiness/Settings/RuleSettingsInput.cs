using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DataverseAgentReadiness.Rules;

namespace DataverseAgentReadiness.Settings
{
    /// <summary>Reads and checks what the user typed in the settings window. Pure.</summary>
    public static class RuleSettingsInput
    {
        private static readonly Regex WordPattern = new Regex(@"^[\p{L}\d]+$");
        private static readonly Regex PrefixPattern = new Regex(@"^[A-Za-z][A-Za-z\d]*$");
        private static readonly Regex TableNamePattern = new Regex(@"^[A-Za-z][A-Za-z\d_]*$");

        /// <summary>Returns one entry per line, trimmed, without empty lines and duplicates.</summary>
        public static IList<string> ParseList(string text)
        {
            return (text ?? string.Empty).Split('\r', '\n')
                .Select(l => l.Trim())
                .Where(l => l.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>Returns the problems to fix before saving; empty when the settings are valid.</summary>
        public static IList<string> Validate(RuleSettings settings)
        {
            return Check("Sensitive words", settings.SensitiveWords, WordPattern, "use letters and digits only, without spaces")
                .Concat(Check("Code words", settings.CodeWords, WordPattern, "use letters and digits only, without spaces"))
                .Concat(Check("Microsoft prefixes", settings.MicrosoftPrefixes, PrefixPattern, "use letters and digits only, without the underscore"))
                .Concat(Check("Microsoft tables", settings.AlwaysIncludedMicrosoftTables, TableNamePattern, "use logical names such as account"))
                .ToList();
        }

        private static IEnumerable<string> Check(string list, IEnumerable<string> values, Regex pattern, string advice)
        {
            var invalid = values.Where(v => !pattern.IsMatch(v)).ToList();
            if (invalid.Count > 0) yield return list + ": " + advice + " (" + string.Join(", ", invalid) + ").";
        }
    }
}
