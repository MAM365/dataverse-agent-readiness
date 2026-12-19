using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>T09: Dataverse search is not provisioned in the environment. Reported once.</summary>
    public sealed class T09SearchNotProvisioned : IEnvironmentRule
    {
        /// <inheritdoc />
        public string Id => "T09";

        /// <inheritdoc />
        public Severity Severity => Severity.High;

        /// <inheritdoc />
        public string GetNotEvaluatedReason(RuleContext context)
        {
            switch (context.SearchStatus?.Status)
            {
                case SearchProvisioningStatus.Provisioned:
                case SearchProvisioningStatus.NotProvisioned: return null;
                case SearchProvisioningStatus.ProvisioningInProgress: return "Dataverse search is still being provisioned.";
                default: return "The Dataverse search status is unknown.";
            }
        }

        /// <inheritdoc />
        public Finding Evaluate(RuleContext context)
        {
            if (context.SearchStatus.Status != SearchProvisioningStatus.NotProvisioned) return null;

            return new Finding
            {
                RuleId = Id,
                Severity = Severity,
                Message = "Dataverse search is not provisioned, so agents cannot search Dataverse tables as knowledge.",
                Remediation = "Enable Dataverse search for the environment in the Power Platform admin center.",
                Fixability = Fixability.Manual
            };
        }
    }
}
