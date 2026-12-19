using System;
using System.Linq;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Model;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Metadata;

namespace DataverseAgentReadiness.Tests.Collectors
{
    [TestClass]
    public class MetadataMapperTests
    {
        private static EntityMetadata BuildTable(params AttributeMetadata[] attributes)
        {
            return new EntityMetadata { LogicalName = "cr123_project", SchemaName = "cr123_Project", DisplayName = SdkObjects.Label("Project"), Description = SdkObjects.Label("A customer project.") }
                .With("MetadataId", (Guid?)new Guid("11111111-1111-1111-1111-111111111111"))
                .With("IsCustomEntity", (bool?)true)
                .With("IsManaged", (bool?)false)
                .With("IsCustomizable", new BooleanManagedProperty(true))
                .With("IsValidForAdvancedFind", (bool?)true)
                .With("IsIntersect", (bool?)false)
                .With("OwnershipType", (OwnershipTypes?)OwnershipTypes.UserOwned)
                .With("ChangeTrackingEnabled", (bool?)true)
                .With("CanEnableSyncToExternalSearchIndex", new BooleanManagedProperty(true))
                .With("SyncToExternalSearchIndex", (bool?)false)
                .With("PrimaryNameAttribute", "cr123_name")
                .With("PrimaryIdAttribute", "cr123_projectid")
                .With("Attributes", attributes);
        }

        [TestMethod]
        public void MapTable_MapsTableProperties()
        {
            var table = MetadataMapper.MapTable(BuildTable(), 1033);

            Assert.AreEqual(new Guid("11111111-1111-1111-1111-111111111111"), table.MetadataId);
            Assert.AreEqual("cr123_project", table.LogicalName);
            Assert.AreEqual("cr123_Project", table.SchemaName);
            Assert.AreEqual("Project", table.DisplayName.Text);
            Assert.AreEqual("A customer project.", table.Description.Text);
            Assert.IsTrue(table.IsCustom);
            Assert.IsFalse(table.IsManaged);
            Assert.IsTrue(table.IsCustomizable);
            Assert.IsTrue(table.IsValidForAdvancedFind);
            Assert.IsFalse(table.IsIntersect);
            Assert.IsTrue(table.IsUserOwned);
            Assert.AreEqual(true, table.ChangeTrackingEnabled);
            Assert.AreEqual(true, table.CanEnableSyncToExternalSearchIndex);
            Assert.AreEqual(false, table.SyncToExternalSearchIndex);
            Assert.AreEqual("cr123_name", table.PrimaryNameAttribute);
        }

        [TestMethod]
        public void MapTable_LeavesUnreturnedPropertiesUnknown()
        {
            var table = MetadataMapper.MapTable(new EntityMetadata { LogicalName = "x" }, 1033);

            Assert.IsNull(table.ChangeTrackingEnabled);
            Assert.IsNull(table.CanEnableSyncToExternalSearchIndex);
            Assert.IsFalse(table.IsCustomizable);
            Assert.IsTrue(table.Description.IsEmpty);
            Assert.AreEqual(0, table.Columns.Count);
        }

        [TestMethod]
        public void MapTable_MapsColumnProperties()
        {
            var name = new StringAttributeMetadata { LogicalName = "cr123_name", SchemaName = "cr123_Name", DisplayName = SdkObjects.Label("Name") }
                .With("IsCustomAttribute", (bool?)true)
                .With("IsCustomizable", new BooleanManagedProperty(true))
                .With("IsSecured", (bool?)true)
                .With("IsValidForRead", (bool?)true);

            var column = MetadataMapper.MapTable(BuildTable(name), 1033).Columns.Single();

            Assert.AreEqual("cr123_name", column.LogicalName);
            Assert.AreEqual("Name", column.DisplayName.Text);
            Assert.AreEqual(ColumnKind.Text, column.Kind);
            Assert.IsTrue(column.IsCustom);
            Assert.IsTrue(column.IsCustomizable);
            Assert.IsTrue(column.IsSecured);
            Assert.IsTrue(column.IsValidForRead);
            Assert.IsTrue(column.IsPrimaryName);
            Assert.IsFalse(column.IsPrimaryId);
            Assert.IsNull(column.AttributeOf);
            Assert.IsTrue(column.Description.IsEmpty);
        }

