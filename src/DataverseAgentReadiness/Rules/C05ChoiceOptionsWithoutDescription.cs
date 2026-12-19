using System.Linq;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>C05: a choice column has options without a description.</summary>
    public sealed class C05ChoiceOptionsWithoutDescription : ColumnRule
    {
        /// <inheritdoc />
        public override string Id => "C05";

        /// <inheritdoc />
        public override Severity Severity => Severity.Low;

        /// <inheritdoc />
        public override Finding Evaluate(TableInfo table, ColumnInfo column, RuleContext context)
        {
            if (column.Kind != ColumnKind.Choice && column.Kind != ColumnKind.MultiChoice) return null;

            var missing = column.Options.Count(o => o.Description.IsEmpty);
            return missing == 0
                ? null
                : CreateFinding(table, column, missing + " of " + column.Options.Count + " options have no description.", "Describe when each option is used.", Fixability.Manual);
        }
    }
}
