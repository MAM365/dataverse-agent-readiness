namespace DataverseAgentReadiness.Fix
{
    /// <summary>What happened to a description. The values are in display order.</summary>
    public enum ApplyStatus
    {
        /// <summary>Written, checked and published.</summary>
        Updated = 0,
        /// <summary>Written and checked, but not published.</summary>
        NotPublished,
        /// <summary>Written, but the check found something unexpected. Not published.</summary>
        CheckNeeded,
        /// <summary>Not written, because the component is not as the user reviewed it.</summary>
        Skipped,
        /// <summary>Dataverse refused the update.</summary>
        Failed,
        /// <summary>Not written, because the work stopped before.</summary>
        NotStarted
    }

    /// <summary>Result of writing one description.</summary>
    public sealed class ApplyResult
    {
        /// <summary>Creates a result.</summary>
        public ApplyResult(DescriptionChange change, ApplyStatus status, string message = null)
        {
            Change = change;
            Status = status;
            Message = message;
        }

        /// <summary>The change.</summary>
        public DescriptionChange Change { get; }

        /// <summary>What happened.</summary>
        public ApplyStatus Status { get; }

        /// <summary>Reason; null when there is nothing to add.</summary>
        public string Message { get; }
    }
}
