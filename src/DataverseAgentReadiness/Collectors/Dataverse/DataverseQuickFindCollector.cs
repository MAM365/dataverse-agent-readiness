using System;
using System.Linq;
using DataverseAgentReadiness.Model;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace DataverseAgentReadiness.Collectors.Dataverse
{
    /// <summary>
    /// Reads the Quick Find view (<c>savedquery</c>, <c>querytype</c> = 4) and parses it.
    /// Columns: https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/savedquery
    /// </summary>
    public sealed class DataverseQuickFindCollector : IQuickFindCollector
    {
        private readonly IOrganizationService service;

        /// <summary>Creates the collector.</summary>
        public DataverseQuickFindCollector(IOrganizationService service)
        {
            this.service = service ?? throw new ArgumentNullException(nameof(service));
        }

        /// <inheritdoc />
        public QuickFindInfo GetQuickFind(string tableLogicalName)
        {
            var query = new QueryExpression("savedquery")
            {
                ColumnSet = new ColumnSet("name", "fetchxml", "layoutxml", "isdefault")
            };
            query.Criteria.AddCondition("returnedtypecode", ConditionOperator.Equal, tableLogicalName);
            query.Criteria.AddCondition("querytype", ConditionOperator.Equal, DataverseConstants.QueryTypeQuickFind);

            var view = service.RetrieveMultiple(query).Entities
                .OrderByDescending(v => v.GetAttributeValue<bool>("isdefault"))
                .FirstOrDefault();

            if (view == null) return new QuickFindInfo { Exists = false };

            return QuickFindViewParser.Parse(
                view.GetAttributeValue<string>("name"),
                view.GetAttributeValue<string>("fetchxml"),
                view.GetAttributeValue<string>("layoutxml"));
        }
    }
}
