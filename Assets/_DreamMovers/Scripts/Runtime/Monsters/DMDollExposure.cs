using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part of the doll: how it moves and crouches, what it carries and the light it stands in, as reasons to be noticed
    /// more or less. Server only.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMDoll))]
    public class DMDollExposure : MonoBehaviour, IDMExposure
    {
        /// <summary>The light is measured this often (s), once for all the monsters looking.</summary>
        const float LightSeconds = 0.1f;

        /// <summary>From this much quicker than walking it counts as having run.</summary>
        const float RunsFrom = 1.2f;

        [SerializeField] DMExposureSettings settings;

        DMDoll doll;
        float brightness;
        float measuredAt = float.NegativeInfinity;
        Vector3 measuredFrom;

        void Awake() => doll = GetComponent<DMDoll>();

        public DMExposureSettings Settings => settings;

        bool IsCarryingHeavy => doll.Grab.HeldValuable != null && doll.Grab.HeldValuable.MassKg >= settings.heavyKg;

        /// <summary>
        /// 0..1. Half from the body, half from the floor at its feet, which is what a player can judge (Thief leans to the
        /// floor for the same reason).
        /// </summary>
        public float Brightness
        {
            get
            {
                Vector3 position = transform.position;
                if (Time.time - measuredAt >= LightSeconds || Time.time < measuredAt || (position - measuredFrom).sqrMagnitude > 1f)
                {
                    brightness = (DMBrightness.At(doll.Center, transform) + DMBrightness.At(position + Vector3.up * 0.1f, transform)) * 0.5f;
                    measuredAt = Time.time;
                    measuredFrom = position;
                }
                return brightness;
            }
        }

        /// <summary>Measure the light again at the next question (tests).</summary>
        public void ForgetLight() => measuredAt = float.NegativeInfinity;

        /// <summary>Monsters that know the trick look lower, but keeping low never makes it worse.</summary>
        float CrouchedSpot => Mathf.Max(settings.crouchedSpot, Mathf.Min(1f, settings.crouchedSpot * DMLearning.Amount(DMTrick.Sneaking, 1f)));

        public float SpotScale => (settings.useMotion ? settings.speedSpot.Evaluate(doll.ServerSpeed) : 1f)
            * (settings.usePosture && doll.IsCrouched ? CrouchedSpot : 1f)
            * (settings.usePosture && IsCarryingHeavy ? settings.heavySpot : 1f)
            * (settings.useLight ? settings.lightSpot.Evaluate(Brightness) : 1f);

        /// <summary>What makes it stand out most to eyes right now, for telling its player afterwards.</summary>
        public DMCaughtWhy WhySeen =>
            settings.useMotion && settings.speedSpot.Evaluate(doll.ServerSpeed) > RunsFrom ? DMCaughtWhy.SeenRunning
            : settings.usePosture && IsCarryingHeavy ? DMCaughtWhy.SeenCarrying
            : settings.useLight && Brightness >= settings.brightFrom ? DMCaughtWhy.SeenInLight
            : DMCaughtWhy.Seen;

        public float FootstepScale => IsCarryingHeavy ? settings.heavyFootsteps : 1f;
    }
}
