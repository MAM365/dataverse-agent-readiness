using System;
using DataverseAgentReadiness.Model;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DataverseAgentReadiness.Collectors
{
    /// <summary>
    /// Parses the result of the <c>searchstatus</c> Web API function. Pure.
    /// Format: https://learn.microsoft.com/power-apps/developer/data-platform/search/statistics-status
    /// </summary>
    public static class SearchStatusParser
    {
        /// <summary>Parses the body of the Web API response, whose <c>response</c> property is itself JSON text.</summary>
        /// <param name="body">Response body, e.g. <c>{"@odata.context":"...","response":"{\"value\":{...}}"}</c>.</param>
        /// <exception cref="FormatException">The text is not the documented JSON.</exception>
        public static SearchStatusInfo ParseWebApiResponse(string body)
        {
            var response = ParseObject(body)[DataverseConstants.SearchStatusResponseKey];
            if (response == null || response.Type != JTokenType.String)
                throw new FormatException("The searchstatus response has no \"" + DataverseConstants.SearchStatusResponseKey + "\" text.");

            return Parse((string)response);
        }

        /// <summary>Parses the JSON text held by the <c>response</c> property.</summary>
        /// <param name="json">JSON text, e.g. <c>{"value":{"status":"provisioned","entitystatusresults":[...]}}</c>.</param>
        /// <exception cref="FormatException">The text is not the documented JSON.</exception>
        public static SearchStatusInfo Parse(string json)
        {
            var value = ParseObject(json)["value"] as JObject;
            if (value == null)
                throw new FormatException("The searchstatus response has no \"value\" object.");

            var rawStatus = (string)value["status"];
            var result = new SearchStatusInfo
            {
                RawStatus = rawStatus,
                Status = MapStatus(rawStatus)
            };

            var tables = value["entitystatusresults"] as JArray;
            if (tables == null) return result;

            foreach (var item in tables)
            {
                var logicalName = (string)item["entitylogicalname"];
                if (string.IsNullOrEmpty(logicalName)) continue;

                var table = new SearchTableStatus
                {
                    LogicalName = logicalName,
                    EntityStatus = (string)item["entitystatus"]
                };

                var fields = item["searchableindexedfieldinfomap"] as JObject;
                if (fields != null)
                {
                    foreach (var field in fields.Properties())
                        table.IndexedColumns.Add(field.Name);
                }

                result.Tables[logicalName] = table;
            }

            return result;
        }

        private static JObject ParseObject(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new FormatException("The searchstatus response is empty.");

            try
            {
                return JObject.Parse(json);
            }
            catch (JsonReaderException ex)
            {
                throw new FormatException("The searchstatus response is not valid JSON: " + ex.Message, ex);
            }
        }

        private static SearchProvisioningStatus MapStatus(string status)
        {
            switch ((status ?? string.Empty).ToLowerInvariant())
            {
                case "notprovisioned": return SearchProvisioningStatus.NotProvisioned;
                case "provisioninginprogress": return SearchProvisioningStatus.ProvisioningInProgress;
                case "provisioned": return SearchProvisioningStatus.Provisioned;
                default: return SearchProvisioningStatus.Unknown;
            }
        }
    }
}
