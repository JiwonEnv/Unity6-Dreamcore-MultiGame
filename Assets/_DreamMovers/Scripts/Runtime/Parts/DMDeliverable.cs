using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: let go of in the extraction zone, it is banked (<see cref="DMExtractionZone"/>). Without this part (or with it
    /// switched off) it just lies there, like a mop.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMValuable))]
    public class DMDeliverable : MonoBehaviour
    {
        // Shows the enabled checkbox in the inspector.
        void OnEnable() { }
    }
}
