namespace DataverseAgentReadiness.Model
{
    /// <summary>Readiness band of a score.</summary>
    public enum ScoreBand
    {
        /// <summary>There is no score.</summary>
        NotScored = 0,
        /// <summary>0 to 49.</summary>
        NotReady,
        /// <summary>50 to 74.</summary>
        PartiallyReady,
        /// <summary>75 to 100.</summary>
        AgentReady
    }

    /// <summary>Reason why a score was lowered.</summary>
    public enum ScoreCap
    {
        /// <summary>The score was not lowered.</summary>
        None = 0,
        /// <summary>Dataverse search is provisioned but does not index the table.</summary>
        NotIndexed,
        /// <summary>Dataverse search is not provisioned in the environment (T09).</summary>
        SearchNotProvisioned,
        /// <summary>The table has potentially sensitive columns in the search index or the Quick Find view (C06).</summary>
        SensitiveColumns
    }

    /// <summary>Score of one table. Sub-scores go from 0 to 100; null means "left out of the score".</summary>
    public sealed class TableScore
    {
        /// <summary>Score from 0 to 100; null when the table is not scored.</summary>
        public int? Value { get; set; }

        /// <summary>Band of <see cref="Value"/>.</summary>
        public ScoreBand Band { get; set; }

        /// <summary>Number of in-scope columns: the weight of the table in the environment score.</summary>
        public int InScopeColumnCount { get; set; }

        /// <summary>Share of in-scope columns with a good description (C01, C02, C04).</summary>
        public double? DescriptionCoverage { get; set; }

        /// <summary>Quality of the table description (T01, T02).</summary>
        public double? TableDescription { get; set; }

        /// <summary>Share of clear display names (T03, C03).</summary>
        public double? Naming { get; set; }

        /// <summary>Readiness for Dataverse search (T04, T05, T07, T08); 0 when search is not provisioned.</summary>
        public double? SearchReadiness { get; set; }

        /// <summary>Description of the knowledge sources that use the table (K01); null when no agent uses it as knowledge.</summary>
        public double? Knowledge { get; set; }

        /// <summary>Number of potentially sensitive columns (C06), also counted when the table is not scored.</summary>
        public int SensitiveColumnCount { get; set; }

        /// <summary>Why the score was lowered to a cap; <see cref="ScoreCap.None"/> when it was not.</summary>
        public ScoreCap Cap { get; set; }
    }

    /// <summary>Score of the whole scan.</summary>
    public sealed class EnvironmentScore
    {
        /// <summary>Average of the table scores, weighted by in-scope columns; null when no table has a weight.</summary>
        public int? Value { get; set; }

        /// <summary>Band of <see cref="Value"/>.</summary>
        public ScoreBand Band { get; set; }

        /// <summary>Number of tables that have a score.</summary>
        public int ScoredTableCount { get; set; }

        /// <summary>Number of potentially sensitive columns (C06) on all tables, scored or not. Does not change the score.</summary>
        public int SensitiveColumnCount { get; set; }

        /// <summary>Part of <see cref="SensitiveColumnCount"/> on tables that Dataverse search indexes; null when the search status is unknown.</summary>
        public int? ExposedSensitiveColumnCount { get; set; }

        /// <summary>Part of <see cref="SensitiveColumnCount"/> on tables that Dataverse search does not index; null when the search status is unknown.</summary>
        public int? NonIndexedSensitiveColumnCount { get; set; }
    }
}
