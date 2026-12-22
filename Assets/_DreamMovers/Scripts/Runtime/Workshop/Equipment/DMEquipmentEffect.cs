using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// What a piece of equipment does, with its numbers. One asset can serve several items. A new effect is a new subclass:
    /// override the scales for something worn, or <see cref="Use"/> for something the player uses with its key.
    /// </summary>
    public abstract class DMEquipmentEffect : ScriptableObject
    {
        /// <summary>Works by itself while carried: no key.</summary>
        public virtual bool IsWorn => false;

        /// <summary>It is switched on right now (shown on the HUD).</summary>
        public virtual bool IsOn(DMDollEquipment by) => false;

        /// <summary>Server: how far the doll's footsteps are heard, against bare feet (1).</summary>
        public virtual float FootstepScale(DMDollEquipment by) => 1f;

        /// <summary>Server: how fast eyes notice the doll, against one without equipment (1).</summary>
        public virtual float SpotScale(DMDollEquipment by) => 1f;

        /// <summary>Server: do it. Null when it worked, else a line for the player that says why not.</summary>
        public virtual string Use(DMDollEquipment by) => null;
    }
}
