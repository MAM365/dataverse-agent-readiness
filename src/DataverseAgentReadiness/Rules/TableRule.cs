using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>Base class of table rules.</summary>
    public abstract class TableRule : ITableRule
    {
        /// <inheritdoc />
        public abstract string Id { get; }

        /// <inheritdoc />
        public abstract Severity Severity { get; }

        /// <inheritdoc />
        public virtual bool AppliesToMicrosoftTables => false;

        /// <inheritdoc />
        public virtual string GetNotEvaluatedReason(RuleContext context) => null;

        /// <inheritdoc />
        public abstract Finding Evaluate(TableInfo table, RuleContext context);

        /// <summary>Creates a finding on the table. A managed table, or one that cannot be customized, is never AI-fixable.</summary>
        protected Finding CreateFinding(TableInfo table, string message, string remediation, Fixability fixability)
        {
            return new Finding
            {
                RuleId = Id,
                Severity = Severity,
                TableLogicalName = table.LogicalName,
                Message = message,
                Remediation = remediation,
                Fixability = fixability == Fixability.Ai && !table.CanBeUpdated ? Fixability.None : fixability
            };
        }
    }
}
