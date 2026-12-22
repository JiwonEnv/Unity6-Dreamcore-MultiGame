using UnityEngine;

namespace DreamMovers
{
    /// <summary>Part: its current value floats over it. Without this part (or with it switched off) only the name shows.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMValuable))]
    public class DMPriceTag : MonoBehaviour
    {
        // Shows the enabled checkbox in the inspector.
        void OnEnable() { }
    }
}
