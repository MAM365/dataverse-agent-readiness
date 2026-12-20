using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Collectors;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DataverseAgentReadiness.Tests.Collectors
{
    [TestClass]
    public class ScanCollectorTests
    {
        private static readonly Guid TableA = new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        private static readonly Guid TableB = new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        private sealed class FakeMetadata : IMetadataCollector
        {
            public Guid FailingId { get; set; }
            public int ReceivedLanguage { get; private set; }
            public ISet<Guid> AllTableIds { get; set; }
            public int AllTableIdsCalls { get; private set; }
            public int GetTableCalls { get; private set; }

            public ISet<Guid> GetAllTableIds()
            {
                AllTableIdsCalls++;
                return AllTableIds ?? throw new InvalidOperationException("List denied");
            }

            public IList<TableSummary> GetTableSummaries(int baseLanguageCode) => throw new NotSupportedException();

            public EnvironmentInfo GetEnvironment() => new EnvironmentInfo { OrganizationName = "org", BaseLanguageCode = 1036 };

            public IList<int> GetLanguageCodes() => new[] { 1033, 1036 };

            public TableInfo GetTable(Guid metadataId, int baseLanguageCode)
            {
                ReceivedLanguage = baseLanguageCode;
                GetTableCalls++;
                if (metadataId == FailingId || (AllTableIds != null && !AllTableIds.Contains(metadataId))) throw new InvalidOperationException("Access denied");
                return new TableInfo { MetadataId = metadataId, LogicalName = "t_" + metadataId.ToString().Substring(0, 1) };
            }
        }

        private sealed class FakeQuickFind : IQuickFindCollector
        {
            public QuickFindInfo GetQuickFind(string tableLogicalName) => new QuickFindInfo { Exists = true, ViewName = "QF " + tableLogicalName };
        }

        private sealed class FakePublishers : IPublisherCollector
        {
            public IList<PublisherInfo> GetPublishers() => new[] { new PublisherInfo { UniqueName = "MAMLAB", Prefix = "mam" } };
        }

        private sealed class FakeKnowledge : IKnowledgeCollector
        {
            public bool HasSource { get; set; }
            public bool HasUnusedSource { get; set; }
            public string Failing { get; set; }

            public IList<KnowledgeSource> GetSources()
            {
                if (Failing == "sources") throw new InvalidOperationException("No such table");
                if (HasUnusedSource) return new[] { new KnowledgeSource { Name = "msft_system" } };
                return HasSource ? new[] { SampleKnowledge.Source("Contracts", null, "mam_servicecontract") } : new KnowledgeSource[0];
            }

            public IDictionary<Guid, ISet<string>> GetSynonymColumns()
            {
                if (!HasSource || Failing == "synonyms") throw new InvalidOperationException("Synonyms denied");
                return new Dictionary<Guid, ISet<string>>();
            }

            public IDictionary<Guid, int> GetGlossaryTermCounts()
            {
                if (!HasSource) throw new InvalidOperationException("Must not be called");
                return new Dictionary<Guid, int>();
            }
        }

        private sealed class BrokenQuickFind : IQuickFindCollector
        {
            public QuickFindInfo GetQuickFind(string tableLogicalName) => new QuickFindInfo { Exists = true, Error = "bad xml" };
        }

        private sealed class FakeSearch : ISearchStatusCollector
        {
            public bool Fail { get; set; }

            public SearchStatusInfo GetSearchStatus()
            {
                if (Fail) throw new FormatException("bad json");
                return new SearchStatusInfo { Status = SearchProvisioningStatus.Provisioned };
            }
        }

        [TestMethod]
        public void Collect_ReturnsEnvironmentSearchStatusAndTables()
        {
            var metadata = new FakeMetadata();
            var result = new ScanCollector(metadata, new FakeQuickFind(), new FakeSearch(), new FakePublishers(), new FakeKnowledge()).Collect(new[] { TableA, TableB }, null, null);

            Assert.AreEqual("org", result.Environment.OrganizationName);
            Assert.AreEqual(SearchProvisioningStatus.Provisioned, result.SearchStatus.Status);
            Assert.AreEqual(2, result.Tables.Count);
            Assert.AreEqual("QF t_a", result.Tables[0].QuickFind.ViewName);
            Assert.AreEqual("mam", result.Publishers.Single().Prefix);
            Assert.AreEqual(1036, metadata.ReceivedLanguage);
            Assert.AreEqual(0, result.Issues.Count);
        }

        [TestMethod]
        public void Collect_FailingTable_IsRecordedAndScanContinues()
        {
            var metadata = new FakeMetadata { FailingId = TableA, AllTableIds = new HashSet<Guid> { TableA, TableB } };
            var result = new ScanCollector(metadata, new FakeQuickFind(), new FakeSearch(), new FakePublishers(), new FakeKnowledge()).Collect(new[] { TableA, TableB }, null, null);

            Assert.AreEqual(1, result.Tables.Count);
            Assert.AreEqual("t_b", result.Tables[0].LogicalName);
            Assert.AreEqual(TableA.ToString(), result.Issues.Single().Scope);
            Assert.AreEqual("Access denied", result.Issues.Single().Message);
            Assert.AreEqual(2, result.RequestedTableCount);
            Assert.AreEqual(0, result.MissingTableCount);
        }

        [TestMethod]
        public void Collect_ComponentsWithoutTable_AreCountedOnceAndExcludedFromTheTotal()
        {
            var metadata = new FakeMetadata { AllTableIds = new HashSet<Guid> { TableA, TableB } };
            var ids = new[] { TableA, Guid.NewGuid(), Guid.NewGuid(), TableB, Guid.NewGuid() };
            var result = new ScanCollector(metadata, new FakeQuickFind(), new FakeSearch(), new FakePublishers(), new FakeKnowledge()).Collect(ids, null, null);

            CollectionAssert.AreEqual(new[] { "t_a", "t_b" }, result.Tables.Select(t => t.LogicalName).ToArray());
            Assert.AreEqual(2, result.RequestedTableCount);
            Assert.AreEqual(3, result.MissingTableCount);
            Assert.AreEqual(0, result.Issues.Count);
            Assert.AreEqual(1, metadata.AllTableIdsCalls);
            Assert.AreEqual(3, metadata.GetTableCalls);
        }

        [TestMethod]
        public void Collect_ListOfAllTablesFails_ReportsEachFailingTable()
        {
            var metadata = new FakeMetadata { FailingId = TableA };
            var result = new ScanCollector(metadata, new FakeQuickFind(), new FakeSearch(), new FakePublishers(), new FakeKnowledge()).Collect(new[] { TableA, TableB }, null, null);

            Assert.AreEqual(1, result.Tables.Count);
            Assert.AreEqual(0, result.MissingTableCount);
            CollectionAssert.AreEqual(new[] { "List denied", "Access denied" }, result.Issues.Select(i => i.Message).ToArray());
        }

        [TestMethod]
        public void Collect_WithoutFailure_DoesNotReadTheListOfAllTables()
        {
            var metadata = new FakeMetadata();
            new ScanCollector(metadata, new FakeQuickFind(), new FakeSearch(), new FakePublishers(), new FakeKnowledge()).Collect(new[] { TableA, TableB }, null, null);

            Assert.AreEqual(0, metadata.AllTableIdsCalls);
        }

        [TestMethod]
        public void Collect_FailingSearchStatus_IsRecordedAndScanContinues()
        {
            var result = new ScanCollector(new FakeMetadata(), new FakeQuickFind(), new FakeSearch { Fail = true }, new FakePublishers(), new FakeKnowledge()).Collect(new[] { TableA }, null, null);

            Assert.IsNull(result.SearchStatus);
            Assert.AreEqual(1, result.Tables.Count);
            Assert.AreEqual("searchstatus", result.Issues.Single().Scope);
        }

        [TestMethod]
        public void Collect_WithoutKnowledgeSource_ReadsNeitherSynonymsNorGlossary()
        {
            var result = CollectKnowledge(new FakeKnowledge());

            Assert.AreEqual(0, result.Knowledge.Sources.Count);
            Assert.AreEqual(0, result.Issues.Count);
        }

        [TestMethod]
        public void Collect_SourceWithoutAgent_IsIgnored()
        {
            var result = CollectKnowledge(new FakeKnowledge { HasUnusedSource = true });

            Assert.AreEqual(0, result.Knowledge.Sources.Count);
            Assert.AreEqual("msft_system", result.Knowledge.IgnoredSources.Single().Name);
            Assert.AreEqual(0, result.Issues.Count);
        }

        [TestMethod]
        public void Collect_UnreadableKnowledgeSources_AreRecordedAndScanContinues()
        {
            var result = CollectKnowledge(new FakeKnowledge { Failing = "sources" });

            Assert.IsNull(result.Knowledge);
            Assert.AreEqual(1, result.Tables.Count);
            Assert.AreEqual("Knowledge sources", result.Issues.Single().Scope);
        }

        [TestMethod]
        public void Collect_UnreadableSynonyms_KeepTheSourcesAndTheGlossary()
        {
            var result = CollectKnowledge(new FakeKnowledge { HasSource = true, Failing = "synonyms" });

            Assert.AreEqual(1, result.Knowledge.Sources.Count);
            Assert.IsNull(result.Knowledge.SynonymColumns);
            Assert.IsNotNull(result.Knowledge.GlossaryTermCounts);
            Assert.AreEqual("Synonyms", result.Issues.Single().Scope);
        }

        private static ScanResult CollectKnowledge(FakeKnowledge knowledge)
        {
            return new ScanCollector(new FakeMetadata(), new FakeQuickFind(), new FakeSearch(), new FakePublishers(), knowledge).Collect(new[] { TableA }, null, null);
        }

        [TestMethod]
        public void Collect_Cancellation_StopsBeforeNextTable()
        {
            var calls = 0;
            var result = new ScanCollector(new FakeMetadata(), new FakeQuickFind(), new FakeSearch(), new FakePublishers(), new FakeKnowledge())
                .Collect(new[] { TableA, TableB }, null, () => ++calls > 1);

            Assert.IsTrue(result.WasCancelled);
            Assert.AreEqual(1, result.Tables.Count);
        }

        [TestMethod]
        public void Collect_UnreadableQuickFindView_IsRecordedAndTableIsKept()
        {
            var result = new ScanCollector(new FakeMetadata(), new BrokenQuickFind(), new FakeSearch(), new FakePublishers(), new FakeKnowledge()).Collect(new[] { TableA }, null, null);

            Assert.AreEqual(1, result.Tables.Count);
            Assert.AreEqual("bad xml", result.Issues.Single().Message);
        }

        [TestMethod]
        public void Collect_ReportsProgressForEachTable()
        {
            var progress = new List<int>();
            new ScanCollector(new FakeMetadata(), new FakeQuickFind(), new FakeSearch(), new FakePublishers(), new FakeKnowledge())
                .Collect(new[] { TableA, TableB, TableA }, (percent, message) => progress.Add(percent), null);

            CollectionAssert.AreEqual(new[] { 0, 50 }, progress);
        }
    }
}
