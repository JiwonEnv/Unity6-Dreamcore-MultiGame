using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>What the mirror shows: this player's doll in what it wears now, turning, drawn into a picture for the screen.</summary>
    public sealed class DMDollMirror : IDisposable
    {
        const float TurnSpeed = 40f;

        readonly GameObject stage;
        readonly DMLookFigure figure;
        readonly RenderTexture picture;
        float yaw;

        public RenderTexture Picture => picture;

        public DMDollMirror(int width, int height)
        {
            picture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "DollMirror", antiAliasing = 4 };
            picture.Create();
            stage = new GameObject("DollMirror");
            stage.transform.position = new Vector3(20f, -400f, 0f);
            figure = new DMLookFigure(stage.transform);
            Camera camera = DMCosmeticPhotos.Eye(stage.transform, picture, 28f);
            camera.transform.localPosition = new Vector3(0f, 0.85f, -3.7f);
            camera.transform.localRotation = Quaternion.Euler(1.5f, 0f, 0f);
            camera.enabled = true;
        }

        public void Tick(DMLook look)
        {
            figure.Dress(look);
            yaw += TurnSpeed * Time.unscaledDeltaTime;
            figure.Spin(yaw);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(stage);
            picture.Release();
            UnityEngine.Object.Destroy(picture);
        }
    }
}
