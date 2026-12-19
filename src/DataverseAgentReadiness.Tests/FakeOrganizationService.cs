using System;
using System.Collections.Generic;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace DataverseAgentReadiness.Tests
{
    /// <summary>
    /// Read-only fake: answers queries and messages with the given functions, and fails on any write.
    /// </summary>
    internal sealed class FakeOrganizationService : IOrganizationService
    {
        public Func<QueryExpression, IEnumerable<Entity>> OnQuery { get; set; }

        public Func<OrganizationRequest, OrganizationResponse> OnExecute { get; set; }

        public EntityCollection RetrieveMultiple(QueryBase query) => new EntityCollection(new List<Entity>(OnQuery((QueryExpression)query)));

        public OrganizationResponse Execute(OrganizationRequest request) => OnExecute(request);

        public Entity Retrieve(string entityName, Guid id, ColumnSet columnSet) => throw new NotSupportedException();

        public Guid Create(Entity entity) => throw new NotSupportedException();

        public void Update(Entity entity) => throw new NotSupportedException();

        public void Delete(string entityName, Guid id) => throw new NotSupportedException();

        public void Associate(string entityName, Guid entityId, Relationship relationship, EntityReferenceCollection relatedEntities) => throw new NotSupportedException();

        public void Disassociate(string entityName, Guid entityId, Relationship relationship, EntityReferenceCollection relatedEntities) => throw new NotSupportedException();
    }
}
