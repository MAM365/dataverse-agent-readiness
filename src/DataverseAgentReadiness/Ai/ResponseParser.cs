using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DataverseAgentReadiness.Fix;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DataverseAgentReadiness.Ai
{
    /// <summary>Reads the answer of the provider. Only descriptions of requested items are kept. Pure.</summary>
    public static class ResponseParser
    {
        /// <summary>Returns the suggestions by item. Items without a usable suggestion are missing from the result.</summary>
        /// <exception cref="AiException">The answer was refused, cut or is not the expected JSON.</exception>
        public static IDictionary<FixItem, string> Parse(string response, DescriptionRequest request)
        {
            try
            {
                var choice = JObject.Parse(response)["choices"]?.FirstOrDefault();
                var message = choice?["message"];
                if (!string.IsNullOrEmpty((string)message?["refusal"])) throw new AiException("The model refused to answer.");

                switch ((string)choice?["finish_reason"])
                {
                    case "length":
                        throw new AiException("The answer was cut because it reached the maximum number of tokens. Raise it in Settings, tab AI, or select fewer items.");
                    case "content_filter":
                        throw new AiException("The content filter of the provider blocked the answer.");
                }

                return ReadDescriptions(JObject.Parse((string)message?["content"] ?? string.Empty), request);
            }
            catch (Exception ex) when (ex is JsonException || ex is InvalidOperationException || ex is ArgumentException)
            {
                throw new AiException("The answer is not in the expected format.") { CanRetry = true };
            }
        }

        private static IDictionary<FixItem, string> ReadDescriptions(JObject answer, DescriptionRequest request)
        {
            var result = new Dictionary<FixItem, string>();
            var columns = (answer["columns"] as JArray ?? new JArray()).OfType<JObject>().ToList();
            foreach (var item in request.Items)
            {
                var source = item.Column == null
                    ? answer["table"] as JObject
                    : columns.FirstOrDefault(c => string.Equals((string)c["logicalName"], item.Column.LogicalName, StringComparison.OrdinalIgnoreCase));
                var text = Regex.Replace((string)source?["description"] ?? string.Empty, @"\s+", " ").Trim();
                if (text.Length > 0) result[item] = text;
            }

            return result;
        }
    }
}
