using System;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using DataverseAgentReadiness.Settings;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DataverseAgentReadiness.Ai
{
    /// <summary>Sends one request to the AI provider and returns the answer.</summary>
    public interface IChatClient
    {
        /// <summary>Sends a request body and returns the response body.</summary>
        /// <param name="body">JSON body.</param>
        /// <param name="isCancellationRequested">Polled while waiting.</param>
        /// <exception cref="AiException">The call failed.</exception>
        /// <exception cref="OperationCanceledException">The user cancelled.</exception>
        string Send(string body, Func<bool> isCancellationRequested);
    }

    /// <summary>Calls the Chat Completions API of Azure OpenAI or OpenAI. Error messages never contain the key.</summary>
    public sealed class ChatClient : IChatClient, IDisposable
    {
        private const int TimeoutSeconds = 180;
        private const int DefaultRetryDelaySeconds = 5;
        private const int MaxRetryDelaySeconds = 60;
        private const int MaxErrorLength = 300;

        private readonly HttpClient http;
        private readonly Uri url;
        private readonly AiProvider provider;
        private readonly string key;

        /// <summary>Creates the client.</summary>
        /// <param name="settings">Settings with an accepted address.</param>
        /// <param name="key">API key in clear text, kept in memory only.</param>
        /// <param name="handler">Replaces the network in tests; null otherwise.</param>
        public ChatClient(AiSettings settings, string key, HttpMessageHandler handler = null)
        {
            if (string.IsNullOrEmpty(key)) throw new ArgumentException("The key is missing.", nameof(key));

            url = settings.GetRequestUrl() ?? throw new ArgumentException("The address of the provider is not valid.", nameof(settings));
            provider = settings.Provider;
            this.key = key;

            // No redirection: the key would be sent to another address.
            http = new HttpClient(handler ?? new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
            {
                Timeout = TimeSpan.FromSeconds(TimeoutSeconds), MaxResponseContentBufferSize = 10 * 1024 * 1024
            };
        }

        /// <inheritdoc />
        public string Send(string body, Func<bool> isCancellationRequested)
        {
            using (var cancellation = new CancellationTokenSource())
            using (var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(body, Encoding.UTF8, "application/json") })
            {
                if (provider == AiProvider.OpenAi) request.Headers.Add("Authorization", "Bearer " + key);
                else request.Headers.Add("api-key", key);

                try
                {
                    var task = http.SendAsync(request, cancellation.Token);
                    while (Task.WaitAny(new Task[] { task }, 200) < 0)
                        if (isCancellationRequested != null && isCancellationRequested()) cancellation.Cancel();

                    using (var response = task.GetAwaiter().GetResult())
                    {
                        var content = response.Content == null ? string.Empty : response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                        return response.IsSuccessStatusCode ? content : throw CreateError(response, content);
                    }
                }
                catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
                {
                    throw new AiException("The provider did not answer within " + TimeoutSeconds + " seconds.");
                }
                catch (HttpRequestException ex)
                {
                    throw new AiException("The provider cannot be reached: " + Clean(ex.GetBaseException().Message)) { IsFatal = true };
                }
            }
        }

        /// <summary>Releases the connection.</summary>
        public void Dispose() => http.Dispose();

        private AiException CreateError(HttpResponseMessage response, string content)
        {
            var status = (int)response.StatusCode;
            var suffix = " (HTTP " + status + ")";
            switch (status)
            {
                // The answer is not shown: providers may repeat a part of the key in it.
                case 401:
                case 403: return new AiException("The provider refused the API key or your access" + suffix + ". Check them in Settings, tab AI.") { IsFatal = true };
                case 404: return new AiException("The model or deployment was not found" + suffix + ". Check its name and the address in Settings, tab AI.") { IsFatal = true };
            }

            var detail = GetErrorMessage(content);
            return new AiException("The provider returned an error" + suffix + (detail.Length == 0 ? "." : ": " + detail))
            {
                IsFatal = status == 429 || status < 400, CanRetry = status == 429 || status >= 500, RetryDelay = GetRetryDelay(response)
            };
        }

        private static TimeSpan GetRetryDelay(HttpResponseMessage response)
        {
            var header = response.Headers.RetryAfter;
            var seconds = header?.Delta?.TotalSeconds ?? (header?.Date - DateTimeOffset.UtcNow)?.TotalSeconds ?? DefaultRetryDelaySeconds;
            return TimeSpan.FromSeconds(Math.Max(0, Math.Min(MaxRetryDelaySeconds, seconds)));
        }

        private string GetErrorMessage(string content)
        {
            try
            {
                return Clean((string)(JObject.Parse(content)["error"] as JObject)?["message"]);
            }
            catch (Exception ex) when (ex is JsonException || ex is ArgumentException)
            {
                return string.Empty;
            }
        }

        private string Clean(string message)
        {
            var text = (message ?? string.Empty).Replace(key, "(hidden)");
            text = Regex.Replace(text, @"\bsk-[\w*-]+", "(hidden)");
            text = new string(Regex.Replace(text, @"\s+", " ").Where(c => !char.IsControl(c)).ToArray()).Trim();
            return text.Length > MaxErrorLength ? text.Substring(0, MaxErrorLength) + "..." : text;
        }
    }
}
