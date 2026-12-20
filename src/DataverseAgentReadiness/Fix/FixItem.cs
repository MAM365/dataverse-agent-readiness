using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Fix
{
    /// <summary>What applying a new description would do. The values are in display order.</summary>
    public enum FixState
    {
        /// <summary>There is no description yet in the chosen language.</summary>
        Empty = 0,
        /// <summary>An existing description would be replaced.</summary>
        ReplacesText,
        /// <summary>The component is managed or not customizable.</summary>
        CannotUpdate
    }

    /// <summary>One table or column whose description can be improved, with the choices of the user.</summary>
    public sealed class FixItem
    {
        /// <summary>Table, or table of the column.</summary>
        public TableInfo Table { get; set; }

        /// <summary>Column; null for the description of the table itself.</summary>
        public ColumnInfo Column { get; set; }

        /// <summary>Rules that reported the description, e.g. "C01, C04".</summary>
        public string RuleIds { get; set; }

        /// <summary>Current description in the chosen language; empty when there is none.</summary>
        public string CurrentText { get; set; }

        /// <summary>What applying a new description would do.</summary>
        public FixState State { get; set; }

        /// <summary>Why the description cannot be updated; null when it can.</summary>
        public string BlockedReason { get; set; }

        /// <summary>True when the user asked for a suggestion.</summary>
        public bool IsSelected { get; set; }

        /// <summary>Suggested description, possibly edited by the user; empty when there is none.</summary>
        public string ProposedText { get; set; } = string.Empty;

        /// <summary>True when the user accepted the suggestion.</summary>
        public bool IsAccepted { get; set; }
    }
}
