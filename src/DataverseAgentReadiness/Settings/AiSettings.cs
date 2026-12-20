using System;

namespace DataverseAgentReadiness.Settings
{
    /// <summary>Supported AI providers.</summary>
    public enum AiProvider
    {
        /// <summary>Azure OpenAI resource of the user.</summary>
        AzureOpenAi = 0,
        /// <summary>OpenAI API.</summary>
        OpenAi,
        /// <summary>Any provider with an OpenAI-compatible Chat Completions API, at the address given by the user.</summary>
        Custom
    }

    /// <summary>AI provider settings. The key is only held encrypted.</summary>
    public sealed class AiSettings
    {
        /// <summary>Default of <see cref="MaxTokens"/>.</summary>
        public const int DefaultMaxTokens = 8000;

        /// <summary>Lowest accepted <see cref="MaxTokens"/>.</summary>
        public const int LowestMaxTokens = 500;

        /// <summary>Highest accepted <see cref="MaxTokens"/>.</summary>
        public const int HighestMaxTokens = 100000;

        /// <summary>Base address of the Gemini API. Source: https://ai.google.dev/gemini-api/docs/openai</summary>
        public const string GeminiEndpoint = "https://generativelanguage.googleapis.com/v1beta/openai/";

        private const string CompletionsPath = "/chat/completions";
        private const string OpenAiUrl = "https://api.openai.com/v1/chat/completions";

        // Hosts documented by Microsoft: https://learn.microsoft.com/azure/foundry/openai/api-version-lifecycle
        private static readonly string[] AzureHostSuffixes = { ".openai.azure.com", ".services.ai.azure.com" };

        /// <summary>Provider.</summary>
        public AiProvider Provider { get; set; }

        /// <summary>Address of the Azure OpenAI resource, or base address of a custom provider; not used for OpenAI.</summary>
        public string Endpoint { get; set; }

        /// <summary>Deployment name (Azure OpenAI) or model name (other providers). Never filled in by the tool: model names change often.</summary>
        public string Model { get; set; }

        /// <summary>Highest number of tokens of one answer, including the reasoning of the model.</summary>
        public int MaxTokens { get; set; } = DefaultMaxTokens;

        /// <summary>Key encrypted for the current Windows user, see <see cref="SecretProtector"/>.</summary>
        public string ProtectedKey { get; set; }

        /// <summary>Returns the address that receives the requests; null when <see cref="Endpoint"/> is not an accepted address.</summary>
        public Uri GetRequestUrl()
        {
            if (Provider == AiProvider.OpenAi) return new Uri(OpenAiUrl);
            if (!Uri.TryCreate(Endpoint?.Trim(), UriKind.Absolute, out var uri)) return null;

            // The key and the metadata are always encrypted in transit.
            if (uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length > 0) return null;
            if (Provider == AiProvider.Custom) return GetCustomUrl(uri);

            var isAccepted = uri.IsDefaultPort && Array.Exists(AzureHostSuffixes, s => uri.Host.EndsWith(s, StringComparison.OrdinalIgnoreCase));
            return isAccepted ? new Uri("https://" + uri.Host + "/openai/v1/chat/completions") : null;
        }

        private static Uri GetCustomUrl(Uri uri)
        {
            if (uri.Query.Length > 0 || uri.Fragment.Length > 0) return null;

            var address = uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
            return new Uri(address.EndsWith(CompletionsPath, StringComparison.OrdinalIgnoreCase) ? address : address + CompletionsPath);
        }
    }
}
