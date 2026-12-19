namespace DataverseAgentReadiness.Model
{
    /// <summary>Organization-level information read at the start of a scan.</summary>
    public sealed class EnvironmentInfo
    {
        /// <summary>Organization name.</summary>
        public string OrganizationName { get; set; }

        /// <summary>Base language LCID of the organization (<c>organization.languagecode</c>), used to read labels.</summary>
        public int BaseLanguageCode { get; set; }
    }
}
