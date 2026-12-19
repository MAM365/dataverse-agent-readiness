using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>C03: the column display name looks technical or is a placeholder.</summary>
    public sealed class C03ColumnNameTechnical : ColumnRule
    {
        /// <inheritdoc />
        public override string Id => "C03";

        /// <inheritdoc />
        public override Severity Severity => Severity.Medium;

        /// <inheritdoc />
        public override Finding Evaluate(TableInfo table, ColumnInfo column, RuleContext context)
        {
            var reason = NameMatcher.FindTechnicalNameReason(column.DisplayName.Text, column.SchemaName, context.Settings.PlaceholderNames);
            return reason == null
                ? null
                : CreateFinding(table, column, "The display name \"" + column.DisplayName.Text + "\" " + reason + ".", "Use a business name that users would say.", Fixability.Manual);
        }
    }
}
