using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Trauma-based camera shake (Squirrel Eiserloh, GDC 2016): events add trauma, it drains on its own, and the shake is
    /// trauma squared times smooth noise. Only this player's picture moves: aim, movement and the server never see it.
    /// </summary>
    public class DMCameraShake
    {
        DMShakeSettings settings = new DMShakeSettings();
        float trauma;
        float clock;

        public float Trauma => trauma;

        public void Add(float amount, DMShakeSettings how)
        {
            settings = how ?? settings;
            trauma = Mathf.Clamp01(trauma + amount);
        }

        /// <summary>One frame: what to add to the camera's own position and rotation; nothing when the player wants a still picture.</summary>
        public void Step(float deltaTime, bool off, out Vector3 offset, out Quaternion rotation)
        {
            offset = Vector3.zero;
            rotation = Quaternion.identity;
            if (trauma <= 0f)
            {
                return;
            }
            clock += deltaTime * settings.frequency;
            if (!off)
            {
                float power = trauma * trauma;
                rotation = Quaternion.Euler(settings.maxAngles.x * power * Noise(0f), settings.maxAngles.y * power * Noise(10f), settings.maxAngles.z * power * Noise(20f));
                offset = new Vector3(Noise(30f), Noise(40f), 0f) * (settings.maxOffset * power);
            }
            // It drains either way, so turning the setting back on does not bring an old shake back.
            trauma = Mathf.Max(0f, trauma - settings.decayPerSecond * deltaTime);
        }

        /// <summary>-1..1, smooth over time; a different curve per row.</summary>
        float Noise(float row) => Mathf.Clamp(Mathf.PerlinNoise(clock, row + 0.37f) * 2f - 1f, -1f, 1f);
    }
}
