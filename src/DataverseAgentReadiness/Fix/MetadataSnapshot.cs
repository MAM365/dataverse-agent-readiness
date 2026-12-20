using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Xml.Linq;
using Microsoft.Xrm.Sdk.Metadata;

namespace DataverseAgentReadiness.Fix
{
    /// <summary>Copy of every property of a table or column definition, to prove that only its description was changed. Pure.</summary>
    public sealed class MetadataSnapshot
    {
        // The description is compared separately, per language. The others change with any update.
        private static readonly string[] IgnoredProperties = { "Description", "ModifiedOn", "HasChanged" };

        private readonly IDictionary<string, string> properties;

        /// <summary>Copies a definition.</summary>
        public MetadataSnapshot(MetadataBase component)
        {
            if (component == null) throw new ArgumentNullException(nameof(component));

            var document = new XDocument();
            using (var writer = document.CreateWriter())
                new DataContractSerializer(component.GetType()).WriteObject(writer, component);
            properties = document.Root.Elements()
                .Where(e => !IgnoredProperties.Contains(e.Name.LocalName))
                .ToDictionary(e => e.Name.LocalName, e => e.ToString(SaveOptions.DisableFormatting));
        }

        /// <summary>Returns the names of the properties that differ, without the description.</summary>
        public IList<string> GetDifferences(MetadataSnapshot other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));

            return properties.Keys.Union(other.properties.Keys)
                .Where(name => !properties.TryGetValue(name, out var mine) || !other.properties.TryGetValue(name, out var theirs) || mine != theirs)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();
        }
    }
}
