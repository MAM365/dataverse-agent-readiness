using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>T03: the table display name looks technical or is a placeholder.</summary>
    public sealed class T03TableNameTechnical : TableRule
    {
        /// <inheritdoc />
        public override string Id => "T03";

        /// <inheritdoc />
        public override Severity Severity => Severity.Medium;

        /// <inheritdoc />
        public override Finding Evaluate(TableInfo table, RuleContext context)
        {
            var reason = NameMatcher.FindTechnicalNameReason(table.DisplayName.Text, table.SchemaName, context.Settings.PlaceholderNames);
            return reason == null
                ? null
                : CreateFinding(table, "The display name \"" + table.DisplayName.Text + "\" " + reason + ".", "Use a business name that users would say.", Fixability.Manual);
        }
    }
}
