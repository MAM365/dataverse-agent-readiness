using System;
using System.IO;
using System.Linq;
using System.Text;
using DataverseAgentReadiness.Settings;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using XrmToolBox.Extensibility;

namespace DataverseAgentReadiness.Tests.Settings
{
    [TestClass]
    public class AiSettingsTests
    {
        private const string Key = "sk-test-SECRET-0123456789";

        [TestInitialize]
        public void ClearSettings() => TestSetup.ClearSettings();

        [TestCleanup]
        public void Clean() => TestSetup.ClearSettings();

        [TestMethod]
        public void Key_IsEncryptedInTheSettingsFileAndReadBack()
        {
            var settings = Azure("https://contoso.openai.azure.com");
            Assert.IsNull(AiSettingsInput.Complete(settings, " " + Key + " ", null));
            new SettingsStore().Save(new PluginSettings { Ai = settings });

            var file = File.ReadAllText(Directory.GetFiles(Paths.SettingsPath, "*", SearchOption.AllDirectories).Single());
            StringAssert.Contains(file, "contoso");
            Assert.IsFalse(file.Contains("SECRET"));
            Assert.IsFalse(file.Contains(Convert.ToBase64String(Encoding.UTF8.GetBytes(Key))));
            Assert.IsFalse(file.Contains(Convert.ToBase64String(Encoding.Unicode.GetBytes(Key))));

            var loaded = new SettingsStore().Load().Ai;
            Assert.AreEqual(Key, SecretProtector.Unprotect(loaded.ProtectedKey));
            Assert.AreEqual("my-model", loaded.Model);
            Assert.AreEqual(8000, loaded.MaxTokens);
        }

        [TestMethod]
        public void Protect_GivesADifferentTextEachTime()
        {
            Assert.AreNotEqual(SecretProtector.Protect(Key), SecretProtector.Protect(Key));
        }

        [TestMethod]
        public void Unprotect_DamagedText_ReturnsNull()
        {
            var text = SecretProtector.Protect(Key);
            foreach (var damaged in new[] { null, "", "not base64!", "AAAA", text.Substring(0, text.Length - 8) })
                Assert.IsNull(SecretProtector.Unprotect(damaged), damaged);
        }

        [TestMethod]
        public void OnlyAzureAddressesOverHttps_AreAccepted()
        {
            foreach (var address in new[] { "https://a.openai.azure.com", " https://a.openai.azure.com/openai/v1/ ", "https://a.services.ai.azure.com/api/projects/p" })
                StringAssert.EndsWith(Azure(address).GetRequestUrl().ToString(), ".azure.com/openai/v1/chat/completions");

            foreach (var address in new[]
            {
                null, "", "a.openai.azure.com", "http://a.openai.azure.com", "https://example.com", "https://a.openai.azure.com.example.com", "https://openai.azure.com.evil",
                "https://a.openai.azure.com@example.com", "https://a.openai.azure.com:444", "https://user@a.openai.azure.com", "https://example.com/.openai.azure.com"
            }) Assert.IsNull(Azure(address).GetRequestUrl(), address);
        }

        [TestMethod]
        public void CustomProvider_AcceptsAnyHttpsBaseAddress()
        {
            const string Gemini = "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions";
            foreach (var address in new[] { AiSettings.GeminiEndpoint, AiSettings.GeminiEndpoint.TrimEnd('/'), " " + Gemini + " " })
                Assert.AreEqual(Gemini, Custom(address).GetRequestUrl().ToString());
            Assert.AreEqual("https://ai.example.com:8443/v1/chat/completions", Custom("https://ai.example.com:8443/v1").GetRequestUrl().ToString());

            foreach (var address in new[] { null, "", "example.com/v1", "http://example.com/v1", "https://user:pass@example.com/v1", "https://example.com/v1?key=abc", "https://example.com/v1#x" })
                Assert.IsNull(Custom(address).GetRequestUrl(), address);

            StringAssert.Contains(AiSettingsInput.Complete(Custom("http://example.com"), Key, null), "base address");
            var withoutModel = Custom(AiSettings.GeminiEndpoint);
            withoutModel.Model = null;
            StringAssert.Contains(AiSettingsInput.Complete(withoutModel, Key, null), "model name");
        }

        [TestMethod]
        public void CustomProvider_IsSavedWithItsEncryptedKeyAndKeepsItForThatAddressOnly()
        {
            var settings = Custom(AiSettings.GeminiEndpoint);
            Assert.IsNull(AiSettingsInput.Complete(settings, Key, null));
            new SettingsStore().Save(new PluginSettings { Ai = settings });

            Assert.IsFalse(File.ReadAllText(Directory.GetFiles(Paths.SettingsPath, "*", SearchOption.AllDirectories).Single()).Contains("SECRET"));
            var loaded = new SettingsStore().Load().Ai;
            Assert.AreEqual(AiProvider.Custom, loaded.Provider);
            Assert.AreEqual(Key, SecretProtector.Unprotect(loaded.ProtectedKey));
            StringAssert.Contains(AiSettingsInput.Complete(Custom("https://example.com/v1"), "", loaded), "enter the API key");
        }

        [TestMethod]
        public void SavedKey_IsKeptOnlyForTheSameAddress()
        {
            var saved = Azure("https://contoso.openai.azure.com");
            Assert.IsNull(AiSettingsInput.Complete(saved, Key, null));

            var same = Azure("https://contoso.openai.azure.com/openai/v1");
            same.Model = "other-model";
            Assert.IsNull(AiSettingsInput.Complete(same, "", saved));
            Assert.AreEqual(saved.ProtectedKey, same.ProtectedKey);

            var other = Azure("https://fabrikam.openai.azure.com");
            StringAssert.Contains(AiSettingsInput.Complete(other, "", saved), "enter the API key");
            Assert.IsNull(other.ProtectedKey);

            var openAi = new AiSettings { Provider = AiProvider.OpenAi, Model = "m" };
            StringAssert.Contains(AiSettingsInput.Complete(openAi, "", saved), "enter the API key");
        }

        [TestMethod]
        public void IncompleteSettings_AreExplained()
        {
            StringAssert.Contains(AiSettingsInput.Complete(Azure("https://example.com"), Key, null), "address");
            StringAssert.Contains(AiSettingsInput.Complete(new AiSettings { Endpoint = "https://a.openai.azure.com" }, Key, null), "deployment");
            StringAssert.Contains(AiSettingsInput.Complete(new AiSettings { Provider = AiProvider.OpenAi }, Key, null), "model");
            StringAssert.Contains(AiSettingsInput.Complete(Azure("https://a.openai.azure.com"), "two words", null), "not allowed");
            Assert.IsNull(AiSettingsInput.Complete(new AiSettings(), "", Azure("https://a.openai.azure.com")));
        }

        private static AiSettings Custom(string address) => new AiSettings { Provider = AiProvider.Custom, Endpoint = address, Model = "my-model" };

        private static AiSettings Azure(string address) => new AiSettings { Endpoint = address, Model = "my-model" };
    }
}
