using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>K01: the knowledge source has no description, or a short one.</summary>
    public sealed class K01KnowledgeSourceDescription : IKnowledgeSourceRule
    {
        /// <inheritdoc />
        public string Id => "K01";

        /// <inheritdoc />
        public Severity Severity => Severity.Medium;

        /// <inheritdoc />
        public string GetNotEvaluatedReason(RuleContext context) => context.GetKnowledgeNotReadReason();

        /// <inheritdoc />
        public Finding Evaluate(KnowledgeSource source, RuleContext context)
        {
            var length = (source.Description ?? string.Empty).Trim().Length;
            var minimum = context.Settings.MinimumKnowledgeDescriptionLength;
            if (length >= minimum) return null;

            return new Finding
            {
                RuleId = Id,
                Severity = Severity,
                KnowledgeSourceId = source.Id,
                Message = length == 0
                    ? "The knowledge source has no description."
                    : "The description of the knowledge source has " + length + " characters; at least " + minimum + " are recommended.",
                Remediation = "In Copilot Studio, describe what the source contains and when the agent should use it.",
                Fixability = Fixability.Manual
            };
        }
    }
}
