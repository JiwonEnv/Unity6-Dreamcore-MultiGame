using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: what of the place the map already tells. Another rule is another asset in <see cref="DMMapSettings"/>; without one
    /// the whole map is there from the start.
    /// </summary>
    public abstract class DMMapReveal : ScriptableObject
    {
        /// <summary>The plan itself stays hidden where nobody has been.</summary>
        public virtual bool CoversPlan => false;

        /// <summary>May a thing that lies here be on the map?</summary>
        public abstract bool Tells(DMMapGround ground, Vector3 at);
    }
}
