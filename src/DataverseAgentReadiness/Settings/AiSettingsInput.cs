using System.Linq;

namespace DataverseAgentReadiness.Settings
{
    /// <summary>Checks the AI settings typed by the user and encrypts the key.</summary>
    public static class AiSettingsInput
    {
        /// <summary>Returns what is wrong, or null. On success, <paramref name="edited"/> holds the encrypted key.</summary>
        /// <param name="edited">Typed values, without key. Settings without any value are valid: AI is then not set up.</param>
        /// <param name="typedKey">Key typed by the user; empty to keep the saved one.</param>
        /// <param name="saved">Settings saved before; may be null.</param>
        public static string Complete(AiSettings edited, string typedKey, AiSettings saved)
        {
            var key = typedKey?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(edited.Model) && string.IsNullOrWhiteSpace(edited.Endpoint) && key.Length == 0) return null;

            var url = edited.GetRequestUrl();
            if (url == null)
            {
                return edited.Provider == AiProvider.Custom
                    ? "AI: enter the base address of the provider. It must start with https:// and have no key or parameter in it."
                    : "AI: enter the address of your Azure OpenAI resource, e.g. https://my-resource.openai.azure.com";
            }
            if (string.IsNullOrWhiteSpace(edited.Model)) return edited.Provider == AiProvider.AzureOpenAi ? "AI: enter the deployment name." : "AI: enter the model name.";
            if (key.Any(c => c <= ' ' || c > '~')) return "AI: the API key contains a space or a character that is not allowed.";

            // A saved key belongs to one address: it is never sent to another one.
            if (key.Length == 0 && (string.IsNullOrEmpty(saved?.ProtectedKey) || saved.GetRequestUrl() != url))
                return "AI: enter the API key of this provider and address.";

            edited.ProtectedKey = key.Length > 0 ? SecretProtector.Protect(key) : saved.ProtectedKey;
            return null;
        }
    }
}
