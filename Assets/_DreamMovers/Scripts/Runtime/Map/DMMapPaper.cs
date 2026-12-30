using UnityEngine;

namespace DreamMovers
{
    /// <summary>A sheet of pixels over a piece of the world, to draw a plan on in meters.</summary>
    public class DMMapPaper
    {
        readonly Color32[] pixels;
        readonly float scaleX;
        readonly float scaleY;

        public Rect Area { get; }
        public int Width { get; }
        public int Height { get; }

        public DMMapPaper(Rect area, float pixelsPerMeter, Color paper)
        {
            Area = area;
            Width = Mathf.Max(1, Mathf.CeilToInt(area.width * pixelsPerMeter));
            Height = Mathf.Max(1, Mathf.CeilToInt(area.height * pixelsPerMeter));
            scaleX = Width / area.width;
            scaleY = Height / area.height;
            pixels = new Color32[Width * Height];
            Fill(area, paper);
        }

        /// <summary>At least a pixel wide, so that a thin wall never vanishes.</summary>
        public void Fill(Rect world, Color32 color)
        {
            int fromX = Mathf.Clamp(Mathf.RoundToInt((world.xMin - Area.xMin) * scaleX), 0, Width - 1);
            int fromY = Mathf.Clamp(Mathf.RoundToInt((world.yMin - Area.yMin) * scaleY), 0, Height - 1);
            int toX = Mathf.Clamp(Mathf.RoundToInt((world.xMax - Area.xMin) * scaleX), fromX + 1, Width);
            int toY = Mathf.Clamp(Mathf.RoundToInt((world.yMax - Area.yMin) * scaleY), fromY + 1, Height);
            for (int y = fromY; y < toY; y++)
            {
                System.Array.Fill(pixels, color, y * Width + fromX, toX - fromX);
            }
        }

        public Color32 At(Vector3 world)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt((world.x - Area.xMin) * scaleX), 0, Width - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt((world.z - Area.yMin) * scaleY), 0, Height - 1);
            return pixels[y * Width + x];
        }

        /// <summary>Whoever asks for it destroys it.</summary>
        /// <param name="final">It is never drawn on again: the copy in main memory goes, and it gets smaller ones for the distance.</param>
        public Texture2D ToTexture(bool final)
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, final) { name = "Map", wrapMode = TextureWrapMode.Clamp, filterMode = final ? FilterMode.Trilinear : FilterMode.Bilinear };
            texture.SetPixels32(pixels);
            texture.Apply(final, final);
            return texture;
        }

        public void Onto(Texture2D texture)
        {
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }
    }
}
