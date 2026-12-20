using System;
using System.Collections.Generic;
using System.Linq;
using DataverseAgentReadiness.Model;
using DataverseAgentReadiness.Rules;

namespace DataverseAgentReadiness.Collectors
{
    /// <summary>What can be scanned in an environment: solutions, their tables, and every existing table.</summary>
    public sealed class ScopeData
    {
        /// <summary>Visible solutions.</summary>
        public IList<SolutionInfo> Solutions { get; set; } = new List<SolutionInfo>();

        /// <summary>Metadata ids of the tables of each solution; solutions without tables are absent.</summary>
        public IDictionary<Guid, ISet<Guid>> TableIdsBySolution { get; set; } = new Dictionary<Guid, ISet<Guid>>();

        /// <summary>Every table of the environment.</summary>
        public IList<TableSummary> Tables { get; set; } = new List<TableSummary>();
    }

    /// <summary>Reads, in one go, everything the scope panel needs, so that ticking a solution needs no call to Dataverse.</summary>
    public sealed class ScopeLoader
    {
        private readonly ISolutionCollector solutions;
        private readonly IMetadataCollector metadata;
        private readonly IPublisherCollector publishers;
        private readonly RuleSettings settings;

        /// <summary>Creates the loader.</summary>
        public ScopeLoader(ISolutionCollector solutions, IMetadataCollector metadata, IPublisherCollector publishers, RuleSettings settings)
        {
            this.solutions = solutions ?? throw new ArgumentNullException(nameof(solutions));
            this.metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
            this.publishers = publishers ?? throw new ArgumentNullException(nameof(publishers));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>Loads the solutions and the tables, and classifies the tables as the rule engine does.</summary>
        public ScopeData Load()
        {
            var list = solutions.GetSolutions();
            var scope = new ScopeData
            {
                Solutions = list,
                TableIdsBySolution = solutions.GetTableIdsBySolution(list.Select(s => s.Id)),
                Tables = metadata.GetTableSummaries(metadata.GetEnvironment().BaseLanguageCode)
            };

            var classifier = new OriginClassifier(settings.MicrosoftPrefixes, GetPublishers());
            foreach (var table in scope.Tables)
                table.Origin = classifier.Classify(table.LogicalName, table.IsCustom, table.IsManaged);

            return scope;
        }

        private IList<PublisherInfo> GetPublishers()
        {
            try
            {
                return publishers.GetPublishers();
            }
            catch (Exception)
            {
                // The scan reads the publishers again and reports the failure as "Not evaluated".
                return null;
            }
        }
    }
}
