using System;

namespace DataverseAgentReadiness.Model
{
    /// <summary>A Dataverse solution that can be used as scan scope or as write target.</summary>
    public sealed class SolutionInfo
    {
        /// <summary>Solution id.</summary>
        public Guid Id { get; set; }

        /// <summary>Unique name (used as <c>SolutionUniqueName</c> for writes).</summary>
        public string UniqueName { get; set; }

        /// <summary>Display name.</summary>
        public string FriendlyName { get; set; }

        /// <summary>True for a managed solution.</summary>
        public bool IsManaged { get; set; }

        /// <summary>Solution version.</summary>
        public string Version { get; set; }

        /// <inheritdoc />
        public override string ToString() => FriendlyName + " (" + UniqueName + ")" + (IsManaged ? " - managed" : string.Empty);
    }
}
