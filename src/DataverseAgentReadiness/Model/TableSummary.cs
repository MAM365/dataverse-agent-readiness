using System;

namespace DataverseAgentReadiness.Model
{
    /// <summary>A table of the environment as listed in the scope panel, without its columns.</summary>
    public sealed class TableSummary
    {
        /// <summary>Metadata id of the table.</summary>
        public Guid MetadataId { get; set; }

        /// <summary>Logical name.</summary>
        public string LogicalName { get; set; }

        /// <summary>Display name in the evaluated language.</summary>
        public LocalizedText DisplayName { get; set; } = LocalizedText.Empty;

        /// <summary>True for a custom table.</summary>
        public bool IsCustom { get; set; }

        /// <summary>True when the table comes from a managed solution.</summary>
        public bool IsManaged { get; set; }

        /// <summary>Who it comes from.</summary>
        public ComponentOrigin Origin { get; set; }
    }
}
