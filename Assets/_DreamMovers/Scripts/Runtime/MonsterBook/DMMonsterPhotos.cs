using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace DreamMovers
{
    /// <summary>A picture of each monster for the notebook, taken of its own prefab the first time it is asked for. A new model brings its new picture along.</summary>
    public static class DMMonsterPhotos
    {
        const int Wide = 480;
        const int High = 640;
        const float RoomBetween = 30f;
        const float FieldOfView = 20f;

        static readonly Vector3 Studio = new Vector3(0f, -460f, 0f);
        static readonly Dictionary<DMMonsterPage, RenderTexture> Taken = new Dictionary<DMMonsterPage, RenderTexture>();
        static int taken;

        /// <summary>There from the next frame on. Null on a machine without graphics, or for a page without a monster.</summary>
        public static RenderTexture Of(DMMonsterPage page)
        {
            if (page.monster == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return null;
            }
            if (Taken.TryGetValue(page, out RenderTexture photo) && photo != null && photo.IsCreated())
            {
                return photo;
            }
            if (photo == null)
            {
                photo = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32) { name = $"Photo {page.name}", antiAliasing = 4 };
                photo.Create();
                Taken[page] = photo;
            }
            Take(page.monster, photo);
            return photo;
        }

        static void Take(DMMonster monster, RenderTexture photo)
        {
            var studio = new GameObject($"MonsterStudio {monster.name}");
            // Each a room of its own, so several can be taken in the same frame.
            studio.transform.position = Studio + Vector3.left * RoomBetween * (taken++ % 64);
            studio.SetActive(false);
            DMMonster model = Object.Instantiate(monster, studio.transform);
            // There is no floor to walk on here; it only stands for the picture.
            model.GetComponent<NavMeshAgent>().enabled = false;
            studio.SetActive(true);

            var bounds = new Bounds(studio.transform.position + Vector3.up * monster.Height * 0.5f, Vector3.zero);
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
            {
                bounds.Encapsulate(part.bounds);
            }
            Quaternion towards = Quaternion.Euler(6f, 205f, 0f);
            Camera camera = DMCosmeticPhotos.Eye(studio.transform, photo, FieldOfView);
            float distance = Distance(bounds, towards);
            camera.transform.SetPositionAndRotation(bounds.center - towards * Vector3.forward * distance, towards);
            camera.farClipPlane = distance * 2f;
            // The lamp is made for things held in a hand: as bright on something this far away.
            Light lamp = camera.GetComponentInChildren<Light>();
            lamp.range = distance * 4f;
            lamp.intensity *= distance * distance * 0.25f;
            DMCosmeticPhotos.Shoot(studio, camera);
        }

        /// <summary>As near as it can be with every corner of the body in the picture, and a little room around it.</summary>
        static float Distance(Bounds bounds, Quaternion towards)
        {
            const float Room = 1.06f;
            float up = Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
            float side = up * Wide / High;
            float distance = 0f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = Vector3.Scale(bounds.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) * 0.5f - 1));
                Vector3 seen = Quaternion.Inverse(towards) * corner;
                distance = Mathf.Max(distance, Mathf.Max(Mathf.Abs(seen.x) / side, Mathf.Abs(seen.y) / up) * Room - seen.z);
            }
            return distance;
        }
    }
}
