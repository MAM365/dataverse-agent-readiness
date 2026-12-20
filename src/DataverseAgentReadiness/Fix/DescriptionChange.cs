using System;

namespace DataverseAgentReadiness.Fix
{
    /// <summary>One description to write, as the user reviewed and accepted it. Cannot change after the confirmation.</summary>
    public sealed class DescriptionChange
    {
        /// <summary>Creates a change from an accepted item.</summary>
        /// <param name="item">Accepted item.</param>
        /// <param name="languageCode">LCID of the language to write.</param>
        public DescriptionChange(FixItem item, int languageCode)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));

            TableId = item.Table.MetadataId;
            TableName = item.Table.LogicalName;
            ColumnName = item.Column?.LogicalName;
            OldText = item.CurrentText ?? string.Empty;
            NewText = item.ProposedText;
            LanguageCode = languageCode;
        }

        /// <summary>Metadata id of the table.</summary>
        public Guid TableId { get; }

        /// <summary>Logical name of the table.</summary>
        public string TableName { get; }

        /// <summary>Logical name of the column; null for the description of the table itself.</summary>
        public string ColumnName { get; }

        /// <summary>Description the user reviewed; empty when there was none.</summary>
        public string OldText { get; }

        /// <summary>Description to write.</summary>
        public string NewText { get; }

        /// <summary>LCID of the language to write.</summary>
        public int LanguageCode { get; }

        /// <inheritdoc />
        public override string ToString() => ColumnName == null ? TableName + " (table)" : TableName + "." + ColumnName;
    }
}