        [TestMethod]
        public void MapColumn_KeepsAttributeOfForChildColumns()
        {
            var child = new StringAttributeMetadata { LogicalName = "cr123_accountidname" }.With("AttributeOf", "cr123_accountid");

            Assert.AreEqual("cr123_accountid", MetadataMapper.MapColumn(child, null, 1033).AttributeOf);
        }

        [TestMethod]
        public void MapColumn_MapsLookupTargets()
        {
            var lookup = new LookupAttributeMetadata { LogicalName = "cr123_accountid", Targets = new[] { "account" } };

            var column = MetadataMapper.MapColumn(lookup, null, 1033);

            Assert.AreEqual(ColumnKind.Lookup, column.Kind);
            CollectionAssert.AreEqual(new[] { "account" }, column.LookupTargets.ToArray());
        }

        [TestMethod]
        public void MapColumn_MapsChoiceOptionsWithDescriptions()
        {
            var optionSet = new OptionSetMetadata();
            optionSet.Options.Add(new OptionMetadata(SdkObjects.Label("Open"), 1) { Description = SdkObjects.Label("Work has not started.") });
            optionSet.Options.Add(new OptionMetadata(SdkObjects.Label("Closed"), 2));
            var picklist = new PicklistAttributeMetadata { LogicalName = "cr123_stage", OptionSet = optionSet };

            var column = MetadataMapper.MapColumn(picklist, null, 1033);

            Assert.AreEqual(ColumnKind.Choice, column.Kind);
            Assert.AreEqual(2, column.Options.Count);
            Assert.AreEqual(1, column.Options[0].Value);
            Assert.AreEqual("Open", column.Options[0].Label.Text);
            Assert.AreEqual("Work has not started.", column.Options[0].Description.Text);
            Assert.IsTrue(column.Options[1].Description.IsEmpty);
        }

        [TestMethod]
        public void MapColumn_MapsBooleanOptions()
        {
            var boolean = new BooleanAttributeMetadata
            {
                LogicalName = "cr123_active",
                OptionSet = new BooleanOptionSetMetadata(new OptionMetadata(SdkObjects.Label("Yes"), 1), new OptionMetadata(SdkObjects.Label("No"), 0))
            };

            var column = MetadataMapper.MapColumn(boolean, null, 1033);

            Assert.AreEqual(ColumnKind.Boolean, column.Kind);
            Assert.AreEqual("No", column.Options.Single(o => o.Value == 0).Label.Text);
            Assert.AreEqual("Yes", column.Options.Single(o => o.Value == 1).Label.Text);
        }

        [TestMethod]
        public void MapKind_MapsSpecialisedAttributeClasses()
        {
            Assert.AreEqual(ColumnKind.MultiChoice, MetadataMapper.MapKind(new MultiSelectPicklistAttributeMetadata()));
            Assert.AreEqual(ColumnKind.Image, MetadataMapper.MapKind(new ImageAttributeMetadata()));
            Assert.AreEqual(ColumnKind.File, MetadataMapper.MapKind(new FileAttributeMetadata()));
            Assert.AreEqual(ColumnKind.MultilineText, MetadataMapper.MapKind(new MemoAttributeMetadata()));
            Assert.AreEqual(ColumnKind.Money, MetadataMapper.MapKind(new MoneyAttributeMetadata()));
            Assert.AreEqual(ColumnKind.WholeNumber, MetadataMapper.MapKind(new IntegerAttributeMetadata()));
            Assert.AreEqual(ColumnKind.Decimal, MetadataMapper.MapKind(new DecimalAttributeMetadata()));
            Assert.AreEqual(ColumnKind.DateTime, MetadataMapper.MapKind(new DateTimeAttributeMetadata()));
        }
    }
}
