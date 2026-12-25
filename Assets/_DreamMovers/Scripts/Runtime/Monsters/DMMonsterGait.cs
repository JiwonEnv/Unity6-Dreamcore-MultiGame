using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: legs that step with the ground it covers, a body that rises, leans and breathes. Every machine works it out
    /// from the position it sees, so it sends nothing. It also says when a foot comes down, so sound and sight agree.
    /// A stand-in like <see cref="DMMonsterPose"/>: models bring their own walk, and their feet call <see cref="Stepped"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMMonster))]
    public class DMMonsterGait : MonoBehaviour
    {
        /// <summary>A foot came down.</summary>
        public event Action Stepped;

        /// <summary>Slower than this it is being nudged, not walking (m/s).</summary>
        const float Walking = 0.3f;
        const float EasePerSecond = 10f;

        DMMonster monster;
        DMGaitSettings settings;
        DMStride steps;
        int stepCount;
        float swing;
        float lean;
        /// <summary>Two alike do not breathe as one.</summary>
        float breathOffset;

        void Awake()
        {
            monster = GetComponent<DMMonster>();
            settings = monster.Profile.gait;
            steps = new DMStride(settings.stride);
            breathOffset = UnityEngine.Random.value;
        }

        void Update()
        {
            if (!monster.IsSpawned)
            {
                return;
            }
            if (steps.Step(transform.position, Time.deltaTime))
            {
                stepCount++;
                if (steps.Speed > Walking)
                {
                    Stepped?.Invoke();
                }
            }
        }

        void LateUpdate()
        {
            float ease = 1f - Mathf.Exp(-EasePerSecond * Time.deltaTime);
            float pace = steps.Speed > Walking ? Mathf.Clamp01(steps.Speed / settings.fullSwingSpeed) : 0f;
            swing = Mathf.Lerp(swing, pace, ease);
            lean = Mathf.Lerp(lean, Mathf.Min(settings.maxLean, steps.Speed * settings.leanPerSpeed), ease);

            float walk = stepCount + steps.Phase;
            foreach (DMLeg leg in monster.Legs)
            {
                // Furthest forward just as the foot comes down.
                float angle = Mathf.Cos((walk + leg.Beat) * Mathf.PI) * settings.legSwing * swing;
                leg.Hip.localRotation = Quaternion.Euler(-angle, 0f, 0f);
            }
            // Highest between two steps, when the legs pass each other.
            float rise = Mathf.Sin(steps.Phase * Mathf.PI) * settings.bob * swing;
            float breath = Mathf.Sin((Time.time / settings.breathSeconds + breathOffset) * Mathf.PI * 2f) * settings.breath * (1f - swing);
            monster.GaitRoot.localPosition = Vector3.up * (rise + breath);
            monster.GaitRoot.localRotation = Quaternion.Euler(lean, 0f, 0f);
        }
    }
}
