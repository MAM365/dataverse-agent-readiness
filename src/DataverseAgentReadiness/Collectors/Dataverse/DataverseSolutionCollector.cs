using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Model;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using SolutionInfo = DataverseAgentReadiness.Model.SolutionInfo;

namespace DataverseAgentReadiness.Collectors.Dataverse
{
    /// <summary>
    /// Reads <c>solution</c> and <c>solutioncomponent</c>.
    /// Columns: https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/solution
    /// and https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/solutioncomponent
    /// </summary>
    public sealed class DataverseSolutionCollector : ISolutionCollector
    {
        private readonly IOrganizationService service;

        /// <summary>Creates the collector.</summary>
        public DataverseSolutionCollector(IOrganizationService service)
        {
            this.service = service ?? throw new ArgumentNullException(nameof(service));
        }

        /// <inheritdoc />
        public IList<SolutionInfo> GetSolutions()
        {
            var query = new QueryExpression("solution")
            {
                ColumnSet = new ColumnSet("solutionid", "uniquename", "friendlyname", "ismanaged", "version")
            };
            query.Criteria.AddCondition("isvisible", ConditionOperator.Equal, true);
            query.AddOrder("friendlyname", OrderType.Ascending);

            return QueryPager.RetrieveAll(service, query)
                .Select(e => new SolutionInfo
                {
                    Id = e.Id,
                    UniqueName = e.GetAttributeValue<string>("uniquename"),
                    FriendlyName = e.GetAttributeValue<string>("friendlyname"),
                    IsManaged = e.GetAttributeValue<bool>("ismanaged"),
                    Version = e.GetAttributeValue<string>("version")
                })
                .ToList();
        }

        /// <inheritdoc />
        public IDictionary<Guid, ISet<Guid>> GetTableIdsBySolution(IEnumerable<Guid> solutionIds)
        {
            var ids = solutionIds?.Distinct().Cast<object>().ToArray() ?? new object[0];
            var result = new Dictionary<Guid, ISet<Guid>>();
            if (ids.Length == 0) return result;

            var query = new QueryExpression("solutioncomponent") { ColumnSet = new ColumnSet("objectid", "solutionid") };
            query.Criteria.AddCondition("componenttype", ConditionOperator.Equal, DataverseConstants.ComponentTypeEntity);
            query.Criteria.AddCondition("solutionid", ConditionOperator.In, ids);

            foreach (var component in QueryPager.RetrieveAll(service, query))
            {
                var solutionId = component.GetAttributeValue<EntityReference>("solutionid").Id;
                if (!result.TryGetValue(solutionId, out var tableIds)) result[solutionId] = tableIds = new HashSet<Guid>();
                tableIds.Add(component.GetAttributeValue<Guid>("objectid"));
            }

            return result;
        }
    }
}
