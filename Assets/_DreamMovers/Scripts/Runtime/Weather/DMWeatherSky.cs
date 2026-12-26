using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers
{
    /// <summary>
    /// Part of the GameState prefab: on every machine, makes the dream look and fall the way its weather says, and puts everything
    /// back when the dream is over. Only the scene's own light, fog and gravity; no picture effects.
    /// </summary>
    [DisallowMultipleComponent]
    public class DMWeatherSky : MonoBehaviour
    {
        /// <summary>The scene as it was built.</summary>
        struct Before
        {
            public Light Sun;
            public Color SunColor;
            public float SunIntensity;
            public Color Sky;
            public Color Equator;
            public Color Ground;
            public float Reflections;
            public Material Skybox;
            public bool Fog;
            public FogMode Mode;
            public Color FogColor;
            public float FogStart;
            public float FogEnd;
        }

        DMDreamWeather shown;
        Scene scene;
        Before before;
        Vector3 gravityBefore;

        void Update()
        {
            DMDreamWeather now = DMWeather.Now;
            Scene active = SceneManager.GetActiveScene();
            if (now == shown && (shown == null || active == scene))
            {
                PaintSky();
                return;
            }
            Clear(active);
            if (now != null)
            {
                Show(now, active);
            }
        }

        void OnDisable() => Clear(SceneManager.GetActiveScene());

        void Show(DMDreamWeather weather, Scene active)
        {
            shown = weather;
            scene = active;
            Light sun = SunOf(active);
            before = new Before
            {
                Sun = sun, SunColor = sun != null ? sun.color : default, SunIntensity = sun != null ? sun.intensity : 0f,
                Sky = RenderSettings.ambientSkyColor, Equator = RenderSettings.ambientEquatorColor, Ground = RenderSettings.ambientGroundColor,
                Reflections = RenderSettings.reflectionIntensity, Skybox = RenderSettings.skybox,
                Fog = RenderSettings.fog, Mode = RenderSettings.fogMode, FogColor = RenderSettings.fogColor,
                FogStart = RenderSettings.fogStartDistance, FogEnd = RenderSettings.fogEndDistance
            };
            if (sun != null)
            {
                sun.color = before.SunColor * weather.light;
                sun.intensity = before.SunIntensity * weather.sun;
            }
            Color around = weather.light * weather.ambient;
            RenderSettings.ambientSkyColor = before.Sky * around;
            RenderSettings.ambientEquatorColor = before.Equator * around;
            RenderSettings.ambientGroundColor = before.Ground * around;
            RenderSettings.reflectionIntensity = Mathf.Clamp01(before.Reflections * weather.ambient);
            if (weather.plainSky)
            {
                // Without a picture the camera fills the sky with its own color.
                RenderSettings.skybox = null;
                PaintSky();
            }
            if (weather.fog)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = weather.skyColor;
                RenderSettings.fogStartDistance = weather.fogMeters.x;
                RenderSettings.fogEndDistance = Mathf.Max(weather.fogMeters.y, weather.fogMeters.x + 1f);
            }
            gravityBefore = Physics.gravity;
            Physics.gravity = gravityBefore * weather.gravity;
            Debug.Log($"[DreamMovers] dream weather: {weather.name}");
        }

        /// <summary>The camera may be a new one.</summary>
        void PaintSky()
        {
            if (shown != null && shown.plainSky && DMViewCamera.Instance != null)
            {
                DMViewCamera.Instance.Camera.backgroundColor = shown.skyColor;
            }
        }

        void Clear(Scene active)
        {
            if (shown == null)
            {
                return;
            }
            shown = null;
            Physics.gravity = gravityBefore;
            // Another scene brought its own light and fog along.
            if (active != scene)
            {
                return;
            }
            if (before.Sun != null)
            {
                before.Sun.color = before.SunColor;
                before.Sun.intensity = before.SunIntensity;
            }
            RenderSettings.ambientSkyColor = before.Sky;
            RenderSettings.ambientEquatorColor = before.Equator;
            RenderSettings.ambientGroundColor = before.Ground;
            RenderSettings.reflectionIntensity = before.Reflections;
            RenderSettings.skybox = before.Skybox;
            RenderSettings.fog = before.Fog;
            RenderSettings.fogMode = before.Mode;
            RenderSettings.fogColor = before.FogColor;
            RenderSettings.fogStartDistance = before.FogStart;
            RenderSettings.fogEndDistance = before.FogEnd;
        }

        static Light SunOf(Scene active)
        {
            foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type == LightType.Directional && light.gameObject.scene == active)
                {
                    return light;
                }
            }
            return null;
        }
    }
}
