using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Model;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;

namespace DataverseAgentReadiness.Collectors.Dataverse
{
    /// <summary>
    /// Reads the organization record and table metadata (one <c>RetrieveEntityRequest</c> per table).
    /// </summary>
    public sealed class DataverseMetadataCollector : IMetadataCollector
    {
        private readonly IOrganizationService service;

        /// <summary>Creates the collector.</summary>
        public DataverseMetadataCollector(IOrganizationService service)
        {
            this.service = service ?? throw new ArgumentNullException(nameof(service));
        }

        /// <inheritdoc />
        public EnvironmentInfo GetEnvironment()
        {
            // Columns: https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/organization
            var query = new QueryExpression("organization") { ColumnSet = new ColumnSet("name", "languagecode"), TopCount = 1 };
            var organization = service.RetrieveMultiple(query).Entities.FirstOrDefault()
                ?? throw new InvalidOperationException("The organization record could not be read.");

            return new EnvironmentInfo
            {
                OrganizationName = organization.GetAttributeValue<string>("name"),
                BaseLanguageCode = organization.GetAttributeValue<int>("languagecode")
            };
        }

        /// <inheritdoc />
        public TableInfo GetTable(Guid metadataId, int baseLanguageCode)
        {
            var response = (RetrieveEntityResponse)service.Execute(new RetrieveEntityRequest
            {
                MetadataId = metadataId,
                EntityFilters = EntityFilters.Entity | EntityFilters.Attributes,
                RetrieveAsIfPublished = false
            });

            return MetadataMapper.MapTable(response.EntityMetadata, baseLanguageCode);
        }

        /// <inheritdoc />
        /// <remarks>Source: https://learn.microsoft.com/dotnet/api/microsoft.xrm.sdk.messages.retrieveallentitiesrequest</remarks>
        public ISet<Guid> GetAllTableIds()
        {
            var response = (RetrieveAllEntitiesResponse)service.Execute(new RetrieveAllEntitiesRequest
            {
                EntityFilters = EntityFilters.Entity,
                RetrieveAsIfPublished = true
            });

            return new HashSet<Guid>(response.EntityMetadata.Where(e => e.MetadataId.HasValue).Select(e => e.MetadataId.Value));
        }
    }
}
