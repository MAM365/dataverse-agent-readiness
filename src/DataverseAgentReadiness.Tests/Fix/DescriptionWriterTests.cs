using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DataverseAgentReadiness.Fix;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.Crm.Sdk.Messages;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;

namespace DataverseAgentReadiness.Tests.Fix
{
    [TestClass]
    public class DescriptionWriterTests
    {
        private FakeMetadataStore store;

        [TestInitialize]
        public void CreateStore()
        {
            store = new FakeMetadataStore();
            var stat = new PicklistAttributeMetadata { LogicalName = "mam_stat", OptionSet = new OptionSetMetadata { Options = { new OptionMetadata(new Label("Open", 1033), 1) } } };
            var iban = new StringAttributeMetadata { LogicalName = "mam_iban", MaxLength = 34, DisplayName = new Label("IBAN", 1033), Description = new Label("Compte bancaire", 1036) };
            store.AddTable("mam_prj1", Guid.NewGuid(), iban, stat);
            store.AddTable("mam_other", Guid.NewGuid(), new MoneyAttributeMetadata { LogicalName = "mam_amount", Precision = 2 });
        }

        [TestMethod]
        public void Column_OnlyItsDescriptionIsChangedThenItsTableIsPublished()
        {
            var result = Apply(Change("mam_prj1", "mam_iban", "", "Bank account of the project.")).Single();

            Assert.AreEqual(ApplyStatus.Updated, result.Status, result.Message);
            Assert.IsNull(result.Message);
            CollectionAssert.AreEqual(
                new[] { typeof(RetrieveAttributeRequest), typeof(UpdateAttributeRequest), typeof(RetrieveAttributeRequest), typeof(PublishXmlRequest) },
                store.Requests.Select(r => r.GetType()).ToArray());
            Assert.IsTrue(store.Requests.OfType<RetrieveAttributeRequest>().All(r => r.RetrieveAsIfPublished));

            var update = store.Requests.OfType<UpdateAttributeRequest>().Single();
            Assert.IsTrue(update.MergeLabels);
            Assert.AreEqual("MySolution", update.SolutionUniqueName);
            Assert.AreEqual("mam_prj1", update.EntityName);
            Assert.AreEqual(34, ((StringAttributeMetadata)update.Attribute).MaxLength);
            Assert.AreEqual("<importexportxml><entities><entity>mam_prj1</entity></entities></importexportxml>", store.Requests.OfType<PublishXmlRequest>().Single().ParameterXml);

            var labels = store.Get<AttributeMetadata>("mam_prj1.mam_iban").Description.LocalizedLabels.ToDictionary(l => l.LanguageCode, l => l.Label);
            Assert.AreEqual("Bank account of the project.", labels[1033]);
            Assert.AreEqual("Compte bancaire", labels[1036]);
        }

        [TestMethod]
        public void Table_IsUpdatedWithMergedLabelsInTheSolution()
        {
            Assert.AreEqual(ApplyStatus.Updated, Apply(Change("mam_prj1", null, "", "Projects.")).Single().Status);

            var update = store.Requests.OfType<UpdateEntityRequest>().Single();
            Assert.IsTrue(update.MergeLabels);
            Assert.AreEqual("MySolution", update.SolutionUniqueName);
            Assert.IsTrue(store.Requests.OfType<RetrieveEntityRequest>().All(r => r.RetrieveAsIfPublished && r.EntityFilters == EntityFilters.Entity));
        }

        [TestMethod]
        public void EachChangedTable_IsPublishedOnceAndAFailureDoesNotStopTheOthers()
        {
            store.Before = r =>
            {
                if (r is PublishXmlRequest p && p.ParameterXml.Contains("mam_prj1")) throw new TimeoutException("Timeout on https://secretorg.crm4.dynamics.com/XRMServices now");
            };
            var results = Apply(Change("mam_prj1", "mam_iban", "", "A"), Change("mam_other", "mam_amount", "", "B"), Change("mam_prj1", "mam_stat", "", "C"));

            Assert.AreEqual(2, store.Requests.OfType<PublishXmlRequest>().Count());
            CollectionAssert.AreEqual(new[] { "mam_prj1.mam_iban NotPublished", "mam_prj1.mam_stat NotPublished", "mam_other.mam_amount Updated" }, Format(results));
            Assert.AreEqual("Saved, but publishing failed: Timeout on (address hidden) now", results[0].Message);

            store.Before = r => { };
            store.Requests.Clear();
            results = new DescriptionWriter(store.Service).PublishAgain(results, null);
            CollectionAssert.AreEqual(new[] { "mam_prj1.mam_iban Updated", "mam_prj1.mam_stat Updated" }, Format(results));
            Assert.IsInstanceOfType(store.Requests.Single(), typeof(PublishXmlRequest));
        }

