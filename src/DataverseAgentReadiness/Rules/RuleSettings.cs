using System.Collections.Generic;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>Thresholds and word lists used by the rules, with their default values.</summary>
    public sealed class RuleSettings
    {
        /// <summary>Table descriptions shorter than this are reported by T02.</summary>
        public int MinimumTableDescriptionLength { get; set; } = 30;

        /// <summary>Column descriptions shorter than this are reported by C02.</summary>
        public int MinimumColumnDescriptionLength { get; set; } = 20;

        /// <summary>Knowledge source descriptions shorter than this are reported by K01.</summary>
        public int MinimumKnowledgeDescriptionLength { get; set; } = 50;

        /// <summary>Beginnings of the descriptions that Copilot Studio generates for Dataverse knowledge sources (K01).</summary>
        public IList<string> GeneratedKnowledgeDescriptions { get; set; } = new List<string>
        {
            "This knowledge source answers questions found in the following Dataverse items:"
        };

        /// <summary>Also applies the column rules C01 to C05 to system and Microsoft columns.</summary>
        public bool IncludeSystemColumns { get; set; }

        /// <summary>Prefixes of tables and columns shipped by Microsoft, in addition to the Microsoft publishers of the environment.</summary>
        public IList<string> MicrosoftPrefixes { get; set; } = new List<string>
        {
            "adx", "bot", "msa", "msdyn", "msdynce", "msdynmkt", "msfp", "mspcat", "mspp", "sa"
        };

        /// <summary>
        /// Logical names of Microsoft tables that always get T05 and T07, even when <see cref="TableScope"/> does not consider them user-facing.
        /// </summary>
        public IList<string> AlwaysIncludedMicrosoftTables { get; set; } = new List<string>();

        /// <summary>Default display names given by the maker portal; a trailing number is ignored.</summary>
        public IList<string> PlaceholderNames { get; set; } = new List<string> { "New column", "New table" };

        /// <summary>Whole words that make a text column look like a code or a reference (C04).</summary>
        public IList<string> CodeWords { get; set; } = new List<string> { "code", "id", "num", "number", "ref", "reference" };

        /// <summary>Words that make a column potentially sensitive (C06). Words of 4 letters or fewer must match a whole word.</summary>
        public IList<string> SensitiveWords { get; set; } = new List<string>
        {
            "email", "phone", "mobile", "birth", "ssn", "nationalid", "passport", "iban", "bic", "salary", "password", "token",
            "secret", "health", "religion"
        };
    }
}
