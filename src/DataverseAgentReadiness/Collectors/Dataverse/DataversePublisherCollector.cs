using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Model;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace DataverseAgentReadiness.Collectors.Dataverse
{
    /// <summary>
    /// Reads <c>publisher</c>.
    /// Columns: https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/publisher
    /// </summary>
    public sealed class DataversePublisherCollector : IPublisherCollector
    {
        private readonly IOrganizationService service;

        /// <summary>Creates the collector.</summary>
        public DataversePublisherCollector(IOrganizationService service)
        {
            this.service = service ?? throw new ArgumentNullException(nameof(service));
        }

        /// <inheritdoc />
        public IList<PublisherInfo> GetPublishers()
        {
            var query = new QueryExpression("publisher")
            {
                ColumnSet = new ColumnSet("uniquename", "friendlyname", "customizationprefix")
            };

            return QueryPager.RetrieveAll(service, query)
                .Select(e => new PublisherInfo
                {
                    UniqueName = e.GetAttributeValue<string>("uniquename"),
                    FriendlyName = e.GetAttributeValue<string>("friendlyname"),
                    Prefix = e.GetAttributeValue<string>("customizationprefix")
                })
                .ToList();
        }
    }
}
