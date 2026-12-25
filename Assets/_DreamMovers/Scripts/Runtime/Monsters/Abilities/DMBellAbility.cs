using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Raises a hand bell, then rings it: a loud noise every monster with ears hears from far away. Made to reel while the
    /// bell is still going up, it does not ring.
    /// </summary>
    public class DMBellAbility : DMMonsterAbility
    {
        DMBellSettings Own => (DMBellSettings)Settings;

        /// <summary>Server: raises the bell, unless it is up already or rang just now.</summary>
        /// <param name="rested">Someone new was found: no waiting.</param>
        public bool TryRing(bool rested = false) => Begin(rested);

        protected override void Execute() => DMNoise.Report(transform.position, Own.radius, gameObject, DMNoiseKind.Bell);
    }
}
