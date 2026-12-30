namespace DreamMovers
{
    /// <summary>What a tool in the hand has to say this frame. What it does not have stays as it is here.</summary>
    public struct DMToolHudState
    {
        /// <summary>How much is left of what it uses up, and of how much.</summary>
        public int Left;
        public int Total;
        /// <summary>How far it is drawn or filled (0..1); 0 or less while it is not.</summary>
        public float Charge;
        /// <summary>0 right after a use, 1 when it can be used again.</summary>
        public float Readiness;
        /// <summary>When its holder last tried in vain (<see cref="UnityEngine.Time.time"/>): its slot shakes.</summary>
        public float RefusedAt;
        /// <summary>Why it cannot be used right now, or null.</summary>
        public string Blocked;
        /// <summary>It is held right before the eyes to be read: whatever else is on the screen makes room for it.</summary>
        public bool FillsView;
    }
}
