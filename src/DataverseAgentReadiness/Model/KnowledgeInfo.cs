using System;
using System.Collections.Generic;
using System.Linq;

namespace DataverseAgentReadiness.Model
{
    /// <summary>Dataverse knowledge sources, as far as the connected user can read them.</summary>
    public sealed class KnowledgeInfo
    {
        /// <summary>Active knowledge sources used by at least one agent.</summary>
        public IList<KnowledgeSource> Sources { get; set; } = new List<KnowledgeSource>();

        /// <summary>Active knowledge sources that no agent uses, such as those created by Microsoft. Rules and scores ignore them.</summary>
        public IList<KnowledgeSource> IgnoredSources { get; set; } = new List<KnowledgeSource>();

        /// <summary>Logical names of the columns with synonyms, by <see cref="KnowledgeTable.Id"/>; null when they could not be read.</summary>
        public IDictionary<Guid, ISet<string>> SynonymColumns { get; set; }

        /// <summary>Number of glossary terms by <see cref="KnowledgeSource.Id"/>; null when they could not be read.</summary>
        public IDictionary<Guid, int> GlossaryTermCounts { get; set; }

        /// <summary>Returns the knowledge sources that use a table.</summary>
        public IEnumerable<KnowledgeSource> GetSources(string tableLogicalName) => Sources.Where(s => s.GetTables(tableLogicalName).Any());
    }

    /// <summary>A knowledge source (<c>dvtablesearch</c>). It can be used by any agent and hold several tables.</summary>
    public sealed class KnowledgeSource
    {
        /// <summary>Record id.</summary>
        public Guid Id { get; set; }

        /// <summary>Name shown in Copilot Studio, or the technical name when no agent uses the source.</summary>
        public string Name { get; set; }

        /// <summary>Agents that use the source.</summary>
        public IList<KnowledgeUsage> Usages { get; set; } = new List<KnowledgeUsage>();

        /// <summary>Kind of search, e.g. "Dataverse search".</summary>
        public string SearchType { get; set; }

        /// <summary>Tables of the source.</summary>
        public IList<KnowledgeTable> Tables { get; set; } = new List<KnowledgeTable>();

        /// <summary>Returns the entries of a table in this source.</summary>
        public IEnumerable<KnowledgeTable> GetTables(string tableLogicalName)
        {
            return Tables.Where(t => string.Equals(t.TableLogicalName, tableLogicalName, StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>Use of a knowledge source by an agent (<c>botcomponent</c> of type "Knowledge Source").</summary>
    public sealed class KnowledgeUsage
    {
        /// <summary>Name of the knowledge source in this agent.</summary>
        public string Name { get; set; }

        /// <summary>Name of the agent.</summary>
        public string AgentName { get; set; }

        /// <summary>Description the agent uses to decide when to search the source.</summary>
        public string Description { get; set; }
    }

    /// <summary>A table of a knowledge source (<c>dvtablesearchentity</c>).</summary>
    public sealed class KnowledgeTable
    {
        /// <summary>Record id; synonyms refer to it.</summary>
        public Guid Id { get; set; }

        /// <summary>Logical name of the table.</summary>
        public string TableLogicalName { get; set; }
    }
}
