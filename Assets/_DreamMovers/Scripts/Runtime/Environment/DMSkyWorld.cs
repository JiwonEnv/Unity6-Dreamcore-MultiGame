using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DreamMovers
{
    /// <summary>
    /// Applies a DMSkySettings at a time of day to the scene: sky material, sky object lights, ambient light, fog,
    /// cloud colours (shader globals) and a post-processing volume. Runs in edit mode too, so dragging
    /// Time Of Day in the inspector previews the sky. One per scene (it owns RenderSettings and the globals).
    /// Structure follows the pixel-background template's environment core: profiles -> one state -> drivers.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class DMSkyWorld : MonoBehaviour
    {
        [Tooltip("시각별 프로필과 천체를 담은 설정 에셋")] public DMSkySettings settings;
        [Tooltip("지금 시각 (0 ~ 24). 끌어서 시간대를 바꿔 봅니다"), Range(0f, 24f)] public float timeOfDay = 19f;
        [Tooltip("플레이 중 시간이 흐르는 속도 (게임 시간 시 / 실제 초). 0이면 멈춤")] public float hoursPerSecond;

        [Header("연결 (프리팹에 이미 연결됨)")]
        public Material skyMaterial;
        [Tooltip("천체 순서대로의 방향광. 빛을 내는 천체만 씁니다")] public Light[] bodyLights = new Light[DMSkySettings.MaxBodies];
        [Tooltip("카메라를 따라 움직일 구름 바다 묶음")] public Transform followRoot;
        [Tooltip("비우면 Main Camera를 따라갑니다")] public Transform followTarget;
        [Tooltip("따라갈 때 이만큼 칸 단위로 움직입니다 (m)")] public float followSnap = 4f;
        public Volume volume;

        static readonly int ZenithId = Shader.PropertyToID("_SkyZenithColor");
        static readonly int MidId = Shader.PropertyToID("_SkyMidColor");
        static readonly int HorizonId = Shader.PropertyToID("_SkyHorizonColor");
        static readonly int BelowId = Shader.PropertyToID("_SkyBelowColor");
        static readonly int MidHeightId = Shader.PropertyToID("_SkyMidHeight");
        static readonly int ExposureId = Shader.PropertyToID("_SkyExposure");
        static readonly int BandColorId = Shader.PropertyToID("_BandColor");
        static readonly int BandIntensityId = Shader.PropertyToID("_BandIntensity");
        static readonly int BandWidthId = Shader.PropertyToID("_BandWidth");
        static readonly int BandFocusId = Shader.PropertyToID("_BandFocus");
        static readonly int StarIntensityId = Shader.PropertyToID("_StarIntensity");
        static readonly int StreakColorId = Shader.PropertyToID("_StreakColor");
        static readonly int StreakAmountId = Shader.PropertyToID("_StreakAmount");
        static readonly int StreakCoverId = Shader.PropertyToID("_StreakCover");
        static readonly int BodyDirId = Shader.PropertyToID("_DMBodyDir");
        static readonly int BodyColorId = Shader.PropertyToID("_DMBodyColor");
        static readonly int BodyGlowId = Shader.PropertyToID("_DMBodyGlow");
        static readonly int BodyShapeId = Shader.PropertyToID("_DMBodyShape");
        static readonly int BodyCountId = Shader.PropertyToID("_DMBodyCount");
        static readonly int BandFocusDirId = Shader.PropertyToID("_DMBandFocusDir");
        static readonly int CloudLitId = Shader.PropertyToID("_DMCloudLit");
        static readonly int CloudShadeId = Shader.PropertyToID("_DMCloudShade");
        static readonly int CloudRimId = Shader.PropertyToID("_DMCloudRim");
        static readonly int MoteColorId = Shader.PropertyToID("_DMMoteColor");

        readonly Vector4[] bodyDir = new Vector4[DMSkySettings.MaxBodies];
        readonly Vector4[] bodyColor = new Vector4[DMSkySettings.MaxBodies];
        readonly Vector4[] bodyGlow = new Vector4[DMSkySettings.MaxBodies];
        readonly Vector4[] bodyShape = new Vector4[DMSkySettings.MaxBodies];

        // The look is driven from the profiles only, so the volume profile is made at run time and never saved.
        VolumeProfile runtimeProfile;
        Bloom bloom;
        ColorAdjustments colorAdjustments;
        Vignette vignette;
        Tonemapping tonemapping;

        /// <summary>The look applied last (after blending).</summary>
        public DMSkyLook CurrentLook { get; private set; }

        void OnEnable()
        {
            DMSkyTimeProfile.Changed += Apply;
            CreateVolumeProfile();
            Apply();
        }

        void OnDisable()
        {
            DMSkyTimeProfile.Changed -= Apply;
            if (volume != null && volume.sharedProfile == runtimeProfile)
            {
                volume.sharedProfile = null;
            }
            if (runtimeProfile != null)
            {
                DestroyImmediate(runtimeProfile);
                runtimeProfile = null;
            }
        }

        void OnValidate() => Apply();

        void Update()
        {
            if (Application.isPlaying && hoursPerSecond != 0f)
            {
                timeOfDay = Mathf.Repeat(timeOfDay + hoursPerSecond * Time.deltaTime, 24f);
                Apply();
            }
        }

        void LateUpdate() => Follow();

        /// <summary>Re-reads the connections (after setting them from code) and applies.</summary>
        public void Refresh()
        {
            CreateVolumeProfile();
            Apply();
            Follow();
        }

        /// <summary>Sets the time of day (0..24) and applies it at once.</summary>
        public void SetTime(float hour)
        {
            timeOfDay = Mathf.Repeat(hour, 24f);
            Apply();
        }

        /// <summary>Moves the cloud sea under the camera (snapped, the cloud pattern itself is in world space).</summary>
        public void Follow()
        {
            if (followRoot == null)
            {
                return;
            }
            Transform target = followTarget;
            if (target == null && Camera.main != null)
            {
                target = Camera.main.transform;
            }
            if (target == null)
            {
                return;
            }
            float snap = Mathf.Max(followSnap, 0.01f);
            Vector3 p = followRoot.position;
            p.x = Mathf.Round(target.position.x / snap) * snap;
            p.z = Mathf.Round(target.position.z / snap) * snap;
            followRoot.position = p;
        }

        void CreateVolumeProfile()
        {
            if (volume == null || runtimeProfile != null)
            {
                return;
            }
            runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            runtimeProfile.name = "DMSkyWorld (runtime)";
            runtimeProfile.hideFlags = HideFlags.DontSave;
            bloom = runtimeProfile.Add<Bloom>(true);
            colorAdjustments = runtimeProfile.Add<ColorAdjustments>(true);
            vignette = runtimeProfile.Add<Vignette>(true);
            tonemapping = runtimeProfile.Add<Tonemapping>(true);
            volume.sharedProfile = runtimeProfile;
        }

        /// <summary>Evaluates the settings at the current time and pushes everything to the scene.</summary>
        public void Apply()
        {
            if (settings == null || !settings.Evaluate(timeOfDay, out DMSkyLook look))
            {
                return;
            }
            CurrentLook = look;
            ApplySkyMaterial(look);
            Light sun = ApplyBodies(look);
            ApplyRenderSettings(look, sun);
            Shader.SetGlobalColor(CloudLitId, look.cloudLit);
            Shader.SetGlobalColor(CloudShadeId, look.cloudShade);
            Shader.SetGlobalColor(CloudRimId, look.cloudRim);
            Shader.SetGlobalColor(MoteColorId, look.moteColor);
            ApplyVolume(look);
        }

        void ApplySkyMaterial(in DMSkyLook look)
        {
            if (skyMaterial == null)
            {
                return;
            }
            skyMaterial.SetColor(ZenithId, look.zenith);
            skyMaterial.SetColor(MidId, look.mid);
            skyMaterial.SetColor(HorizonId, look.horizon);
            skyMaterial.SetColor(BelowId, look.below);
            skyMaterial.SetFloat(MidHeightId, look.midHeight);
            skyMaterial.SetFloat(ExposureId, look.exposure);
            skyMaterial.SetColor(BandColorId, look.bandColor);
            skyMaterial.SetFloat(BandIntensityId, look.bandIntensity);
            skyMaterial.SetFloat(BandWidthId, look.bandWidth);
            skyMaterial.SetFloat(BandFocusId, look.bandFocus);
            skyMaterial.SetFloat(StarIntensityId, look.starIntensity);
            skyMaterial.SetColor(StreakColorId, look.streakColor);
            skyMaterial.SetFloat(StreakAmountId, look.streakAmount);
            skyMaterial.SetFloat(StreakCoverId, look.streakCover);
        }

        /// <summary>Sky object discs and their lights. Returns the brightest light (for RenderSettings.sun).</summary>
        Light ApplyBodies(in DMSkyLook look)
        {
            int count = Mathf.Min(settings.bodies.Count, DMSkySettings.MaxBodies);
            Light brightest = null;
            float brightestIntensity = 0f;
            Vector4 focus = Vector4.zero;
            for (int i = 0; i < DMSkySettings.MaxBodies; i++)
            {
                DMSkyBody body = i < count ? settings.bodies[i] : null;
                Light light = bodyLights != null && i < bodyLights.Length ? bodyLights[i] : null;
                if (body == null)
                {
                    bodyDir[i] = Vector4.zero;
                    if (light != null)
                    {
                        light.enabled = false;
                    }
                    continue;
                }
                Vector3 dir = body.Evaluate(timeOfDay, out float elevation, out float visibility);
                // Vectors are not colour-converted like SetColor: convert sRGB to linear here (STEP 5 lesson).
                Color disc = body.discColor.linear;
                Color glow = body.glowColor.linear * body.glowIntensity;
                bodyDir[i] = new Vector4(dir.x, dir.y, dir.z, visibility);
                bodyColor[i] = new Vector4(disc.r, disc.g, disc.b, body.radius * Mathf.Deg2Rad);
                bodyGlow[i] = new Vector4(glow.r, glow.g, glow.b, body.glowSize * Mathf.Deg2Rad);
                bodyShape[i] = new Vector4(body.edgeSoftness, body.faceShading, 0f, 0f);

                float intensity = body.LightAt(elevation, visibility);
                if (light != null)
                {
                    light.enabled = intensity > 0.001f;
                    light.transform.rotation = Quaternion.LookRotation(-dir);
                    light.color = body.lightColor;
                    light.intensity = intensity;
                    light.shadows = body.shadows;
                }
                if (intensity > brightestIntensity)
                {
                    brightestIntensity = intensity;
                    brightest = light;
                    focus = new Vector4(dir.x, dir.y, dir.z, Mathf.Clamp01(visibility));
                }
            }
            if (skyMaterial != null)
            {
                skyMaterial.SetVectorArray(BodyDirId, bodyDir);
                skyMaterial.SetVectorArray(BodyColorId, bodyColor);
                skyMaterial.SetVectorArray(BodyGlowId, bodyGlow);
                skyMaterial.SetVectorArray(BodyShapeId, bodyShape);
                skyMaterial.SetFloat(BodyCountId, count);
                skyMaterial.SetVector(BandFocusDirId, focus);
            }
            return brightest;
        }

        void ApplyRenderSettings(in DMSkyLook look, Light sun)
        {
            if (skyMaterial != null)
            {
                RenderSettings.skybox = skyMaterial;
            }
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = look.ambientSky;
            RenderSettings.ambientEquatorColor = look.ambientEquator;
            RenderSettings.ambientGroundColor = look.ambientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = look.fogColor;
            RenderSettings.fogStartDistance = look.fogStart;
            RenderSettings.fogEndDistance = Mathf.Max(look.fogEnd, look.fogStart + 1f);
        }

        void ApplyVolume(in DMSkyLook look)
        {
            // Made in OnEnable / Refresh only (not here: Apply also runs from OnValidate).
            if (runtimeProfile == null)
            {
                return;
            }
            bloom.intensity.Override(look.bloomIntensity);
            bloom.threshold.Override(look.bloomThreshold);
            bloom.tint.Override(look.bloomTint);
            colorAdjustments.postExposure.Override(look.postExposure);
            colorAdjustments.contrast.Override(look.contrast);
            colorAdjustments.saturation.Override(look.saturation);
            colorAdjustments.colorFilter.Override(look.colorFilter);
            vignette.intensity.Override(look.vignette);
            vignette.color.Override(look.vignetteColor);
            tonemapping.mode.Override(settings.tonemapping);
        }
    }
}
