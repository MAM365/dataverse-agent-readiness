using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using DataverseAgentReadiness.Fix;

namespace DataverseAgentReadiness.Ai
{
    /// <summary>Suggestions and errors of a generation.</summary>
    public sealed class GenerationResult
    {
        /// <summary>Suggested descriptions.</summary>
        public IDictionary<FixItem, string> Suggestions { get; } = new Dictionary<FixItem, string>();

        /// <summary>What failed, with the table. Safe to show and log.</summary>
        public IList<string> Errors { get; } = new List<string>();

        /// <summary>True when the user cancelled; the suggestions received before are kept.</summary>
        public bool WasCancelled { get; set; }
    }

    /// <summary>Sends the requests one by one. A failed table does not stop the others. Writes nothing to Dataverse.</summary>
    public sealed class DescriptionGenerator
    {
        private readonly IChatClient client;

        /// <summary>Creates the generator.</summary>
        public DescriptionGenerator(IChatClient client)
        {
            this.client = client ?? throw new ArgumentNullException(nameof(client));
        }

        /// <summary>Sends the requests and returns the suggestions.</summary>
        /// <param name="requests">Requests of <see cref="PromptBuilder"/>.</param>
        /// <param name="reportProgress">Called before each request with a message; may be null.</param>
        /// <param name="isCancellationRequested">Polled before and during each request; may be null.</param>
        public GenerationResult Generate(IList<DescriptionRequest> requests, Action<string> reportProgress, Func<bool> isCancellationRequested)
        {
            var result = new GenerationResult();
            var isCancelled = isCancellationRequested ?? (() => false);
            for (var i = 0; i < requests.Count; i++)
            {
                var request = requests[i];
                reportProgress?.Invoke("Generating descriptions, request " + (i + 1) + " of " + requests.Count + " (" + request.TableLogicalName + ")...");
                try
                {
                    var suggestions = SendWithRetry(request, isCancelled);
                    foreach (var suggestion in suggestions) result.Suggestions[suggestion.Key] = suggestion.Value;
                    if (suggestions.Count < request.Items.Count)
                        result.Errors.Add(request.TableLogicalName + ": the answer has no description for " + (request.Items.Count - suggestions.Count) + " of " + request.Items.Count + " items.");
                }
                catch (OperationCanceledException)
                {
                    result.WasCancelled = true;
                    return result;
                }
                catch (AiException ex)
                {
                    result.Errors.Add(request.TableLogicalName + ": " + ex.Message);
                    if (!ex.IsFatal) continue;

                    if (i + 1 < requests.Count) result.Errors.Add("Requests not sent: " + (requests.Count - i - 1) + ".");
                    return result;
                }
            }

            return result;
        }

        /// <summary>Sends a request, and once more when the answer is unusable or incomplete.</summary>
        private IDictionary<FixItem, string> SendWithRetry(DescriptionRequest request, Func<bool> isCancelled)
        {
            IDictionary<FixItem, string> first = new Dictionary<FixItem, string>();
            try
            {
                first = Send(request, isCancelled);
                if (first.Count == request.Items.Count) return first;
            }
            catch (AiException ex) when (ex.CanRetry)
            {
                Wait(ex.RetryDelay, isCancelled);
            }

            try
            {
                var second = Send(request, isCancelled);
                foreach (var suggestion in first.Where(s => !second.ContainsKey(s.Key))) second.Add(suggestion);
                return second;
            }
            catch (AiException) when (first.Count > 0)
            {
                return first;
            }
        }

        private IDictionary<FixItem, string> Send(DescriptionRequest request, Func<bool> isCancelled)
        {
            if (isCancelled()) throw new OperationCanceledException();
            return ResponseParser.Parse(client.Send(request.Body, isCancelled), request);
        }

        private static void Wait(TimeSpan delay, Func<bool> isCancelled)
        {
            var stopwatch = Stopwatch.StartNew();
            while (stopwatch.Elapsed < delay)
            {
                if (isCancelled()) throw new OperationCanceledException();
                Thread.Sleep(100);
            }
        }
    }
}
