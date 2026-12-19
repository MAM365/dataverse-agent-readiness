using System;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>T02: the table description is too short or repeats the display name.</summary>
    public sealed class T02TableDescriptionTooShort : TableRule
    {
        /// <inheritdoc />
        public override string Id => "T02";

        /// <inheritdoc />
        public override Severity Severity => Severity.Medium;

        /// <inheritdoc />
        public override Finding Evaluate(TableInfo table, RuleContext context)
        {
            if (table.Description.IsEmpty) return null;

            var description = table.Description.Text.Trim();
            var minimum = context.Settings.MinimumTableDescriptionLength;
            string problem = null;
            if (string.Equals(description, table.DisplayName.Text.Trim(), StringComparison.OrdinalIgnoreCase))
                problem = "The table description only repeats the display name.";
            else if (description.Length < minimum)
                problem = "The table description has " + description.Length + " characters; at least " + minimum + " are recommended.";

            return problem == null
                ? null
                : CreateFinding(table, problem, "Describe what one row represents and when to use the table.", Fixability.Ai);
        }
    }
}
