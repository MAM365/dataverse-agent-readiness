using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using DataverseAgentReadiness.Ai;
using DataverseAgentReadiness.Settings;
using DataverseAgentReadiness.Tests.Fixtures;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;

namespace DataverseAgentReadiness.Tests.Ai
{
    /// <summary>Uses the real client with a fake network.</summary>
    [TestClass]
    public class GenerationTests
    {
        private const string Key = "sk-test-SECRET-0123456789";

        private static readonly AiSettings Azure = new AiSettings { Endpoint = "https://contoso.openai.azure.com/", Model = "m" };
        private static readonly AiSettings OpenAi = new AiSettings { Provider = AiProvider.OpenAi, Model = "m" };
        private static readonly AiSettings Gemini = new AiSettings { Provider = AiProvider.Custom, Endpoint = AiSettings.GeminiEndpoint, Model = "m" };

        [TestMethod]
        public void Suggestions_AreMatchedToTheirItems()
        {
            var network = new FakeNetwork(body => Ok(Answer(body)));
            var result = Generate(Azure, network, 2);

            Assert.AreEqual(0, result.Errors.Count);
            Assert.AreEqual(2, network.Requests.Count);
            Assert.AreEqual(12, result.Suggestions.Count);
            foreach (var suggestion in result.Suggestions)
                Assert.AreEqual("About " + (suggestion.Key.Column?.LogicalName ?? "the table"), suggestion.Value);
        }

        [TestMethod]
        public void Key_IsSentOnlyInTheHeaderOfTheProvider()
        {
            var azure = new FakeNetwork(body => Ok(Answer(body)));
            Generate(Azure, azure);
            var request = azure.Requests.Single();
            Assert.AreEqual("https://contoso.openai.azure.com/openai/v1/chat/completions", request.RequestUri.ToString());
            Assert.AreEqual(Key, request.Headers.GetValues("api-key").Single());
            Assert.IsNull(request.Headers.Authorization);
            Assert.IsFalse(azure.Bodies.Single().Contains(Key));

            var openAi = new FakeNetwork(body => Ok(Answer(body)));
            Generate(OpenAi, openAi);
            Assert.AreEqual("https://api.openai.com/v1/chat/completions", openAi.Requests.Single().RequestUri.ToString());
            Assert.AreEqual("Bearer " + Key, openAi.Requests.Single().Headers.Authorization.ToString());

            var gemini = new FakeNetwork(body => Ok(Answer(body)));
            Assert.AreEqual(6, Generate(Gemini, gemini).Suggestions.Count);
            Assert.AreEqual("https://generativelanguage.googleapis.com/v1beta/openai/chat/completions", gemini.Requests.Single().RequestUri.ToString());
            Assert.AreEqual("Bearer " + Key, gemini.Requests.Single().Headers.Authorization.ToString());
            Assert.IsFalse(gemini.Requests.Single().Headers.Contains("api-key"));
            Assert.IsFalse(gemini.Bodies.Single().Contains(Key));
        }

        [TestMethod]
        public void RefusedKey_StopsAndIsNotRepeatedInTheError()
        {
            var network = new FakeNetwork(body => Error(HttpStatusCode.Unauthorized, "Incorrect API key provided: " + Key));
            var result = Generate(OpenAi, network, 3);

            Assert.AreEqual(1, network.Requests.Count);
            Assert.AreEqual(2, result.Errors.Count);
            StringAssert.Contains(result.Errors[0], "HTTP 401");
            StringAssert.Contains(result.Errors[1], "Requests not sent: 2");
            Assert.IsFalse(string.Join(" ", result.Errors).Contains("SECRET"));
        }

