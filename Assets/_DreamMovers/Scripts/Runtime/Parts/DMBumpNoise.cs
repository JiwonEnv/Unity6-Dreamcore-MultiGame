using UnityEngine;

namespace DreamMovers
{
    /// <summary>Part: bumping into things makes a sound monsters can hear. Needs <see cref="DMImpactSensor"/> on the same object.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMImpactSensor))]
    public class DMBumpNoise : MonoBehaviour
    {
        [SerializeField] DMNoisePreset preset;

        float lastNoiseTime = -10f;

        public DMNoisePreset Preset
        {
            get => preset != null ? preset : DMNoisePreset.Default;
            set => preset = value;
        }

        /// <summary>Server, from the impact sensor.</summary>
        public void Report(float speed, Vector3 point, bool cracked)
        {
            DMNoisePreset p = Preset;
            if (!enabled || speed < p.quietSpeed || (!cracked && Time.time - lastNoiseTime < p.cooldownSeconds))
            {
                return;
            }
            lastNoiseTime = Time.time;
            float radius = Mathf.Lerp(p.radius.x, p.radius.y, Mathf.InverseLerp(p.quietSpeed, p.loudSpeed, speed));
            DMNoise.Report(point, cracked ? radius * p.crackMultiplier : radius, gameObject);
        }

        // Shows the enabled checkbox in the inspector.
        void OnEnable() { }
    }
}
