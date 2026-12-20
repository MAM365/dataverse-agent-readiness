using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>A rule of the catalog (see docs/rules.md). Rules are pure: they only read the model.</summary>
    public interface IRule
    {
        /// <summary>Rule id, e.g. <c>T01</c>.</summary>
        string Id { get; }

        /// <summary>Severity of its findings.</summary>
        Severity Severity { get; }

        /// <summary>Returns why the rule cannot be evaluated in this environment, or null when it can.</summary>
        string GetNotEvaluatedReason(RuleContext context);
    }

    /// <summary>A rule evaluated once per environment.</summary>
    public interface IEnvironmentRule : IRule
    {
        /// <summary>Returns a finding, or null when the rule passes.</summary>
        Finding Evaluate(RuleContext context);
    }

    /// <summary>A rule evaluated once per table.</summary>
    public interface ITableRule : IRule
    {
        /// <summary>True when the rule also applies to user-facing Microsoft tables (see <see cref="TableScope"/>).</summary>
        bool AppliesToMicrosoftTables { get; }

        /// <summary>Returns a finding, or null when the rule passes.</summary>
        Finding Evaluate(TableInfo table, RuleContext context);
    }

    /// <summary>A rule evaluated once per column.</summary>
    public interface IColumnRule : IRule
    {
        /// <summary>True when the rule checks every readable column; false when it checks only in-scope columns.</summary>
        bool AppliesToAllReadableColumns { get; }

        /// <summary>Returns a finding, or null when the rule passes.</summary>
        Finding Evaluate(TableInfo table, ColumnInfo column, RuleContext context);
    }

    /// <summary>A rule evaluated once per knowledge source that uses a scanned table.</summary>
    public interface IKnowledgeSourceRule : IRule
    {
        /// <summary>Returns a finding, or null when the rule passes.</summary>
        Finding Evaluate(KnowledgeSource source, RuleContext context);
    }

    /// <summary>A rule evaluated once per table used as agent knowledge, whatever its origin.</summary>
    public interface IKnowledgeTableRule : IRule
    {
        /// <summary>Returns a finding, or null when the rule passes.</summary>
        Finding Evaluate(TableInfo table, RuleContext context);
    }
}
