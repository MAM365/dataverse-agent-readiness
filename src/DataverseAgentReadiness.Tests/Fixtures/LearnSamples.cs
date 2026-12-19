namespace DataverseAgentReadiness.Tests.Fixtures
{
    /// <summary>
    /// Samples copied from Microsoft Learn. To be completed with exports from a real environment.
    /// </summary>
    internal static class LearnSamples
    {
        /// <summary>Quick Find filter from https://learn.microsoft.com/power-apps/developer/data-platform/quick-find</summary>
        public const string AccountQuickFindFetchXml = @"<fetch>
  <entity name='account'>
    <attribute name='name' />
    <filter type='or' isquickfindfields='1'>
      <condition attribute='telephone2' operator='like' value='{0}' />
      <condition attribute='telephone1' operator='like' value='{0}' />
      <condition attribute='emailaddress1' operator='like' value='{0}' />
      <condition attribute='accountnumber' operator='like' value='{0}' />
      <condition attribute='name' operator='like' value='{0}' />
    </filter>
    <filter type='and'>
      <condition attribute='statecode' operator='eq' value='0' />
    </filter>
  </entity>
</fetch>";

        /// <summary>layoutxml from https://learn.microsoft.com/power-apps/developer/model-driven-apps/customize-entity-views</summary>
        public const string OpportunityLayoutXml = @"<grid name='resultset' object='3' jump='name' select='1' preview='1' icon='1'>
  <row name='result' id='opportunityid'>
    <cell name='name' width='150' />
    <cell name='customerid' width='150' />
    <cell name='estimatedclosedate' width='150' />
    <cell name='estimatedvalue' width='150' />
    <cell name='closeprobability' width='150' />
    <cell name='opportunityratingcode' width='150' />
    <cell name='opportunitycustomeridcontactcontactid.emailaddress1' width='150' disableSorting='1' />
  </row>
</grid>";

        /// <summary>Provisioned searchstatus value, from https://learn.microsoft.com/power-apps/developer/data-platform/search/statistics-status</summary>
        public const string SearchStatusProvisioned = @"{""value"":{""entitystatusresults"":[
  {""entitylogicalname"":""account"",""objecttypecode"":1,""primarynamefield"":""name"",""lastdatasynctimestamp"":""1150337!12/05/2023 17:27:21"",""lastprincipalobjectaccesssynctimestamp"":""0!12/05/2023 17:27:21"",""entitystatus"":""EntitySyncComplete"",
   ""searchableindexedfieldinfomap"":{""accountid"":{""indexfieldname"":""a_0""},""name"":{""indexfieldname"":""a_1""},""emailaddress1"":{""indexfieldname"":""a_2""}}},
  {""entitylogicalname"":""contact"",""objecttypecode"":2,""primarynamefield"":""fullname"",""entitystatus"":""EntitySyncComplete"",
   ""searchableindexedfieldinfomap"":{""fullname"":{""indexfieldname"":""b_1""}}}
],""status"":""provisioned"",""lockboxstatus"":""Disabled"",""cmkstatus"":""Disabled""}}";

        /// <summary>Not provisioned searchstatus value, from the same page.</summary>
        public const string SearchStatusNotProvisioned = @"{""value"":{""status"":""notprovisioned"",""lockboxstatus"":""Unknown""}}";
    }
}