        [TestMethod]
        public void ComponentsThatAreNotAsReviewed_AreNeverWritten()
        {
            FakeMetadataStore.Set(store.Get<AttributeMetadata>("mam_prj1.mam_iban"), "IsManaged", true);
            FakeMetadataStore.Set(store.Get<AttributeMetadata>("mam_prj1.mam_stat"), "IsCustomizable", new BooleanManagedProperty(false));
            store.Get<EntityMetadata>("mam_prj1").Description = new Label("Written by somebody else", 1033);
            store.Remove("mam_other.mam_amount");
            store.Get<EntityMetadata>("mam_other").Description = new Label("Same", 1033);

            var results = Apply(
                Change("mam_prj1", "mam_iban", "", "A"), Change("mam_prj1", "mam_stat", "", "B"), Change("mam_prj1", null, "", "C"),
                Change("mam_other", "mam_amount", "", "D"), Change("mam_other", null, "", "Same"));

            Assert.IsTrue(results.All(r => r.Status == ApplyStatus.Skipped));
            Assert.AreEqual(0, store.Writes.Count());
            StringAssert.Contains(results[0].Message, "managed");
            StringAssert.Contains(results[1].Message, "not customizable");
            StringAssert.Contains(results[2].Message, "changed since the scan");
            StringAssert.Contains(results[3].Message, "could not be read");
            StringAssert.Contains(results[4].Message, "already has this description");
        }

        [TestMethod]
        public void ExistingText_IsReplacedOnlyWhenItIsTheReviewedOne()
        {
            store.Get<EntityMetadata>("mam_prj1").Description = new Label("Old", 1033);
            Assert.AreEqual(ApplyStatus.Skipped, Apply(Change("mam_prj1", null, "Other", "New")).Single().Status);
            Assert.AreEqual(ApplyStatus.Updated, Apply(Change("mam_prj1", null, "Old", "New")).Single().Status);
            Assert.AreEqual("New", store.Get<EntityMetadata>("mam_prj1").Description.LocalizedLabels.Single().Label);
        }

        [TestMethod]
        public void RefusedUpdate_IsReportedAndNotPublished()
        {
            store.Before = r =>
            {
                if (r is UpdateAttributeRequest u && u.Attribute.LogicalName == "mam_iban") throw new InvalidOperationException("No privilege");
            };
            var results = Apply(Change("mam_prj1", "mam_iban", "", "A"), Change("mam_other", "mam_amount", "", "B"));

            CollectionAssert.AreEqual(new[] { "mam_prj1.mam_iban Failed", "mam_other.mam_amount Updated" }, Format(results));
            Assert.AreEqual("No privilege", results[0].Message);
            StringAssert.Contains(store.Requests.OfType<PublishXmlRequest>().Single().ParameterXml, "mam_other");
        }

        [TestMethod]
        public void UnexpectedChange_StopsEverythingAndIsNotPublished()
        {
            store.OnSave = c =>
            {
                if (c is StringAttributeMetadata s) s.MaxLength = 100;
            };
            var results = Apply(Change("mam_prj1", "mam_iban", "", "A"), Change("mam_prj1", "mam_stat", "", "B"), Change("mam_other", "mam_amount", "", "C"));

            CollectionAssert.AreEqual(new[] { "mam_prj1.mam_iban CheckNeeded", "mam_prj1.mam_stat NotStarted", "mam_other.mam_amount NotStarted" }, Format(results));
            Assert.AreEqual("Saved, not published. Unexpected difference in: MaxLength.", results[0].Message);
            Assert.AreEqual(1, store.Writes.Count());
        }

        [TestMethod]
        public void LostTranslation_IsAnUnexpectedChange()
        {
            store.OnSave = c => ((AttributeMetadata)c).Description = new Label("A", 1033);

            var result = Apply(Change("mam_prj1", "mam_iban", "", "A")).Single();
            Assert.AreEqual(ApplyStatus.CheckNeeded, result.Status);
            StringAssert.Contains(result.Message, "Description");
        }

