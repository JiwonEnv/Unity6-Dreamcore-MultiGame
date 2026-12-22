using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A screen that brings its own layout with it instead of being one of the shared ones. <see cref="DMStationScreens"/>
    /// handles it like the others: one at a time, the mouse free, Esc closes it. Take its object out of the scene and the
    /// rest goes on without it.
    /// </summary>
    public abstract class DMWorkshopScreen : MonoBehaviour
    {
        public abstract bool IsOpen { get; }
        public abstract void Open();
        public abstract void Close();
    }
}
