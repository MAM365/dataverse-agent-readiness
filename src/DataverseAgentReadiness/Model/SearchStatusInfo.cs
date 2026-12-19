using System;
using System.Collections.Generic;

namespace DataverseAgentReadiness.Model
{
    /// <summary>Provisioning status of Dataverse search for the organization.</summary>
    public enum SearchProvisioningStatus
    {
        /// <summary>Value not recognised; see <see cref="SearchStatusInfo.RawStatus"/>.</summary>
        Unknown = 0,
        /// <summary>Dataverse search is not provisioned (<c>notprovisioned</c>).</summary>
        NotProvisioned,
        /// <summary>Provisioning in progress (<c>provisioninginprogress</c>).</summary>
        ProvisioningInProgress,
        /// <summary>Dataverse search is provisioned (<c>provisioned</c>).</summary>
        Provisioned
    }

    /// <summary>Dataverse search status of the organization.</summary>
    public sealed class SearchStatusInfo
    {
        /// <summary>Organization provisioning status.</summary>
        public SearchProvisioningStatus Status { get; set; }

        /// <summary>Status exactly as returned by <c>searchstatus</c>; null when search is disabled and the message was not called.</summary>
        public string RawStatus { get; set; }

        /// <summary>Indexed tables, keyed by logical name (case-insensitive).</summary>
        public IDictionary<string, SearchTableStatus> Tables { get; set; } =
            new Dictionary<string, SearchTableStatus>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Search index status of one table.</summary>
    public sealed class SearchTableStatus
    {
        /// <summary>Logical name of the table.</summary>
        public string LogicalName { get; set; }

        /// <summary>Table-level status as returned (e.g. <c>EntitySyncComplete</c>).</summary>
        public string EntityStatus { get; set; }

        /// <summary>Logical names of the columns in the search index (keys of <c>searchableindexedfieldinfomap</c>).</summary>
        public ISet<string> IndexedColumns { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }
}