        [TestMethod]
        public void Cancel_StopsBeforeTheNextOneAndPublishesWhatIsSaved()
        {
            var results = new DescriptionWriter(store.Service).Apply(
                new[] { Change("mam_prj1", "mam_iban", "", "A"), Change("mam_prj1", "mam_stat", "", "B"), Change("mam_other", "mam_amount", "", "C") },
                "MySolution", null, () => store.Requests.OfType<UpdateAttributeRequest>().Any());

            CollectionAssert.AreEqual(new[] { "mam_prj1.mam_iban Updated", "mam_prj1.mam_stat NotStarted", "mam_other.mam_amount NotStarted" }, Format(results));
            Assert.AreEqual(1, store.Requests.OfType<PublishXmlRequest>().Count());
        }

        [TestMethod]
        public void Solution_IsRequired()
        {
            Assert.ThrowsExactly<ArgumentException>(() => new DescriptionWriter(store.Service).Apply(new[] { Change("mam_prj1", null, "", "A") }, " ", null, null));
            Assert.AreEqual(0, store.Requests.Count);
        }

        [TestMethod]
        public void Snapshot_ReadsEveryTypeOfColumn()
        {
            var columns = new AttributeMetadata[]
            {
                new StringAttributeMetadata(), new MemoAttributeMetadata(), new IntegerAttributeMetadata(), new BigIntAttributeMetadata(), new DecimalAttributeMetadata(),
                new DoubleAttributeMetadata(), new MoneyAttributeMetadata(), new DateTimeAttributeMetadata(), new LookupAttributeMetadata(), new FileAttributeMetadata(), new ImageAttributeMetadata(),
                new PicklistAttributeMetadata { OptionSet = new OptionSetMetadata() }, new MultiSelectPicklistAttributeMetadata { OptionSet = new OptionSetMetadata() },
                new StateAttributeMetadata { OptionSet = new OptionSetMetadata { Options = { new StateOptionMetadata() } } },
                new StatusAttributeMetadata { OptionSet = new OptionSetMetadata { Options = { new StatusOptionMetadata() } } },
                new BooleanAttributeMetadata { OptionSet = new BooleanOptionSetMetadata(new OptionMetadata(1), new OptionMetadata(0)) }, new UniqueIdentifierAttributeMetadata()
            };
            foreach (var column in columns)
            {
                var before = new MetadataSnapshot(column);
                column.Description = new Label("Ignored", 1033);
                Assert.AreEqual(0, before.GetDifferences(new MetadataSnapshot(column)).Count, column.GetType().Name);
                column.DisplayName = new Label("Changed", 1033);
                Assert.AreEqual("DisplayName", before.GetDifferences(new MetadataSnapshot(column)).Single(), column.GetType().Name);
            }
        }

        [TestMethod]
        public void Backup_HasOldAndNewTextsAndNoEnvironmentInItsName()
        {
            Assert.AreEqual("AgentReadiness_backup_20261220-210509.csv", BackupFile.GetName(new DateTime(2026, 12, 20, 21, 5, 9)));

            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv");
            try
            {
                BackupFile.Write(path, new[] { Change("mam_prj1", "mam_iban", "Old, text", "=New"), Change("mam_prj1", null, "", "Table") });
                Assert.AreEqual(0xEF, File.ReadAllBytes(path)[0]);
                Assert.AreEqual(
                    "Table,Column,LanguageCode,OldDescription,NewDescription\r\nmam_prj1,mam_iban,1033,\"Old, text\",'=New\r\nmam_prj1,,1033,,Table\r\n", File.ReadAllText(path));
            }
            finally
            {
                File.Delete(path);
            }

            using (var dialog = MainControl.CreateBackupDialog())
            {
                Assert.AreEqual(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), dialog.InitialDirectory);
                StringAssert.Matches(dialog.FileName, new Regex(@"^AgentReadiness_backup_\d{8}-\d{6}\.csv$"));
            }
        }

        private IList<ApplyResult> Apply(params DescriptionChange[] changes) => new DescriptionWriter(store.Service).Apply(changes, "MySolution", null, null);

        private static string[] Format(IEnumerable<ApplyResult> results) => results.Select(r => r.Change + " " + r.Status).ToArray();

        private static DescriptionChange Change(string table, string column, string oldText, string newText)
        {
            return new DescriptionChange(
                new FixItem { Table = new TableInfo { LogicalName = table }, Column = column == null ? null : new ColumnInfo { LogicalName = column }, CurrentText = oldText, ProposedText = newText }, 1033);
        }
    }
}
