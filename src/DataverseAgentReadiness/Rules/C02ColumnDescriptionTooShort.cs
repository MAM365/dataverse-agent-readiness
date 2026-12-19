using System;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>C02: the column description is too short or repeats the display name.</summary>
    public sealed class C02ColumnDescriptionTooShort : ColumnRule
    {
        /// <inheritdoc />
        public override string Id => "C02";

        /// <inheritdoc />
        public override Severity Severity => Severity.Low;

        /// <inheritdoc />
        public override Finding Evaluate(TableInfo table, ColumnInfo column, RuleContext context)
        {
            if (column.Description.IsEmpty) return null;

            var description = column.Description.Text.Trim();
            var minimum = context.Settings.MinimumColumnDescriptionLength;
            string problem = null;
            if (string.Equals(description, column.DisplayName.Text.Trim(), StringComparison.OrdinalIgnoreCase))
                problem = "The description only repeats the display name.";
            else if (description.Length < minimum)
                problem = "The description \"" + description + "\" has " + description.Length + " characters; at least " + minimum + " are recommended.";

            return problem == null
                ? null
                : CreateFinding(table, column, problem, "Describe what the column contains, with its unit or format.", Fixability.Ai);
        }
    }
}
