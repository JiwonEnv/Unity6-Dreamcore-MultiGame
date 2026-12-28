using UnityEngine;

namespace DreamMovers
{
    /// <summary>The streak behind the tip of a swung weapon (<see cref="DMMeleeWeapon"/>): it shows how far the blade reaches.</summary>
    public sealed class DMSwingTrail
    {
        readonly TrailRenderer trail;

        public DMSwingTrail(Transform look, DMMeleeWeaponData data)
        {
            if (data.trailMaterial == null || data.trailSeconds <= 0f)
            {
                return;
            }
            var tip = new GameObject("Trail");
            tip.transform.SetParent(look, false);
            tip.transform.localPosition = Vector3.forward * data.gripToTip;
            trail = tip.AddComponent<TrailRenderer>();
            trail.sharedMaterial = data.trailMaterial;
            trail.time = data.trailSeconds;
            trail.widthCurve = AnimationCurve.Linear(0f, data.trailWidth, 1f, 0f);
            trail.minVertexDistance = 0.03f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.emitting = false;
        }

        /// <summary>Call after the weapon has its pose for this frame.</summary>
        public void Draw(bool swinging)
        {
            if (trail != null)
            {
                trail.emitting = swinging;
            }
        }

        /// <summary>Gone at once: put away or let go.</summary>
        public void Clear()
        {
            if (trail != null)
            {
                trail.emitting = false;
                trail.Clear();
            }
        }
    }
}
