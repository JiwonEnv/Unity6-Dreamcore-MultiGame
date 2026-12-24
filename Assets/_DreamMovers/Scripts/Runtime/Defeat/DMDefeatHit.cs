using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// One blow against a monster, from whatever makes it: a weapon now; a trap, a dropped wardrobe or a thread later. Every
    /// way of driving monsters off gives one of these to <see cref="DMMonsterHealth.ServerHit"/> and counts the same.
    /// </summary>
    public readonly struct DMDefeatHit
    {
        public readonly int Damage;
        /// <summary>How long it reels (s); 0 for a blow that does not stop it.</summary>
        public readonly float StaggerSeconds;
        /// <summary>Where the blow came from: the monster goes to look there.</summary>
        public readonly Vector3 From;
        /// <summary>How far and which way it is shoved (m, flat).</summary>
        public readonly Vector3 Push;

        public DMDefeatHit(int damage, float staggerSeconds, Vector3 from, Vector3 push = default)
        {
            Damage = damage;
            StaggerSeconds = staggerSeconds;
            From = from;
            Push = push;
        }
    }
}
