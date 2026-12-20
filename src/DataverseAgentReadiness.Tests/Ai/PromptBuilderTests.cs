using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Ai;
using DataverseAgentReadiness.Fix;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;
using DataverseAgentReadiness.Settings;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;

namespace DataverseAgentReadiness.Tests.Ai
{
    [TestClass]
    public class PromptBuilderTests
    {
        private static readonly AiSettings Azure = new AiSettings { Endpoint = "https://contoso.openai.azure.com", Model = "my-deployment" };

        [TestMethod]
        public void OneTable_IsOneRequestWithTheSelectedItems()
        {
            var request = Build(SampleTables.Project()).Single();
            var body = JObject.Parse(request.Body);
            var metadata = GetMetadata(request);

            Assert.AreEqual("my-deployment", (string)body["model"]);
            Assert.AreEqual(8000, (int)body["max_completion_tokens"]);
            Assert.AreEqual("json_schema", (string)body["response_format"]["type"]);
            Assert.IsTrue((bool)body["response_format"]["json_schema"]["strict"]);
            Assert.AreEqual("mam_prj1", (string)metadata["table"]["logicalName"]);
            Assert.IsTrue((bool)metadata["describeTable"]);
            CollectionAssert.AreEquivalent(
                new[] { "mam_amt_val", "mam_iban", "mam_newcolumn", "mam_ref_code", "mam_stat" },
                metadata["columnsToDescribe"].Select(c => (string)c["logicalName"]).ToArray());
            StringAssert.Contains((string)body["messages"][0]["content"], "Write in English");
        }

        [TestMethod]
        public void OnlyKnownPropertiesAreSent()
        {
            var table = SampleTables.Project();
            var choice = table.Columns.First(c => c.LogicalName == "mam_stat");
            choice.Options = new[] { new ChoiceOptionInfo { Value = 123456789, Label = SampleTables.Text("Open") } };
            table.Columns.First(c => c.LogicalName == "mam_ref_code").LookupTargets = new[] { "account" };
            var request = Build(table).Single();

            var allowed = new[] { "table", "describeTable", "columnsToDescribe", "otherColumns", "logicalName", "displayName", "type", "lookupTo", "choices", "currentDescription" };
            var names = GetMetadata(request).Descendants().OfType<JProperty>().Select(p => p.Name).Distinct().ToList();
            Assert.AreEqual(0, names.Except(allowed).Count(), string.Join(", ", names));
            CollectionAssert.AreEquivalent(
                new[] { "model", "messages", "max_completion_tokens", "response_format" }, JObject.Parse(request.Body).Properties().Select(p => p.Name).ToArray());
            StringAssert.Contains(request.Body, "Open");
            Assert.IsFalse(request.Body.Contains("123456789"));
        }

        [TestMethod]
        public void EnvironmentAndAgents_AreNeverSent()
        {
            var scan = new ScanResult
            {
                Environment = new EnvironmentInfo { OrganizationName = "SecretOrg", Url = "https://secretorg.crm4.dynamics.com", BaseLanguageCode = 1033 },
                Knowledge = SampleKnowledge.Info(SampleKnowledge.Source("SecretSource", "Secret text", "mam_prj1")),
                Tables = { SampleTables.Project() }
            };
            new RuleEngine(new RuleSettings()).Evaluate(scan);
            var items = FixItemBuilder.Build(scan, 1033);
            var body = PromptBuilder.Build(items, Azure, 1033).Single().Body;

            Assert.IsFalse(body.ToLowerInvariant().Contains("secret"));
            foreach (var usage in scan.Knowledge.Sources.SelectMany(s => s.Usages)) Assert.IsFalse(body.Contains(usage.AgentName));
        }

        [TestMethod]
        public void ComponentsThatCannotBeUpdated_AreNotSent()
        {
            var table = SampleTables.Project();
            table.Columns.First(c => c.LogicalName == "mam_iban").IsManaged = true;
            table.Columns.First(c => c.LogicalName == "mam_amt_val").IsCustomizable = false;
            var body = Build(table).Single().Body;

            Assert.IsFalse(body.Contains("mam_iban"));
            Assert.IsFalse(body.Contains("mam_amt_val"));
            StringAssert.Contains(body, "mam_ref_code");

            table.IsManaged = true;
            foreach (var column in table.Columns) column.IsManaged = true;
            Assert.AreEqual(0, Build(table).Count);
        }

