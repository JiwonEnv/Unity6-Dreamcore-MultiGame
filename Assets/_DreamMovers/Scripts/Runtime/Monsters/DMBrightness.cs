using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// How bright a spot looks, 0 (black) to 1 (sunlight): the scene's ambient light and every light that reaches it, with
    /// walls and furniture casting shadows. Same falloff as URP, then the eye's response, so it goes with what is on
    /// screen. Works from Light components alone and reads nothing back from the graphics card.
    /// </summary>
    public static class DMBrightness
    {
        /// <summary>Lights come and go rarely; the list is looked up again this often (s).</summary>
        const float RefreshSeconds = 0.5f;
        const float SunReach = 60f;

        static Light[] lights = new Light[0];
        /// <summary>For each light the part to go by instead; mostly null.</summary>
        static DMSteadyLight[] steady = new DMSteadyLight[0];
        static float refreshedAt = float.NegativeInfinity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Restart()
        {
            lights = new Light[0];
            steady = new DMSteadyLight[0];
            refreshedAt = float.NegativeInfinity;
        }

        /// <summary>Look the lights up again now (tests that just switched one).</summary>
        public static void Refresh()
        {
            lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            steady = System.Array.ConvertAll(lights, light => light.GetComponent<DMSteadyLight>());
            refreshedAt = Time.unscaledTime;
        }

        /// <summary>ignore: whoever stands there does not shade itself.</summary>
        public static float At(Vector3 point, Transform ignore)
        {
            if (Time.unscaledTime - refreshedAt > RefreshSeconds || Time.unscaledTime < refreshedAt)
            {
                Refresh();
            }
            float sum = Luminance(RenderSettings.ambientEquatorColor) * RenderSettings.ambientIntensity;
            for (int i = 0; i < lights.Length; i++)
            {
                Light light = lights[i];
                if (light == null || !light.isActiveAndEnabled)
                {
                    continue;
                }
                float share = Reaching(light, point, out Vector3 from);
                if (share > 0.0005f && (light.shadows == LightShadows.None || !DMPhysics.StaticLinecast(point, from, ignore)))
                {
                    sum += share * (steady[i] != null ? steady[i].Intensity * Luminance(steady[i].Color) : light.intensity * Luminance(light.color));
                }
            }
            return Mathf.Clamp01(Mathf.LinearToGammaSpace(Mathf.Clamp01(sum)));
        }

        /// <summary>How much of a light gets this far, shadows aside. from: where to trace the shadow to.</summary>
        static float Reaching(Light light, Vector3 point, out Vector3 from)
        {
            Transform at = light.transform;
            if (light.type == LightType.Directional)
            {
                from = point - at.forward * SunReach;
                return 1f;
            }
            from = at.position;
            if (light.type != LightType.Spot && light.type != LightType.Point)
            {
                return 0f;
            }
            Vector3 toPoint = point - from;
            float square = Mathf.Max(0.01f, toPoint.sqrMagnitude);
            float window = Mathf.Clamp01(1f - Mathf.Pow(square / (light.range * light.range), 2f));
            float share = window * window / square;
            if (light.type == LightType.Spot && share > 0f)
            {
                float outer = Mathf.Cos(light.spotAngle * 0.5f * Mathf.Deg2Rad);
                float inner = Mathf.Cos(light.innerSpotAngle * 0.5f * Mathf.Deg2Rad);
                float cos = Vector3.Dot(toPoint / Mathf.Sqrt(square), at.forward);
                float cone = Mathf.Clamp01((cos - outer) / Mathf.Max(0.0001f, inner - outer));
                share *= cone * cone;
            }
            return share;
        }

        static float Luminance(Color color)
        {
            Color linear = color.linear;
            return linear.r * 0.2126f + linear.g * 0.7152f + linear.b * 0.0722f;
        }
    }
}
