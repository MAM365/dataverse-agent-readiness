namespace DataverseAgentReadiness.Model
{
    /// <summary>A solution publisher of the environment.</summary>
    public sealed class PublisherInfo
    {
        /// <summary>Unique name.</summary>
        public string UniqueName { get; set; }

        /// <summary>Display name.</summary>
        public string FriendlyName { get; set; }

        /// <summary>Prefix of the components it creates, without underscore; may be empty.</summary>
        public string Prefix { get; set; }
    }
}
