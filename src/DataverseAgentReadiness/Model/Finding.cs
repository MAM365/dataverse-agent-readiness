using System;

namespace DataverseAgentReadiness.Model
{
    /// <summary>How serious a finding is.</summary>
    public enum Severity
    {
        /// <summary>Information only.</summary>
        Info = 0,
        /// <summary>Low.</summary>
        Low,
        /// <summary>Medium.</summary>
        Medium,
        /// <summary>High.</summary>
        High
    }

    /// <summary>How a finding can be fixed.</summary>
    public enum Fixability
    {
        /// <summary>Cannot be fixed in this environment.</summary>
        None = 0,
        /// <summary>To be fixed by hand.</summary>
        Manual,
        /// <summary>A description can be generated, reviewed and applied by the tool.</summary>
        Ai
    }

    /// <summary>A problem reported by one rule on the environment, a table or a column.</summary>
    public sealed class Finding
    {
        /// <summary>Rule id, e.g. <c>T01</c>.</summary>
        public string RuleId { get; set; }

        /// <summary>Severity.</summary>
        public Severity Severity { get; set; }

        /// <summary>Logical name of the table; null for an environment or knowledge source finding.</summary>
        public string TableLogicalName { get; set; }

        /// <summary>Logical name of the column; null when the finding is not about a column.</summary>
        public string ColumnLogicalName { get; set; }

        /// <summary>Id of the knowledge source (K01, K03); null for any other finding. It is reported once, whatever the number of tables.</summary>
        public Guid? KnowledgeSourceId { get; set; }

        /// <summary>True when the finding is about the whole environment.</summary>
        public bool IsEnvironment => TableLogicalName == null && !KnowledgeSourceId.HasValue;

        /// <summary>What is wrong.</summary>
        public string Message { get; set; }

        /// <summary>What to do about it.</summary>
        public string Remediation { get; set; }

        /// <summary>How it can be fixed.</summary>
        public Fixability Fixability { get; set; }
    }
}
