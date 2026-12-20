using System.Linq;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>
    /// K02: in-scope columns of a knowledge table have no synonyms. For information: the new agents experience has no synonyms, and
    /// Microsoft documents no field that tells which experience a source comes from
    /// (https://learn.microsoft.com/microsoft-copilot-studio/agents-experience/knowledge-add-dataverse-tables#known-limitations).
    /// </summary>
    public sealed class K02ColumnsWithoutSynonyms : IKnowledgeTableRule
    {
        /// <inheritdoc />
        public string Id => "K02";

        /// <inheritdoc />
        public Severity Severity => Severity.Info;

        /// <inheritdoc />
        public string GetNotEvaluatedReason(RuleContext context)
        {
            return context.GetKnowledgeNotReadReason()
                ?? (context.Knowledge.Sources.Count > 0 && context.Knowledge.SynonymColumns == null ? "The synonyms could not be read." : null);
        }

        /// <inheritdoc />
        public Finding Evaluate(TableInfo table, RuleContext context)
        {
            // Synonyms in one source are enough: another source may not support them.
            var synonymColumns = context.Knowledge.GetSources(table.LogicalName)
                .SelectMany(s => s.GetTables(table.LogicalName))
                .Where(t => context.Knowledge.SynonymColumns.ContainsKey(t.Id))
                .Select(t => context.Knowledge.SynonymColumns[t.Id])
                .ToList();
            var missing = table.Columns
                .Where(c => ColumnScope.IsInScope(c, context.Settings) && !synonymColumns.Any(s => s.Contains(c.LogicalName)))
                .Select(c => c.LogicalName)
                .ToList();
            if (missing.Count == 0) return null;

            return new Finding
            {
                RuleId = Id,
                Severity = Severity,
                TableLogicalName = table.LogicalName,
                Message = "No synonyms for: " + string.Join(", ", missing) + ". Synonyms are optional and not available for every knowledge source.",
                Remediation = "If Copilot Studio shows synonyms when you edit this source, add them for columns users call by another name. If not, use clear column names and descriptions.",
                Fixability = Fixability.Manual
            };
        }
    }
}
