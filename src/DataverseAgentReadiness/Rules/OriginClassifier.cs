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
        private readonly HashSet<string> publisherPrefixes;

        /// <summary>Creates the classifier.</summary>
        /// <param name="knownMicrosoftPrefixes">Configured Microsoft prefixes.</param>
        /// <param name="publishers">Publishers of the environment; null when they could not be read.</param>
        public OriginClassifier(IEnumerable<string> knownMicrosoftPrefixes, IEnumerable<PublisherInfo> publishers)
        {
            microsoftPrefixes = new HashSet<string>(knownMicrosoftPrefixes, StringComparer.OrdinalIgnoreCase);
            if (publishers == null) return;

            var withPrefix = publishers.Where(p => !string.IsNullOrEmpty(p.Prefix)).ToList();
            publisherPrefixes = new HashSet<string>(withPrefix.Select(p => p.Prefix), StringComparer.OrdinalIgnoreCase);
            microsoftPrefixes.UnionWith(withPrefix.Where(p => IsMicrosoftName(p.UniqueName) || IsMicrosoftName(p.FriendlyName)).Select(p => p.Prefix));
        }

        /// <summary>Classifies a table or column.</summary>
        public ComponentOrigin Classify(string logicalName, bool isCustom, bool isManaged)
        {
            if (!isCustom) return ComponentOrigin.Microsoft;

            // Components created through a publisher get its prefix; Microsoft platform components such as aaduser have none.
            // This is checked before isManaged because some Microsoft columns are reported as custom and unmanaged.
            var separator = (logicalName ?? string.Empty).IndexOf('_');
            if (separator <= 0) return ComponentOrigin.Microsoft;

            var prefix = logicalName.Substring(0, separator);
            if (microsoftPrefixes.Contains(prefix)) return ComponentOrigin.Microsoft;
            if (!isManaged) return ComponentOrigin.Customer;

            // Importing an ISV solution also creates its publisher, so a managed component without one ships with the platform.
            return publisherPrefixes != null && !publisherPrefixes.Contains(prefix) ? ComponentOrigin.Microsoft : ComponentOrigin.Managed;
        }

        private static bool IsMicrosoftName(string name)
        {
            return name != null && name.StartsWith(MicrosoftName, StringComparison.OrdinalIgnoreCase);
        }
    }
}
