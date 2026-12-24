namespace DreamMovers
{
    /// <summary>
    /// What a sound is, so each monster can treat it its own way (<see cref="DMHearingSettings"/>). Assets store the number:
    /// add new ones at the end.
    /// </summary>
    public enum DMNoiseKind : byte
    {
        Other = 0,
        Footstep = 1,
        Landing = 2,
        Bump = 3,
        Break = 4,
        Door = 5,
        Bell = 6,
        Mop = 7,
        Cart = 8,
        Decoy = 9,
        Weapon = 10,
        Lullaby = 11,
    }
}
