using System.Collections.Generic;

namespace DataverseAgentReadiness.Model
{
    /// <summary>Metadata of one column, mapped from the SDK without any Dataverse dependency.</summary>
    public sealed class ColumnInfo
    {
        /// <summary>Logical name, e.g. <c>cr123_amount</c>.</summary>
        public string LogicalName { get; set; }

        /// <summary>Schema name, e.g. <c>cr123_Amount</c>.</summary>
        public string SchemaName { get; set; }

        /// <summary>Display name in the evaluated language.</summary>
        public LocalizedText DisplayName { get; set; } = LocalizedText.Empty;

        /// <summary>Description in the evaluated language.</summary>
        public LocalizedText Description { get; set; } = LocalizedText.Empty;

        /// <summary>Descriptions in every language that has one.</summary>
        public IList<LocalizedText> Descriptions { get; set; } = new List<LocalizedText>();

        /// <summary>Simplified data type.</summary>
        public ColumnKind Kind { get; set; }

        /// <summary>True for a custom column.</summary>
        public bool IsCustom { get; set; }

        /// <summary>True when the column comes from a managed solution.</summary>
        public bool IsManaged { get; set; }

        /// <summary>Who it comes from; set by the rule engine.</summary>
        public ComponentOrigin Origin { get; set; }

        /// <summary>True when the column can be customized (writes are allowed only then).</summary>
        public bool IsCustomizable { get; set; }

        /// <summary>True when the tool may change the description: unmanaged and customizable.</summary>
        public bool CanBeUpdated => !IsManaged && IsCustomizable;

        /// <summary>True when column security is enabled.</summary>
        public bool IsSecured { get; set; }

        /// <summary>True when the column can be read.</summary>
        public bool IsValidForRead { get; set; }

        /// <summary>Parent column for child/virtual helper columns (e.g. lookup name columns); null otherwise.</summary>
        public string AttributeOf { get; set; }

        /// <summary>True for the table's primary name column.</summary>
        public bool IsPrimaryName { get; set; }

        /// <summary>True for the table's primary key column.</summary>
        public bool IsPrimaryId { get; set; }

        /// <summary>Target tables of a lookup column; empty for other kinds.</summary>
        public IList<string> LookupTargets { get; set; } = new List<string>();

        /// <summary>Options of a choice, status or yes/no column; empty for other kinds.</summary>
        public IList<ChoiceOptionInfo> Options { get; set; } = new List<ChoiceOptionInfo>();
    }
}
