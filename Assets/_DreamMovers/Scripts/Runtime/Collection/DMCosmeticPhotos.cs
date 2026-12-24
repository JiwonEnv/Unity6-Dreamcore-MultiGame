using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DreamMovers
{
    /// <summary>
    /// Small pictures of cosmetics for the screens, taken of their placeholder shapes the first time each is asked for, so
    /// nobody has to draw an icon. Tinted dark they are the silhouettes of what is still missing.
    /// </summary>
    public static class DMCosmeticPhotos
    {
        const int Pixels = 192;
        const float RoomBetween = 30f;

        /// <summary>Far below every scene.</summary>
        static readonly Vector3 Studio = new Vector3(0f, -400f, 0f);

        static readonly Dictionary<DMCosmetic, RenderTexture> Taken = new Dictionary<DMCosmetic, RenderTexture>();

        static int taken;

        /// <summary>There from the next frame on. Null on a machine without graphics.</summary>
        public static RenderTexture Of(DMCosmetic cosmetic)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return null;
            }
            if (Taken.TryGetValue(cosmetic, out RenderTexture photo) && photo != null && photo.IsCreated())
            {
                return photo;
            }
            if (photo == null)
            {
                photo = new RenderTexture(Pixels, Pixels, 24, RenderTextureFormat.ARGB32) { name = $"Photo {cosmetic.name}", antiAliasing = 4 };
                photo.Create();
                Taken[cosmetic] = photo;
            }
            Take(cosmetic, photo);
            return photo;
        }

        static void Take(DMCosmetic cosmetic, RenderTexture photo)
        {
            var studio = new GameObject($"CosmeticStudio {cosmetic.name}");
            // Each a room of its own, so several can be taken in the same frame.
            studio.transform.position = Studio + Vector3.left * RoomBetween * (taken++ % 64);
            Bounds bounds = new DMLookFigure(studio.transform).ShowOnly(cosmetic, DMWardrobeData.Current.colors[Mathf.Min(DMMyLook.Worn.color, DMWardrobeData.Current.colors.Count - 1)]);
            // Things on the back are best seen from behind.
            bool behind = bounds.center.z < studio.transform.position.z - 0.15f;
            Quaternion towards = Quaternion.Euler(12f, behind ? 25f : 205f, 0f);
            Camera camera = Eye(studio.transform, photo, 20f);
            float distance = bounds.extents.magnitude / Mathf.Sin(10f * Mathf.Deg2Rad);
            camera.transform.SetPositionAndRotation(bounds.center - towards * Vector3.forward * distance, towards);
            camera.farClipPlane = distance * 2f;
            Shoot(studio, camera);
        }

        /// <summary>One picture, drawn with this frame like any camera's; then the studio is packed up again.</summary>
        public static void Shoot(GameObject studio, Camera camera)
        {
            void PackUp(ScriptableRenderContext context, Camera drawn)
            {
                // Closed by a scene change before it was drawn: nothing left to pack up.
                if (camera != null && drawn != camera)
                {
                    return;
                }
                RenderPipelineManager.endCameraRendering -= PackUp;
                if (camera != null)
                {
                    // Lets go of the photo first: a camera taken away while it holds one leaves it empty.
                    camera.enabled = false;
                    camera.targetTexture = null;
                    Object.Destroy(studio);
                }
            }
            RenderPipelineManager.endCameraRendering += PackUp;
            camera.enabled = true;
        }

        /// <summary>A camera that sees only what is in front of it, on nothing, with a lamp of its own.</summary>
        public static Camera Eye(Transform parent, RenderTexture target, float fieldOfView)
        {
            var eye = new GameObject("Eye", typeof(Camera));
            eye.transform.SetParent(parent, false);
            Camera camera = eye.GetComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            // Keeps the see-through background: the formats for HDR have none.
            camera.allowHDR = false;
            camera.fieldOfView = fieldOfView;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 12f;
            camera.targetTexture = target;
            var lamp = new GameObject("Lamp", typeof(Light)).GetComponent<Light>();
            lamp.transform.SetParent(eye.transform, false);
            lamp.transform.localPosition = new Vector3(-0.8f, 1f, 0f);
            lamp.type = LightType.Point;
            lamp.range = 12f;
            lamp.intensity = 6f;
            lamp.color = new Color(1f, 0.94f, 0.85f);
            return camera;
        }
    }
}
