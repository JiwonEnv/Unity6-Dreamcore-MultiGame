namespace DreamMovers
{
    /// <summary>The strength chosen for the run's dreams, for whoever's numbers it bends. All 1 without a run.</summary>
    public static class DMStrength
    {
        /// <summary>It only changes in the workshop, so a dream keeps the one it began with.</summary>
        public static DMDreamStrength Now => DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen ? DMWorkshop.Instance.Strength : null;

        /// <summary>How fast monsters move, as a share.</summary>
        public static float Speed => Now is DMDreamStrength now ? now.speed : 1f;
        /// <summary>How fast monsters notice a doll, as a share.</summary>
        public static float Notice => Now is DMDreamStrength now ? now.notice : 1f;
        /// <summary>Whether they learn from what the players do.</summary>
        public static bool Learns => !(Now is DMDreamStrength now) || now.learns;
    }
}
