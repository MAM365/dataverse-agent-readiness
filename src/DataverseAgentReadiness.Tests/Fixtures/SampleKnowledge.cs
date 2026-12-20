using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Model;

namespace DataverseAgentReadiness.Tests.Fixtures
{
    /// <summary>Knowledge sources for tests.</summary>
    internal static class SampleKnowledge
    {
        public const string GoodDescription = "Service contracts signed with customers: amounts, dates and status.";

        /// <summary>Returns a source without synonyms and glossary terms.</summary>
        public static KnowledgeSource Source(string name, string description, params string[] tables)
        {
            return new KnowledgeSource
            {
                Id = Guid.NewGuid(),
                Name = name,
                Usages = { new KnowledgeUsage { Name = name, AgentName = "Helper", Description = description } },
                SearchType = "Dataverse search",
                Tables = tables.Select(t => new KnowledgeTable { Id = Guid.NewGuid(), TableLogicalName = t }).ToList()
            };
        }

        /// <summary>Returns sources whose synonyms and glossary could be read.</summary>
        public static KnowledgeInfo Info(params KnowledgeSource[] sources)
        {
            return new KnowledgeInfo { Sources = sources, SynonymColumns = new Dictionary<Guid, ISet<string>>(), GlossaryTermCounts = new Dictionary<Guid, int>() };
        }

        /// <summary>Adds synonyms to columns of the first table of a source.</summary>
        public static KnowledgeInfo WithSynonyms(this KnowledgeInfo knowledge, KnowledgeSource source, params string[] columns)
        {
            knowledge.SynonymColumns[source.Tables[0].Id] = new HashSet<string>(columns);
            return knowledge;
        }
    }
}
