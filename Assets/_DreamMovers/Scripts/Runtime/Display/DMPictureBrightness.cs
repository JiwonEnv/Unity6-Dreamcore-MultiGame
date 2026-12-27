using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DreamMovers
{
    /// <summary>
    /// The player's brightness: lifts or lowers the dark parts of the whole picture, not the UI. At the default nothing is
    /// touched, so the game looks (and costs) exactly as it was made. A picture made into a texture stays as it is, too.
    /// </summary>
    public static class DMPictureBrightness
    {
        /// <summary>Above every volume of the scenes.</summary>
        const float Priority = 1000f;

        static Volume volume;
        static LiftGammaGain picture;
        /// <summary>What else effects on the picture would bring along, set to nothing.</summary>
        static readonly List<VolumeComponent> Nothing = new List<VolumeComponent>();
        /// <summary>The camera that had no effects until this needed one.</summary>
        static Camera switchedOn;

        /// <summary>1 = as made.</summary>
        public static float Shown { get; private set; } = 1f;
        /// <summary>Something is added to the picture right now.</summary>
        public static bool IsActing => volume != null && volume.enabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            volume = null;
            picture = null;
            Nothing.Clear();
            switchedOn = null;
            Shown = 1f;
            RenderPipelineManager.beginContextRendering -= LetCamerasShowIt;
        }

        /// <summary>How a color of the game looks at this brightness, for showing it on the UI.</summary>
        public static Color Seen(Color made, float brightness)
        {
            Color light = made.linear;
            float power = 1f / Mathf.Max(brightness, 0.01f);
            return new Color(Mathf.Pow(light.r, power), Mathf.Pow(light.g, power), Mathf.Pow(light.b, power), made.a).gamma;
        }

        public static void Apply(float brightness)
        {
            RenderPipelineManager.beginContextRendering -= LetCamerasShowIt;
            Shown = brightness;
            bool changed = !Mathf.Approximately(brightness, 1f);
            if (volume == null)
            {
                if (!changed)
                {
                    return;
                }
                Create();
            }
            volume.enabled = changed;
            // The effect counts from 0.
            picture.gamma.Override(new Vector4(1f, 1f, 1f, brightness - 1f));
            if (changed)
            {
                RenderPipelineManager.beginContextRendering += LetCamerasShowIt;
            }
        }

        static void Create()
        {
            var holder = new GameObject("Brightness");
            Object.DontDestroyOnLoad(holder);
            volume = holder.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = Priority;
            picture = volume.profile.Add<LiftGammaGain>();
            Nothing.Clear();
            Tonemapping tones = volume.profile.Add<Tonemapping>();
            tones.mode.Override(TonemappingMode.None);
            Bloom bloom = volume.profile.Add<Bloom>();
            bloom.intensity.Override(0f);
            Vignette edges = volume.profile.Add<Vignette>();
            edges.intensity.Override(0f);
            Nothing.AddRange(new VolumeComponent[] { tones, bloom, edges });
        }

        /// <summary>
        /// The game's camera draws without effects on the picture as long as nobody needs one. One that does have its own
        /// (tones, glow) keeps them; one switched on here gets the brightness and nothing else.
        /// </summary>
        static void LetCamerasShowIt(ScriptableRenderContext context, List<Camera> cameras)
        {
            foreach (Camera camera in cameras)
            {
                if (camera.cameraType != CameraType.Game || camera.targetTexture != null)
                {
                    continue;
                }
                UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
                if (!data.renderPostProcessing)
                {
                    data.renderPostProcessing = true;
                    switchedOn = camera;
                }
                foreach (VolumeComponent effect in Nothing)
                {
                    effect.active = camera == switchedOn;
                }
            }
        }
    }
}
