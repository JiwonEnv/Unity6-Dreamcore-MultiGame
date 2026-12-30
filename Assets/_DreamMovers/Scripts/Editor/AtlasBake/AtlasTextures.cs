using System.IO;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// The pixel work of atlas baking, done on the CPU so it needs no graphics device and gives the same bytes every time.
    /// Sources are read from their files, not from the imported textures, so import settings and compression never touch
    /// the result.
    /// </summary>
    public static class AtlasTextures
    {
        /// <summary>The texture's file as it is on disk (PNG or JPG), unconverted. Null when it cannot be read that way.</summary>
        public static Texture2D ReadFile(Texture2D asset)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            if (!CanRead(path))
            {
                return null;
            }
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                Object.DestroyImmediate(texture);
                return null;
            }
            return texture;
        }

        public static bool CanRead(string path)
        {
            string extension = Path.GetExtension(path).ToLowerInvariant();
            return File.Exists(path) && (extension == ".png" || extension == ".jpg" || extension == ".jpeg");
        }

        /// <summary>
        /// Shrinks (or grows) a picture to size × size. Each new pixel is the plain average of the old pixels it covers,
        /// so going from 1024 to 256 keeps every texel's share instead of skipping three in four.
        /// </summary>
        public static Color32[] Resize(Color32[] source, int width, int height, int size)
        {
            var result = new Color32[size * size];
            float stepX = width / (float)size;
            float stepY = height / (float)size;
            for (int y = 0; y < size; y++)
            {
                int y0 = Mathf.Min(height - 1, Mathf.FloorToInt(y * stepY));
                int y1 = Mathf.Clamp(Mathf.CeilToInt((y + 1) * stepY), y0 + 1, height);
                for (int x = 0; x < size; x++)
                {
                    int x0 = Mathf.Min(width - 1, Mathf.FloorToInt(x * stepX));
                    int x1 = Mathf.Clamp(Mathf.CeilToInt((x + 1) * stepX), x0 + 1, width);
                    int r = 0, g = 0, b = 0, a = 0;
                    for (int sy = y0; sy < y1; sy++)
                    {
                        for (int sx = x0; sx < x1; sx++)
                        {
                            Color32 c = source[sy * width + sx];
                            r += c.r;
                            g += c.g;
                            b += c.b;
                            a += c.a;
                        }
                    }
                    int count = (y1 - y0) * (x1 - x0);
                    result[y * size + x] = new Color32((byte)(r / count), (byte)(g / count), (byte)(b / count), (byte)(a / count));
                }
            }
            return result;
        }

        /// <summary>
        /// Writes a picture of side inner into its tile of an atlas side pixels wide, leaving gutter pixels on every edge, and fills the gutter with the
        /// nearest edge pixel so smaller mipmaps blend into the model's own colour, not the neighbour's.
        /// </summary>
        public static void Place(Color32[] atlas, int side, RectInt tile, int gutter, Color32[] picture, int inner)
        {
            for (int ty = 0; ty < tile.height; ty++)
            {
                int py = Mathf.Clamp(ty - gutter, 0, inner - 1);
                int row = (tile.y + ty) * side + tile.x;
                for (int tx = 0; tx < tile.width; tx++)
                {
                    int px = Mathf.Clamp(tx - gutter, 0, inner - 1);
                    atlas[row + tx] = picture[py * inner + px];
                }
            }
        }

        /// <summary>Puts each pixel's smoothness (the alpha of a metal-smooth map) into the colour's alpha.</summary>
        public static void SmoothnessIntoAlpha(Color32[] color, Color32[] metalSmooth)
        {
            for (int i = 0; i < color.Length; i++)
            {
                color[i].a = metalSmooth != null ? metalSmooth[i].a : (byte)255;
            }
        }

        public static Color32[] Filled(int count, Color32 colour)
        {
            var pixels = new Color32[count];
            for (int i = 0; i < count; i++)
            {
                pixels[i] = colour;
            }
            return pixels;
        }

        /// <summary>The picture of a tile: the source file shrunk to the inner size, or a flat colour when there is none.</summary>
        public static Color32[] Picture(Texture2D asset, int inner, Color32 missing)
        {
            Texture2D file = asset != null ? ReadFile(asset) : null;
            if (file == null)
            {
                return Filled(inner * inner, missing);
            }
            Color32[] pixels = Resize(file.GetPixels32(), file.width, file.height, inner);
            Object.DestroyImmediate(file);
            return pixels;
        }

        /// <summary>Saves the atlas as a PNG and sets how Unity imports it.</summary>
        public static Texture2D Save(string path, Color32[] pixels, Vector2Int size, Kind kind)
        {
            var texture = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false, true);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = kind == Kind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = kind == Kind.Color || kind == Kind.ColorNoAlpha;
            // With no alpha in use the colour can take BC1, half the size of BC7. "Compressed HQ" would still pick BC7
            // for it, so that one gets plain "Compressed".
            bool noAlpha = kind == Kind.ColorNoAlpha;
            importer.alphaSource = noAlpha ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = Mathf.Max(32, Mathf.Max(size.x, size.y));
            importer.textureCompression = noAlpha ? TextureImporterCompression.Compressed : TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public enum Kind
        {
            /// <summary>Colour, with smoothness in the alpha.</summary>
            Color,
            /// <summary>Colour only (the smoothness is in its own map).</summary>
            ColorNoAlpha,
            /// <summary>Metal in red, smoothness in alpha.</summary>
            MetalSmooth,
            Normal
        }
    }
}
