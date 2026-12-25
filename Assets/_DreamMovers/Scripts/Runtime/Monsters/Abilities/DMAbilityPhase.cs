namespace DreamMovers
{
    /// <summary>Where a monster is in one of its abilities (<see cref="DMMonsterAbility"/>).</summary>
    public enum DMAbilityPhase : byte
    {
        /// <summary>Not using it.</summary>
        Ready,
        /// <summary>The warning before it: the moment to get away, or to stop it.</summary>
        Windup,
        /// <summary>It happens.</summary>
        Active,
        /// <summary>Over, and the monster is open for a moment.</summary>
        Recovery
    }
}
