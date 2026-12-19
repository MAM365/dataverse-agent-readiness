using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Rules
{
    /// <summary>
    /// Tells Microsoft, managed and customer components apart. Microsoft Learn documents no flag for this: many Microsoft
    /// tables are reported as custom and managed, so the publisher prefix of the name is used.
    /// </summary>
    public sealed class OriginClassifier
    {
        private const string MicrosoftName = "Microsoft";

        private readonly HashSet<string> microsoftPrefixes;

        /// <summary>Creates the classifier.</summary>
        /// <param name="knownMicrosoftPrefixes">Configured Microsoft prefixes.</param>
        /// <param name="publishers">Publishers of the environment; null when they could not be read.</param>
        public OriginClassifier(IEnumerable<string> knownMicrosoftPrefixes, IEnumerable<PublisherInfo> publishers)
        {
            microsoftPrefixes = new HashSet<string>(knownMicrosoftPrefixes, StringComparer.OrdinalIgnoreCase);
            microsoftPrefixes.UnionWith((publishers ?? new PublisherInfo[0])
                .Where(p => !string.IsNullOrEmpty(p.Prefix) && (IsMicrosoftName(p.UniqueName) || IsMicrosoftName(p.FriendlyName)))
                .Select(p => p.Prefix));
        }

        /// <summary>Classifies a table or column.</summary>
        public ComponentOrigin Classify(string logicalName, bool isCustom, bool isManaged)
        {
            if (!isCustom) return ComponentOrigin.Microsoft;
            if (!isManaged) return ComponentOrigin.Customer;

            // Components created through a publisher get its prefix; Microsoft platform tables such as aaduser have none.
            var separator = (logicalName ?? string.Empty).IndexOf('_');
            if (separator <= 0) return ComponentOrigin.Microsoft;

            return microsoftPrefixes.Contains(logicalName.Substring(0, separator)) ? ComponentOrigin.Microsoft : ComponentOrigin.Managed;
        }

        private static bool IsMicrosoftName(string name)
        {
            return name != null && name.StartsWith(MicrosoftName, StringComparison.OrdinalIgnoreCase);
        }
    }
}
