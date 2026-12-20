using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>Base class of column rules.</summary>
    public abstract class ColumnRule : IColumnRule
    {
        /// <inheritdoc />
        public abstract string Id { get; }

        /// <inheritdoc />
        public abstract Severity Severity { get; }

        /// <inheritdoc />
        public virtual bool AppliesToAllReadableColumns => false;

        /// <inheritdoc />
        public virtual string GetNotEvaluatedReason(RuleContext context) => null;

        /// <inheritdoc />
        public abstract Finding Evaluate(TableInfo table, ColumnInfo column, RuleContext context);

        /// <summary>Creates a finding on the column. A managed column, or one that cannot be customized, is never AI-fixable.</summary>
        protected Finding CreateFinding(TableInfo table, ColumnInfo column, string message, string remediation, Fixability fixability)
        {
            return new Finding
            {
                RuleId = Id,
                Severity = Severity,
                TableLogicalName = table.LogicalName,
                ColumnLogicalName = column.LogicalName,
                Message = message,
                Remediation = remediation,
                Fixability = fixability == Fixability.Ai && !column.CanBeUpdated ? Fixability.None : fixability
            };
        }
    }
}
