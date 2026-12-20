using System;
using System.Collections.Generic;
using System.Linq;

namespace DataverseAgentReadiness.Model
{
    /// <summary>Dataverse knowledge sources of the agents, as far as the connected user can read them.</summary>
    public sealed class KnowledgeInfo
    {
        /// <summary>Active knowledge sources.</summary>
        public IList<KnowledgeSource> Sources { get; set; } = new List<KnowledgeSource>();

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

        /// <summary>Name shown in Copilot Studio.</summary>
        public string Name { get; set; }

        /// <summary>Description used by the agent to decide when to use the source.</summary>
        public string Description { get; set; }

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

    /// <summary>A table of a knowledge source (<c>dvtablesearchentity</c>).</summary>
    public sealed class KnowledgeTable
    {
        /// <summary>Record id; synonyms refer to it.</summary>
        public Guid Id { get; set; }

        /// <summary>Logical name of the table.</summary>
        public string TableLogicalName { get; set; }
    }
}
