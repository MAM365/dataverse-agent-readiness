using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>K03: the knowledge source has no glossary term. For information, for the same reason as <see cref="K02ColumnsWithoutSynonyms"/>.</summary>
    public sealed class K03NoGlossaryTerm : IKnowledgeSourceRule
    {
        /// <inheritdoc />
        public string Id => "K03";

        /// <inheritdoc />
        public Severity Severity => Severity.Info;

        /// <inheritdoc />
        public string GetNotEvaluatedReason(RuleContext context)
        {
            return context.GetKnowledgeNotReadReason()
                ?? (context.Knowledge.Sources.Count > 0 && context.Knowledge.GlossaryTermCounts == null ? "The glossary terms could not be read." : null);
        }

        /// <inheritdoc />
        public Finding Evaluate(KnowledgeSource source, RuleContext context)
        {
            if (context.Knowledge.GlossaryTermCounts.ContainsKey(source.Id)) return null;

            return new Finding
            {
                RuleId = Id,
                Severity = Severity,
                KnowledgeSourceId = source.Id,
                Message = "This knowledge source has no glossary terms. They are optional and not available for every knowledge source.",
                Remediation = "If Copilot Studio shows a glossary when you edit this source, add your business terms and acronyms. If not, explain them in the table and column descriptions.",
                Fixability = Fixability.Manual
            };
        }
    }
}
