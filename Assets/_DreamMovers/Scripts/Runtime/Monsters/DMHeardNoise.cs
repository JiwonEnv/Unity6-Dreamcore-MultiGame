using UnityEngine;

namespace DreamMovers
{
    /// <summary>What an ear reports: something was heard over there. What to do about it is up to the brain.</summary>
    public readonly struct DMHeardNoise
    {
        public readonly DMNoiseKind Kind;
        /// <summary>Where it seems to come from (a little off).</summary>
        public readonly Vector3 Position;
        /// <summary>Loud, or one faint sound too many from the same place.</summary>
        public readonly bool Loud;

        public DMHeardNoise(DMNoiseKind kind, Vector3 position, bool loud)
        {
            Kind = kind;
            Position = position;
            Loud = loud;
        }
    }
}