        [TestMethod]
        public void OtherErrors_AreShownWithoutTheKeyAndDoNotStopTheOtherTables()
        {
            var network = new FakeNetwork(body => Error(HttpStatusCode.BadRequest, "Bad value " + Key + " and sk-other***wxyz\r\nsee docs"));
            var result = Generate(Azure, network, 2);

            Assert.AreEqual(2, network.Requests.Count);
            Assert.AreEqual("mam_prj1: The provider returned an error (HTTP 400): Bad value (hidden) and (hidden) see docs", result.Errors[0]);
        }

        [TestMethod]
        public void GeminiErrors_AreReadFromTheirList()
        {
            // Real answers of the Gemini API on 2026-12-20, the first one to a fake key.
            var network = new FakeNetwork(body => GeminiError("Please pass a valid API key"));
            var result = Generate(Gemini, network, 2);
            Assert.AreEqual(1, network.Requests.Count);
            StringAssert.Contains(result.Errors[0], "refused the API key");

            result = Generate(Gemini, new FakeNetwork(body => GeminiError("Invalid JSON payload received. AIzaABC-123 AQ.Abc_9")));
            Assert.AreEqual("mam_prj1: The provider returned an error (HTTP 400): Invalid JSON payload received. (hidden) (hidden)", result.Errors.Single());
        }

        [TestMethod]
        public void Redirection_IsAnError()
        {
            var network = new FakeNetwork(body => new HttpResponseMessage(HttpStatusCode.Redirect) { Headers = { Location = new Uri("https://example.com") } });
            var result = Generate(Azure, network);

            Assert.AreEqual(1, network.Requests.Count);
            StringAssert.Contains(result.Errors.Single(), "HTTP 302");
        }

        [TestMethod]
        public void TooManyRequests_IsSentAgainOnce()
        {
            var count = 0;
            var result = Generate(Azure, new FakeNetwork(body => ++count == 1 ? TooMany() : Ok(Answer(body))));
            Assert.AreEqual(6, result.Suggestions.Count);

            var network = new FakeNetwork(body => TooMany());
            result = Generate(Azure, network, 3);
            Assert.AreEqual(2, network.Requests.Count);
            StringAssert.Contains(result.Errors[0], "HTTP 429");
        }

        [TestMethod]
        public void InvalidAnswer_IsAskedAgainOnceThenReported()
        {
            foreach (var answer in new[] { "oops", "{}", "{\"choices\":[]}", Choice("not json"), Choice("[1]"), Choice("{\"columns\":[{\"logicalName\":{}}]}") })
            {
                var network = new FakeNetwork(body => Ok(answer));
                var result = Generate(Azure, network);

                Assert.AreEqual(2, network.Requests.Count, answer);
                Assert.AreEqual(0, result.Suggestions.Count, answer);
                StringAssert.Contains(result.Errors.Single(), "not in the expected format", answer);
            }
        }

        [TestMethod]
        public void IncompleteAnswer_KeepsWhatWasReceived()
        {
            var content = "{\"table\":{\"description\":\" A\\n project \"},\"columns\":[{\"logicalName\":\"unknown\",\"description\":\"x\"},{\"logicalName\":\"MAM_IBAN\",\"description\":\"Bank account\"},{\"logicalName\":\"mam_stat\",\"description\":\" \"}]}";
            var result = Generate(Azure, new FakeNetwork(body => Ok(Choice(content))));

            CollectionAssert.AreEquivalent(new[] { "A project", "Bank account" }, result.Suggestions.Values.ToArray());
            StringAssert.Contains(result.Errors.Single(), "no description for 4 of 6 items");
        }

        [TestMethod]
        public void RefusedOrCutAnswer_IsExplained()
        {
            var refusal = "{\"choices\":[{\"finish_reason\":\"stop\",\"message\":{\"refusal\":\"No\"}}]}";
            StringAssert.Contains(Generate(Azure, new FakeNetwork(body => Ok(refusal))).Errors.Single(), "refused to answer");
            StringAssert.Contains(Generate(Azure, new FakeNetwork(body => Ok(Choice("{", "length")))).Errors.Single(), "maximum number of tokens");
            StringAssert.Contains(Generate(Azure, new FakeNetwork(body => Ok(Choice("", "content_filter")))).Errors.Single(), "content filter");
        }

