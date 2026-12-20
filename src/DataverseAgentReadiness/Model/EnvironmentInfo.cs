using System.Collections.Generic;

namespace DataverseAgentReadiness.Model
{
    /// <summary>Organization-level information read at the start of a scan.</summary>
    public sealed class EnvironmentInfo
    {
        /// <summary>Organization name.</summary>
        public string OrganizationName { get; set; }

        /// <summary>Web address of the environment; null when unknown.</summary>
        public string Url { get; set; }

        /// <summary>Base language LCID of the organization (<c>organization.languagecode</c>), used to read labels.</summary>
        public int BaseLanguageCode { get; set; }

        /// <summary>LCIDs of the languages enabled in the environment; null when they could not be read.</summary>
        public IList<int> LanguageCodes { get; set; }
    }
}
