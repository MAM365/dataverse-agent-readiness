namespace DataverseAgentReadiness.Model
{
    /// <summary>Who a table or column comes from. Decides which rules apply.</summary>
    public enum ComponentOrigin
    {
        /// <summary>Custom and unmanaged: created in this environment.</summary>
        Customer = 0,
        /// <summary>Custom and managed: from an ISV, or the customer's own solution deployed as managed.</summary>
        Managed,
        /// <summary>System component, or custom component shipped by Microsoft.</summary>
        Microsoft
    }
}
