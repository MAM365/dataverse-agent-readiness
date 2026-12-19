using System;
using System.Linq;
using DataverseAgentReadiness.Model;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace DataverseAgentReadiness.Collectors.Dataverse
{
    /// <summary>
    /// Checks whether Dataverse search is enabled for the organization and, if so, calls the <c>searchstatus</c>
    /// Web API function. The same message sent through <see cref="IOrganizationService"/> is documented too, but a real
    /// environment answered it with the fault "Expected non-empty Guid." while the Web API returned the status.
    /// Source: https://learn.microsoft.com/power-apps/developer/data-platform/search/statistics-status
    /// </summary>
    public sealed class DataverseSearchStatusCollector : ISearchStatusCollector
    {
        private readonly IOrganizationService service;
        private readonly IWebApiClient webApi;

        /// <summary>Creates the collector.</summary>
        public DataverseSearchStatusCollector(IOrganizationService service, IWebApiClient webApi)
        {
            this.service = service ?? throw new ArgumentNullException(nameof(service));
            this.webApi = webApi ?? throw new ArgumentNullException(nameof(webApi));
        }

        /// <inheritdoc />
        public SearchStatusInfo GetSearchStatus()
        {
            if (IsSearchDisabled())
                return new SearchStatusInfo { Status = SearchProvisioningStatus.NotProvisioned };

            return SearchStatusParser.ParseWebApiResponse(webApi.Get(DataverseConstants.SearchStatusMessage));
        }

        private bool IsSearchDisabled()
        {
            var query = new QueryExpression("organization")
            {
                ColumnSet = new ColumnSet(DataverseConstants.SearchEnabledColumn),
                TopCount = 1
            };

            return service.RetrieveMultiple(query).Entities.FirstOrDefault()?
                .GetAttributeValue<bool?>(DataverseConstants.SearchEnabledColumn) == false;
        }
    }
}
