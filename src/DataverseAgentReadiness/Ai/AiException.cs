using System;

namespace DataverseAgentReadiness.Ai
{
    /// <summary>A call to the AI provider failed. The message is safe to show and log: it never contains the key.</summary>
    public sealed class AiException : Exception
    {
        /// <summary>Creates the exception.</summary>
        public AiException(string message) : base(message)
        {
        }

        /// <summary>True when every other call would fail too, e.g. a refused key.</summary>
        public bool IsFatal { get; set; }

        /// <summary>True when the same call may succeed if it is sent again.</summary>
        public bool CanRetry { get; set; }

        /// <summary>Time to wait before sending the call again.</summary>
        public TimeSpan RetryDelay { get; set; }
    }
}
