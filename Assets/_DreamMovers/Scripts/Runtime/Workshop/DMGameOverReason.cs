namespace DreamMovers
{
    /// <summary>Why the run is over for good. Synced as a byte.</summary>
    public enum DMGameOverReason : byte
    {
        None,
        /// <summary>The dolls could not be sewn up again.</summary>
        RepairFee,
        /// <summary>The payment day came and the money was not there.</summary>
        Payment
    }
}
