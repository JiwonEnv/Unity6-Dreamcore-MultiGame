using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DreamMovers
{
    /// <summary>A picture of each antique for the screens, taken of its own look the first time it is asked for, like <see cref="DMCosmeticPhotos"/>.</summary>
    public static class DMAntiquePhotos
    {
        const int Pixels = 192;
        const float RoomBetween = 30f;
        const float FieldOfView = 20f;

        static readonly Vector3 Studio = new Vector3(0f, -520f, 0f);
        static readonly Dictionary<DMValuableData, RenderTexture> Taken = new Dictionary<DMValuableData, RenderTexture>();
        static int taken;

        /// <summary>There from the next frame on. Null on a machine without graphics.</summary>
        public static RenderTexture Of(DMValuableData antique)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return null;
            }
            if (Taken.TryGetValue(antique, out RenderTexture photo) && photo != null && photo.IsCreated())
            {
                return photo;
            }
            if (photo == null)
            {
                photo = new RenderTexture(Pixels, Pixels, 24, RenderTextureFormat.ARGB32) { name = $"Photo {antique.name}", antiAliasing = 4 };
                photo.Create();
                Taken[antique] = photo;
            }
            Take(antique, photo);
            return photo;
        }

        static void Take(DMValuableData antique, RenderTexture photo)
        {
            var studio = new GameObject($"AntiqueStudio {antique.name}");
            // Each a room of its own, so all can be taken in the same frame.
            studio.transform.position = Studio + Vector3.left * RoomBetween * (taken++ % 64);
            // As big as each other in the picture, whatever they measure.
            Vector3 size = antique.size / antique.size.magnitude;
            DMShapes.AddPart(studio.transform, "Look", antique.shape, Vector3.zero, size, antique.tint, antique.roughness, antique.metallic);
            Quaternion towards = Quaternion.Euler(18f, 215f, 0f);
            Camera camera = DMCosmeticPhotos.Eye(studio.transform, photo, FieldOfView);
            float distance = 0.5f / Mathf.Sin(FieldOfView * 0.5f * Mathf.Deg2Rad);
            camera.transform.SetPositionAndRotation(studio.transform.position - towards * Vector3.forward * distance, towards);
            DMCosmeticPhotos.Shoot(studio, camera);
        }
    }
}
