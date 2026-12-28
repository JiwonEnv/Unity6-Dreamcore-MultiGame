using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part of a light that only looks unsteady: what <see cref="DMBrightness"/> goes by instead of the light itself, so that a
    /// flicker, which every player may see or switch off, never decides who is noticed.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Light))]
    public class DMSteadyLight : MonoBehaviour
    {
        public float Intensity { get; set; }
        public Color Color { get; set; }
    }
}
