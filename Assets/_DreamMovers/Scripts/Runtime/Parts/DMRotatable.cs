using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: whoever holds this on the thread may turn it (hold the rotate key and move the mouse). The turning itself is
    /// in <see cref="DMGrab"/>, on the server. Without this part the object just hangs on the thread.
    /// </summary>
    [DisallowMultipleComponent]
    public class DMRotatable : MonoBehaviour
    {
        [SerializeField] DMRotatePreset preset;

        public DMRotatePreset Preset => preset != null ? preset : DMRotatePreset.Default;

        // Shows the enabled checkbox in the inspector.
        void OnEnable() { }
    }
}
