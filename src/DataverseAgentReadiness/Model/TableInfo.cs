using System;
using System.Collections.Generic;

namespace DataverseAgentReadiness.Model
{
    /// <summary>Metadata of one table and its columns, mapped from the SDK without any Dataverse dependency.</summary>
    public sealed class TableInfo
    {
        /// <summary>Metadata id of the table.</summary>
        public Guid MetadataId { get; set; }

        /// <summary>Logical name, e.g. <c>cr123_project</c>.</summary>
        public string LogicalName { get; set; }

        /// <summary>Schema name, e.g. <c>cr123_Project</c>.</summary>
        public string SchemaName { get; set; }

        /// <summary>Display name in the evaluated language.</summary>
        public LocalizedText DisplayName { get; set; } = LocalizedText.Empty;

        /// <summary>Description in the evaluated language.</summary>
        public LocalizedText Description { get; set; } = LocalizedText.Empty;

        /// <summary>Descriptions in every language that has one.</summary>
        public IList<LocalizedText> Descriptions { get; set; } = new List<LocalizedText>();

        /// <summary>True for a custom table.</summary>
        public bool IsCustom { get; set; }

        /// <summary>True when the table comes from a managed solution.</summary>
        public bool IsManaged { get; set; }

        /// <summary>Who it comes from; set by the rule engine.</summary>
        public ComponentOrigin Origin { get; set; }

        /// <summary>True when the table can be customized (writes are allowed only then).</summary>
        public bool IsCustomizable { get; set; }

        /// <summary>True when the tool may change the description: unmanaged and customizable.</summary>
        public bool CanBeUpdated => !IsManaged && IsCustomizable;

        /// <summary>True when the table is shown in Advanced Find.</summary>
        public bool IsValidForAdvancedFind { get; set; }

        /// <summary>True for the intersect table of a many-to-many relationship.</summary>
        public bool IsIntersect { get; set; }

        /// <summary>True when rows are owned by users or teams (ownership type <c>UserOwned</c>).</summary>
        public bool IsUserOwned { get; set; }

        /// <summary>Change tracking setting, null when not returned.</summary>
        public bool? ChangeTrackingEnabled { get; set; }

        /// <summary>Whether the table can be added to Dataverse search, null when not returned.</summary>
        public bool? CanEnableSyncToExternalSearchIndex { get; set; }

        /// <summary>Whether the table is currently enabled for Dataverse search, null when not returned.</summary>
        public bool? SyncToExternalSearchIndex { get; set; }

        /// <summary>Logical name of the primary name column.</summary>
        public string PrimaryNameAttribute { get; set; }

        /// <summary>Logical name of the primary key column.</summary>
        public string PrimaryIdAttribute { get; set; }

        /// <summary>All columns returned by the metadata (filtering to in-scope columns is done by the rules).</summary>
        public IList<ColumnInfo> Columns { get; set; } = new List<ColumnInfo>();

        /// <summary>Quick Find view of the table; null until collected.</summary>
        public QuickFindInfo QuickFind { get; set; }

        /// <summary>Score of the table; null until the score calculator has run.</summary>
        public TableScore Score { get; set; }
    }
}