        [TestMethod]
        public void ManyColumns_AreSplitAndTheTableIsAskedOnce()
        {
            var table = SampleTables.Project();
            table.Columns = Enumerable.Range(0, 95).Select(i => SampleTables.Column("mam_c" + i.ToString("00"), "Name " + i, ColumnKind.Text)).ToList();
            var requests = Build(table);

            CollectionAssert.AreEqual(new[] { 41, 40, 15 }, requests.Select(r => r.Items.Count).ToArray());
            Assert.AreEqual(96, requests.SelectMany(r => r.Items).Distinct().Count());
            CollectionAssert.AreEqual(new[] { true, false, false }, requests.Select(r => (bool)GetMetadata(r)["describeTable"]).ToArray());
            Assert.IsNull(JObject.Parse(requests[1].Body)["response_format"]["json_schema"]["schema"]["properties"]["table"]);
        }

        [TestMethod]
        public void TableAlone_IsSentWithItsOtherColumnsAsContext()
        {
            var table = SampleTables.Project();
            var items = GetItems(table).Where(i => i.Column == null).ToList();
            var metadata = GetMetadata(PromptBuilder.Build(items, Azure, 1036).Single());

            Assert.IsNull(metadata["columnsToDescribe"]);
            Assert.AreEqual(5, metadata["otherColumns"].Count());
        }

        [TestMethod]
        public void OpenAi_IsAskedNotToStoreTheRequest()
        {
            var settings = new AiSettings { Provider = AiProvider.OpenAi, Model = "some-model" };
            var body = JObject.Parse(PromptBuilder.Build(GetItems(SampleTables.Project()), settings, 1033).Single().Body);

            Assert.IsFalse((bool)body["store"]);
        }

        [TestMethod]
        public void CustomProvider_GetsOnlyTheCommonParameters()
        {
            var settings = new AiSettings { Provider = AiProvider.Custom, Endpoint = AiSettings.GeminiEndpoint, Model = "some-model" };
            var requests = PromptBuilder.Build(GetItems(SampleTables.Project()), settings, 1033);

            // Gemini rejects unknown parameters.
            CollectionAssert.AreEquivalent(
                new[] { "model", "messages", "max_completion_tokens", "response_format" }, JObject.Parse(requests.Single().Body).Properties().Select(p => p.Name).ToArray());
            StringAssert.Contains(RequestPreview.Format(requests, settings), "Sent to: https://generativelanguage.googleapis.com/v1beta/openai/chat/completions");
            StringAssert.Contains(RequestPreview.Format(requests, settings), "Authorization header, not shown");
        }

        [TestMethod]
        public void Preview_ShowsTheWholeBodyAndTheDestination()
        {
            var requests = Build(SampleTables.Project());
            var preview = RequestPreview.Format(requests, Azure);

            StringAssert.Contains(preview, "Sent to: https://contoso.openai.azure.com/openai/v1/chat/completions");
            var flat = string.Concat(preview.Where(c => !char.IsWhiteSpace(c)));
            foreach (var value in JObject.Parse(requests[0].Body).Descendants().OfType<JValue>().Where(v => v.Type == JTokenType.String))
                StringAssert.Contains(flat, string.Concat(((string)value).Where(c => !char.IsWhiteSpace(c))));
        }

        internal static IList<FixItem> GetItems(params TableInfo[] tables)
        {
            var scan = new ScanResult { Tables = tables.ToList() };
            new RuleEngine(new RuleSettings()).Evaluate(scan);
            return FixItemBuilder.Build(scan, 1033);
        }

        private static IList<DescriptionRequest> Build(TableInfo table) => PromptBuilder.Build(GetItems(table), Azure, 1033);

        private static JObject GetMetadata(DescriptionRequest request) => JObject.Parse((string)JObject.Parse(request.Body)["messages"][1]["content"]);
    }
}