        [TestMethod]
        public void UnreachableProvider_StopsWithAClearError()
        {
            var network = new FakeNetwork(body => throw new HttpRequestException("outer", new InvalidOperationException("name not resolved")));
            var result = Generate(Azure, network, 2);

            Assert.AreEqual(1, network.Requests.Count);
            StringAssert.Contains(result.Errors[0], "cannot be reached: name not resolved");
        }

        [TestMethod]
        public void Cancel_StopsAWaitingRequestAndKeepsTheOthers()
        {
            var isCancelled = false;
            var network = new FakeNetwork(body => Ok(Answer(body)));
            network.BeforeAnswer = async token =>
            {
                if (network.Requests.Count < 2) return;
                isCancelled = true;
                await Task.Delay(Timeout.Infinite, token);
            };
            var result = Generate(Azure, network, 3, () => isCancelled);

            Assert.IsTrue(result.WasCancelled);
            Assert.AreEqual(2, network.Requests.Count);
            Assert.AreEqual(6, result.Suggestions.Count);
            Assert.AreEqual(0, result.Errors.Count);
        }

        private static GenerationResult Generate(AiSettings settings, FakeNetwork network, int tableCount = 1, Func<bool> isCancelled = null)
        {
            var requests = Enumerable.Range(0, tableCount)
                .SelectMany(i => PromptBuilder.Build(PromptBuilderTests.GetItems(SampleTables.Project()), settings, 1033)).ToList();
            using (var client = new ChatClient(settings, Key, network))
                return new DescriptionGenerator(client).Generate(requests, null, isCancelled);
        }

        /// <summary>Answers like a model that follows the schema.</summary>
        private static string Answer(string body)
        {
            var metadata = JObject.Parse((string)JObject.Parse(body)["messages"][1]["content"]);
            return Choice(new JObject
            {
                ["table"] = new JObject { ["description"] = "About the table" },
                ["columns"] = new JArray(metadata["columnsToDescribe"].Select(c => new JObject { ["logicalName"] = c["logicalName"], ["description"] = "About " + c["logicalName"] }))
            }.ToString());
        }

        private static string Choice(string content, string finishReason = "stop")
        {
            return new JObject { ["choices"] = new JArray(new JObject { ["finish_reason"] = finishReason, ["message"] = new JObject { ["content"] = content } }) }.ToString();
        }

        private static HttpResponseMessage Ok(string content) => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(content) };

        private static HttpResponseMessage Error(HttpStatusCode status, string message)
        {
            return new HttpResponseMessage(status) { Content = new StringContent(new JObject { ["error"] = new JObject { ["message"] = message } }.ToString()) };
        }

        private static HttpResponseMessage GeminiError(string message)
        {
            var error = new JArray(new JObject { ["error"] = new JObject { ["code"] = 400, ["message"] = message, ["status"] = "INVALID_ARGUMENT" } });
            return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = new StringContent(error.ToString()) };
        }

        private static HttpResponseMessage TooMany()
        {
            var response = Error((HttpStatusCode)429, "Slow down");
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.Zero);
            return response;
        }

        private sealed class FakeNetwork : HttpMessageHandler
        {
            private readonly Func<string, HttpResponseMessage> answer;

            public FakeNetwork(Func<string, HttpResponseMessage> answer)
            {
                this.answer = answer;
            }

            public List<HttpRequestMessage> Requests { get; } = new List<HttpRequestMessage>();

            public List<string> Bodies { get; } = new List<string>();

            public Func<CancellationToken, Task> BeforeAnswer { get; set; } = token => Task.CompletedTask;

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests.Add(request);
                Bodies.Add(await request.Content.ReadAsStringAsync());
                await BeforeAnswer(cancellationToken);
                return answer(Bodies.Last());
            }
        }
    }
}
