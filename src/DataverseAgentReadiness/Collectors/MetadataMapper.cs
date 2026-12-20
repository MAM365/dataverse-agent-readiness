using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Model;
using Microsoft.Xrm.Sdk.Metadata;

namespace DataverseAgentReadiness.Collectors
{
    /// <summary>
    /// Maps SDK metadata objects to the model POCOs. Pure: no service calls.
    /// </summary>
    public static class MetadataMapper
    {
        /// <summary>Maps a table and its attributes (if they were retrieved).</summary>
        /// <param name="entity">Metadata from <c>RetrieveEntityRequest</c>.</param>
        /// <param name="baseLanguageCode">Organization base language LCID.</param>
        public static TableInfo MapTable(EntityMetadata entity, int baseLanguageCode)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));

            var table = new TableInfo
            {
                MetadataId = entity.MetadataId ?? Guid.Empty,
                LogicalName = entity.LogicalName,
                SchemaName = entity.SchemaName,
                DisplayName = LabelResolver.Resolve(entity.DisplayName, baseLanguageCode),
                Description = LabelResolver.Resolve(entity.Description, baseLanguageCode),
                Descriptions = LabelResolver.GetAll(entity.Description),
                IsCustom = entity.IsCustomEntity == true,
                IsManaged = entity.IsManaged == true,
                IsCustomizable = entity.IsCustomizable?.Value == true,
                IsValidForAdvancedFind = entity.IsValidForAdvancedFind == true,
                IsIntersect = entity.IsIntersect == true,
                IsUserOwned = entity.OwnershipType == OwnershipTypes.UserOwned,
                ChangeTrackingEnabled = entity.ChangeTrackingEnabled,
                CanEnableSyncToExternalSearchIndex = entity.CanEnableSyncToExternalSearchIndex?.Value,
                SyncToExternalSearchIndex = entity.SyncToExternalSearchIndex,
                PrimaryNameAttribute = entity.PrimaryNameAttribute,
                PrimaryIdAttribute = entity.PrimaryIdAttribute
            };

            foreach (var attribute in entity.Attributes ?? new AttributeMetadata[0])
            {
                table.Columns.Add(MapColumn(attribute, table, baseLanguageCode));
            }

            return table;
        }

        /// <summary>Maps one attribute.</summary>
        public static ColumnInfo MapColumn(AttributeMetadata attribute, TableInfo table, int baseLanguageCode)
        {
            if (attribute == null) throw new ArgumentNullException(nameof(attribute));

            return new ColumnInfo
            {
                LogicalName = attribute.LogicalName,
                SchemaName = attribute.SchemaName,
                DisplayName = LabelResolver.Resolve(attribute.DisplayName, baseLanguageCode),
                Description = LabelResolver.Resolve(attribute.Description, baseLanguageCode),
                Descriptions = LabelResolver.GetAll(attribute.Description),
                Kind = MapKind(attribute),
                IsCustom = attribute.IsCustomAttribute == true,
                IsManaged = attribute.IsManaged == true,
                IsCustomizable = attribute.IsCustomizable?.Value == true,
                IsSecured = attribute.IsSecured == true,
                IsValidForRead = attribute.IsValidForRead == true,
                AttributeOf = string.IsNullOrEmpty(attribute.AttributeOf) ? null : attribute.AttributeOf,
                IsPrimaryName = table != null && string.Equals(attribute.LogicalName, table.PrimaryNameAttribute, StringComparison.OrdinalIgnoreCase),
                IsPrimaryId = table != null && string.Equals(attribute.LogicalName, table.PrimaryIdAttribute, StringComparison.OrdinalIgnoreCase),
                LookupTargets = (attribute as LookupAttributeMetadata)?.Targets?.ToList() ?? new List<string>(),
                Options = MapOptions(attribute, baseLanguageCode)
            };
        }

        /// <summary>Simplifies the SDK attribute type.</summary>
        public static ColumnKind MapKind(AttributeMetadata attribute)
        {
            if (attribute is MultiSelectPicklistAttributeMetadata) return ColumnKind.MultiChoice;
            if (attribute is ImageAttributeMetadata) return ColumnKind.Image;
            if (attribute is FileAttributeMetadata) return ColumnKind.File;

            switch (attribute.AttributeType)
            {
                case AttributeTypeCode.String: return ColumnKind.Text;
                case AttributeTypeCode.Memo: return ColumnKind.MultilineText;
                case AttributeTypeCode.Lookup:
                case AttributeTypeCode.Customer:
                case AttributeTypeCode.Owner: return ColumnKind.Lookup;
                case AttributeTypeCode.Picklist: return ColumnKind.Choice;
                case AttributeTypeCode.State: return ColumnKind.State;
                case AttributeTypeCode.Status: return ColumnKind.Status;
                case AttributeTypeCode.Boolean: return ColumnKind.Boolean;
                case AttributeTypeCode.Integer: return ColumnKind.WholeNumber;
                case AttributeTypeCode.BigInt: return ColumnKind.BigInt;
                case AttributeTypeCode.Decimal: return ColumnKind.Decimal;
                case AttributeTypeCode.Double: return ColumnKind.Float;
                case AttributeTypeCode.Money: return ColumnKind.Money;
                case AttributeTypeCode.DateTime: return ColumnKind.DateTime;
                case AttributeTypeCode.Uniqueidentifier: return ColumnKind.UniqueIdentifier;
                default: return ColumnKind.Other;
            }
        }

        private static IList<ChoiceOptionInfo> MapOptions(AttributeMetadata attribute, int baseLanguageCode)
        {
            var options = new List<ChoiceOptionInfo>();

            var enumAttribute = attribute as EnumAttributeMetadata;
            if (enumAttribute?.OptionSet?.Options != null)
            {
                options.AddRange(enumAttribute.OptionSet.Options
                    .Where(o => o.Value.HasValue)
                    .Select(o => MapOption(o, o.Value.Value, baseLanguageCode)));
            }

            var booleanAttribute = attribute as BooleanAttributeMetadata;
            if (booleanAttribute?.OptionSet != null)
            {
                if (booleanAttribute.OptionSet.FalseOption != null)
                    options.Add(MapOption(booleanAttribute.OptionSet.FalseOption, 0, baseLanguageCode));
                if (booleanAttribute.OptionSet.TrueOption != null)
                    options.Add(MapOption(booleanAttribute.OptionSet.TrueOption, 1, baseLanguageCode));
            }

            return options;
        }

        private static ChoiceOptionInfo MapOption(OptionMetadata option, int value, int baseLanguageCode)
        {
            return new ChoiceOptionInfo
            {
                Value = value,
                Label = LabelResolver.Resolve(option.Label, baseLanguageCode),
                Description = LabelResolver.Resolve(option.Description, baseLanguageCode)
            };
        }
    }
}
