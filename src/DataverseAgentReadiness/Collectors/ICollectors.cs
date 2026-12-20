using System;
using System.Collections.Generic;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Collectors
{
    /// <summary>Reads solutions and the tables they contain.</summary>
    public interface ISolutionCollector
    {
        /// <summary>Returns the visible solutions of the environment.</summary>
        IList<SolutionInfo> GetSolutions();

        /// <summary>Returns, for each of the given solutions that contains tables, the metadata ids of these tables.</summary>
        IDictionary<Guid, ISet<Guid>> GetTableIdsBySolution(IEnumerable<Guid> solutionIds);
    }

    /// <summary>Reads organization and table metadata.</summary>
    public interface IMetadataCollector
    {
        /// <summary>Returns the organization name and base language.</summary>
        EnvironmentInfo GetEnvironment();

        /// <summary>Returns the LCIDs of the languages enabled in the environment.</summary>
        IList<int> GetLanguageCodes();

        /// <summary>Returns one table with its columns and choice options.</summary>
        TableInfo GetTable(Guid metadataId, int baseLanguageCode);

        /// <summary>Returns the metadata ids of every table of the environment, published or not.</summary>
        ISet<Guid> GetAllTableIds();

        /// <summary>Returns every table of the environment without its columns; the origin is not set.</summary>
        IList<TableSummary> GetTableSummaries(int baseLanguageCode);
    }

    /// <summary>Reads the solution publishers.</summary>
    public interface IPublisherCollector
    {
        /// <summary>Returns every publisher of the environment.</summary>
        IList<PublisherInfo> GetPublishers();
    }

    /// <summary>Reads the Dataverse knowledge sources of the agents.</summary>
    public interface IKnowledgeCollector
    {
        /// <summary>Returns the active knowledge sources with their tables and the agents that use them.</summary>
        IList<KnowledgeSource> GetSources();

        /// <summary>Returns the columns with synonyms, by <see cref="KnowledgeTable.Id"/>.</summary>
        IDictionary<Guid, ISet<string>> GetSynonymColumns();

        /// <summary>Returns the number of glossary terms, by <see cref="KnowledgeSource.Id"/>.</summary>
        IDictionary<Guid, int> GetGlossaryTermCounts();
    }

    /// <summary>Reads the Quick Find view of a table.</summary>
    public interface IQuickFindCollector
    {
        /// <summary>Returns the parsed Quick Find view; <see cref="QuickFindInfo.Exists"/> is false when there is none.</summary>
        QuickFindInfo GetQuickFind(string tableLogicalName);
    }

    /// <summary>Sends read requests to the Dataverse Web API.</summary>
    public interface IWebApiClient
    {
        /// <summary>Sends a GET request and returns the response body; throws when the request fails.</summary>
        /// <param name="relativePath">Path and query relative to the Web API root, e.g. <c>searchstatus</c>.</param>
        string Get(string relativePath);
    }

    /// <summary>Reads the Dataverse search status.</summary>
    public interface ISearchStatusCollector
    {
        /// <summary>Calls <c>searchstatus</c> once and returns the parsed result.</summary>
        SearchStatusInfo GetSearchStatus();
    }
}
