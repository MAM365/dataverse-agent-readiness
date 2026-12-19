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

        /// <summary>Logical name of the table; null for an environment finding.</summary>
        public string TableLogicalName { get; set; }

        /// <summary>Logical name of the column; null for an environment or table finding.</summary>
        public string ColumnLogicalName { get; set; }

        /// <summary>What is wrong.</summary>
        public string Message { get; set; }

        /// <summary>What to do about it.</summary>
        public string Remediation { get; set; }

        /// <summary>How it can be fixed.</summary>
        public Fixability Fixability { get; set; }
    }
}
