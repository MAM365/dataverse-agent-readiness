using System;
using System.Net.Http;
using Microsoft.Xrm.Tooling.Connector;

namespace DataverseAgentReadiness.Collectors.Dataverse
{
    /// <summary>
    /// Calls the Web API with the sign-in of the XrmToolBox connection.
    /// Source: https://learn.microsoft.com/dotnet/api/microsoft.xrm.tooling.connector.crmserviceclient.executecrmwebrequest
    /// </summary>
    public sealed class CrmServiceClientWebApi : IWebApiClient
    {
        private readonly CrmServiceClient client;

        /// <summary>Creates the client.</summary>
        /// <param name="client">Connected client; null when the connection has none, in which case requests fail with a clear message.</param>
        public CrmServiceClientWebApi(CrmServiceClient client)
        {
            this.client = client;
        }

        /// <inheritdoc />
        public string Get(string relativePath)
        {
            if (client == null)
                throw new InvalidOperationException("This connection does not give access to the Dataverse Web API.");

            using (var response = client.ExecuteCrmWebRequest(HttpMethod.Get, relativePath, null, null))
            {
                var body = response.Content == null ? string.Empty : response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                if (!response.IsSuccessStatusCode)
                    throw new InvalidOperationException("Web API request \"" + relativePath + "\" failed (" + (int)response.StatusCode + "): " + body);

                return body;
            }
        }
    }
}
