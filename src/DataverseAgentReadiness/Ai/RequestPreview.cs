using System;
using System.Collections.Generic;
using System.Text;
using DataverseAgentReadiness.Settings;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DataverseAgentReadiness.Ai
{
    /// <summary>Shows the requests in a readable way. Written from the bodies that are sent, so nothing can be left out. Pure.</summary>
    public static class RequestPreview
    {
        /// <summary>Returns the text of all requests. The key is never part of it.</summary>
        public static string Format(IList<DescriptionRequest> requests, AiSettings settings)
        {
            var text = new StringBuilder();
            text.Append("Sent to: ").Append(settings.GetRequestUrl()).Append('\n');
            text.Append("Key: sent in the ").Append(settings.Provider == AiProvider.AzureOpenAi ? "api-key" : "Authorization").Append(" header, not shown\n");
            for (var i = 0; i < requests.Count; i++)
            {
                text.Append("\n===== Request ").Append(i + 1).Append(" of ").Append(requests.Count).Append(": ").Append(requests[i].TableLogicalName).Append(" =====\n");
                foreach (var property in JObject.Parse(requests[i].Body).Properties())
                {
                    if (property.Name == "messages")
                    {
                        foreach (var message in property.Value)
                            text.Append("--- ").Append(message["role"]).Append(" message ---\n").Append(message["content"]).Append("\n--- end ---\n");
                    }
                    else
                    {
                        text.Append(property.Name).Append(": ").Append(property.Value.ToString(Formatting.Indented)).Append('\n');
                    }
                }
            }

            return text.ToString().Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
        }
    }
}
