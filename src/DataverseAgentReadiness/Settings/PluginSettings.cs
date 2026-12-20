using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Rules;

namespace DataverseAgentReadiness.Settings
{
    /// <summary>
    /// Settings saved by the tool. Only the rule settings that differ from the defaults are stored, so a later version can improve
    /// the defaults of the others. <see cref="RuleSettings"/> is not saved directly: the XML serializer does not support its lists.
    /// </summary>
    public sealed class PluginSettings
    {
        /// <summary>Lowest accepted threshold.</summary>
        public const int LowestThreshold = 1;

        /// <summary>Highest accepted threshold.</summary>
        public const int HighestThreshold = 1000;

        /// <summary>See <see cref="RuleSettings.MinimumTableDescriptionLength"/>; null for the default.</summary>
        public int? MinimumTableDescriptionLength { get; set; }

        /// <summary>See <see cref="RuleSettings.MinimumColumnDescriptionLength"/>; null for the default.</summary>
        public int? MinimumColumnDescriptionLength { get; set; }

        /// <summary>See <see cref="RuleSettings.MinimumKnowledgeDescriptionLength"/>; null for the default.</summary>
        public int? MinimumKnowledgeDescriptionLength { get; set; }

        /// <summary>See <see cref="RuleSettings.GeneratedKnowledgeDescriptions"/>; null for the default.</summary>
        public string[] GeneratedKnowledgeDescriptions { get; set; }

        /// <summary>See <see cref="RuleSettings.MicrosoftPrefixes"/>; null for the default.</summary>
        public string[] MicrosoftPrefixes { get; set; }

        /// <summary>See <see cref="RuleSettings.AlwaysIncludedMicrosoftTables"/>; null for the default.</summary>
        public string[] AlwaysIncludedMicrosoftTables { get; set; }

        /// <summary>See <see cref="RuleSettings.PlaceholderNames"/>; null for the default.</summary>
        public string[] PlaceholderNames { get; set; }

        /// <summary>See <see cref="RuleSettings.CodeWords"/>; null for the default.</summary>
        public string[] CodeWords { get; set; }

        /// <summary>See <see cref="RuleSettings.SensitiveWords"/>; null for the default.</summary>
        public string[] SensitiveWords { get; set; }

        /// <summary>Last choice of the "Include system columns" option.</summary>
        public bool IncludeSystemColumns { get; set; }

        /// <summary>AI provider; null when it is not set up.</summary>
        public AiSettings Ai { get; set; }

        /// <summary>Returns new rule settings: the saved values, and the defaults for the others.</summary>
        public RuleSettings ToRuleSettings()
        {
            var rules = new RuleSettings { IncludeSystemColumns = IncludeSystemColumns };
            rules.MinimumTableDescriptionLength = Choose(MinimumTableDescriptionLength, rules.MinimumTableDescriptionLength);
            rules.MinimumColumnDescriptionLength = Choose(MinimumColumnDescriptionLength, rules.MinimumColumnDescriptionLength);
            rules.MinimumKnowledgeDescriptionLength = Choose(MinimumKnowledgeDescriptionLength, rules.MinimumKnowledgeDescriptionLength);
            rules.GeneratedKnowledgeDescriptions = Choose(GeneratedKnowledgeDescriptions, rules.GeneratedKnowledgeDescriptions);
            rules.MicrosoftPrefixes = Choose(MicrosoftPrefixes, rules.MicrosoftPrefixes);
            rules.AlwaysIncludedMicrosoftTables = Choose(AlwaysIncludedMicrosoftTables, rules.AlwaysIncludedMicrosoftTables);
            rules.PlaceholderNames = Choose(PlaceholderNames, rules.PlaceholderNames);
            rules.CodeWords = Choose(CodeWords, rules.CodeWords);
            rules.SensitiveWords = Choose(SensitiveWords, rules.SensitiveWords);
            return rules;
        }

        /// <summary>Takes the thresholds and lists of rule settings.</summary>
        public void SetRules(RuleSettings rules)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));

            var defaults = new RuleSettings();
            MinimumTableDescriptionLength = KeepChange(rules.MinimumTableDescriptionLength, defaults.MinimumTableDescriptionLength);
            MinimumColumnDescriptionLength = KeepChange(rules.MinimumColumnDescriptionLength, defaults.MinimumColumnDescriptionLength);
            MinimumKnowledgeDescriptionLength = KeepChange(rules.MinimumKnowledgeDescriptionLength, defaults.MinimumKnowledgeDescriptionLength);
            GeneratedKnowledgeDescriptions = KeepChange(rules.GeneratedKnowledgeDescriptions, defaults.GeneratedKnowledgeDescriptions);
            MicrosoftPrefixes = KeepChange(rules.MicrosoftPrefixes, defaults.MicrosoftPrefixes);
            AlwaysIncludedMicrosoftTables = KeepChange(rules.AlwaysIncludedMicrosoftTables, defaults.AlwaysIncludedMicrosoftTables);
            PlaceholderNames = KeepChange(rules.PlaceholderNames, defaults.PlaceholderNames);
            CodeWords = KeepChange(rules.CodeWords, defaults.CodeWords);
            SensitiveWords = KeepChange(rules.SensitiveWords, defaults.SensitiveWords);
        }

        private static int Choose(int? saved, int defaultValue) => saved >= LowestThreshold && saved <= HighestThreshold ? saved.Value : defaultValue;

        // A blank entry, possible in a file edited by hand, could match every name or description.
        private static IList<string> Choose(string[] saved, IList<string> defaults) => saved == null ? defaults : saved.Where(s => !string.IsNullOrWhiteSpace(s)).ToList();

        private static int? KeepChange(int value, int defaultValue) => value == defaultValue ? (int?)null : value;

        private static string[] KeepChange(IList<string> values, IList<string> defaults) => values.SequenceEqual(defaults) ? null : values.ToArray();
    }

    /// <summary>Choices remembered for one connection.</summary>
    public sealed class ConnectionSettings
    {
        /// <summary>Unique names of the solutions ticked for the last scan.</summary>
        public string[] Solutions { get; set; } = new string[0];
    }
}
