using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DreamMovers
{
    /// <summary>The picture on the result screen: everyone who was in the dream side by side, those who fell lying down.</summary>
    public sealed class DMGroupPhoto : IDisposable
    {
        const float Standing = 0.75f;
        const float Lying = 1.35f;

        static readonly Vector3 Studio = new Vector3(60f, -400f, 0f);
        static readonly Color Rug = new Color(0.93f, 0.71f, 0.2f);

        readonly RenderTexture picture;

        public RenderTexture Picture => picture;

        public DMGroupPhoto(int width, int height)
        {
            picture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "GroupPhoto", antiAliasing = 4 };
            picture.Create();
        }

        /// <summary>There from the next frame on. Nothing on a machine without graphics.</summary>
        public void Take(IReadOnlyList<(DMLook Look, bool Fell)> people)
        {
            if (people.Count == 0 || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return;
            }
            var studio = new GameObject("GroupPhotoStudio");
            studio.transform.position = Studio;
            float width = 0f;
            foreach ((DMLook _, bool fell) in people)
            {
                width += fell ? Lying : Standing;
            }
            float x = -width * 0.5f;
            foreach ((DMLook look, bool fell) in people)
            {
                float room = fell ? Lying : Standing;
                Transform place = new GameObject("Place").transform;
                place.SetParent(studio.transform, false);
                place.localPosition = Vector3.right * (x + room * 0.5f);
                x += room;
                var figure = new DMLookFigure(place);
                figure.Dress(look);
                if (fell)
                {
                    figure.LieDown();
                }
                else
                {
                    figure.Spin(0f);
                }
            }
            DMShapes.AddPart(studio.transform, "Rug", DMShape.Cylinder, new Vector3(0f, -0.02f, 0f), new Vector3(width + 1.2f, 0.03f, 1.8f), Rug, 0.9f);

            Camera camera = DMCosmeticPhotos.Eye(studio.transform, picture, 30f);
            float wide = (width + 0.7f) * 0.5f / (Mathf.Tan(15f * Mathf.Deg2Rad) * picture.width / picture.height);
            float distance = Mathf.Max(wide, 3.6f);
            camera.transform.localPosition = new Vector3(0f, 0.65f + distance * 0.14f, -distance);
            camera.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            camera.farClipPlane = distance + 4f;
            DMCosmeticPhotos.Shoot(studio, camera);
        }

        public void Dispose()
        {
            picture.Release();
            UnityEngine.Object.Destroy(picture);
        }
    }
}
