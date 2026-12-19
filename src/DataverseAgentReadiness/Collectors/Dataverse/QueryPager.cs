using System.Collections.Generic;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace DataverseAgentReadiness.Collectors.Dataverse
{
    /// <summary>Retrieves every page of a <see cref="QueryExpression"/>.</summary>
    internal static class QueryPager
    {
        private const int PageSize = 5000;

        /// <summary>Returns all records matching the query.</summary>
        public static List<Entity> RetrieveAll(IOrganizationService service, QueryExpression query)
        {
            var records = new List<Entity>();
            query.PageInfo = new PagingInfo { Count = PageSize, PageNumber = 1 };

            while (true)
            {
                var page = service.RetrieveMultiple(query);
                records.AddRange(page.Entities);
                if (!page.MoreRecords) return records;

                query.PageInfo.PageNumber++;
                query.PageInfo.PagingCookie = page.PagingCookie;
            }
        }
    }
}
