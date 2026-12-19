namespace DataverseAgentReadiness.Collectors
{
    /// <summary>
    /// Dataverse codes used by the collectors, each checked against Microsoft Learn.
    /// </summary>
    public static class DataverseConstants
    {
        /// <summary>
        /// <c>solutioncomponent.componenttype</c> value for a table ("Entity").
        /// Source: https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/solutioncomponent
        /// </summary>
        public const int ComponentTypeEntity = 1;

        /// <summary>
        /// <c>savedquery.querytype</c> value for the Quick Find view (one per table).
        /// Source: https://learn.microsoft.com/power-apps/developer/model-driven-apps/customize-entity-views
        /// </summary>
        public const int QueryTypeQuickFind = 4;

        /// <summary>
        /// Web API function returning the Dataverse search status (no parameters, JSON string in <c>response</c>).
        /// Source: https://learn.microsoft.com/power-apps/developer/data-platform/search/statistics-status
        /// </summary>
        public const string SearchStatusMessage = "searchstatus";

        /// <summary>Response property of <see cref="SearchStatusMessage"/> holding the JSON text.</summary>
        public const string SearchStatusResponseKey = "response";

        /// <summary>
        /// Yes/no column of <c>organization</c> telling whether Dataverse search is enabled.
        /// Source: https://learn.microsoft.com/power-apps/developer/data-platform/search/overview
        /// </summary>
        public const string SearchEnabledColumn = "isexternalsearchindexenabled";
    }
}
