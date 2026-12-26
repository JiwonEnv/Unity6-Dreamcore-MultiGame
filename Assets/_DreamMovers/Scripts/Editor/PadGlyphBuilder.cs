using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace DreamMovers.Editor
{
    /// <summary>
    /// The gamepad's buttons for use inside texts: makes a font of UI_PadGlyphs.png, one letter for each of
    /// <see cref="DMPadGlyphs.Names"/>. White is drawn, black is cut out; the color is that of the text around it. After
    /// changing the PNG run this again.
    /// A font and not a sprite asset: in Unity 6000.3 one sprite in a text is enough for other texts to stop following
    /// changes of their color (MeshInfo.applySDF is switched off for the sprite and never on again).
    /// </summary>
    public static class PadGlyphBuilder
    {
        const string SheetPath = ProjectFolders.Root + "/Art/UI/UI_PadGlyphs.png";
        /// <summary>UI Toolkit looks for fonts named in a text here.</summary>
        const string Folder = ProjectFolders.Root + "/Resources/Fonts & Materials";
        const string AssetPath = Folder + "/" + DMPadGlyphs.AssetName + ".asset";

        /// <summary>One picture in the atlas (px) and the room around it the edges are kept in.</summary>
        const int Size = 96;
        const int Padding = 8;
        const int Cell = Size + 2 * Padding;
        /// <summary>How large a picture stands in the text: this many of its pixels are one letter height.</summary>
        const float PixelsPerEm = 74f;
        /// <summary>How much of it stands over the line the letters stand on.</summary>
        const float OverTheLine = 0.8f;

        /// <summary>Makes it when it is missing.</summary>
        public static void EnsureExists()
        {
            if (AssetDatabase.LoadAssetAtPath<FontAsset>(AssetPath) == null)
            {
                Build();
            }
        }

        [MenuItem("Dream Movers/게임패드 버튼 그림 다시 만들기")]
        public static void Build()
        {
            var sheet = new Texture2D(2, 2);
            sheet.LoadImage(File.ReadAllBytes(SheetPath));
            Texture2D atlas = Edges(sheet);
            Object.DestroyImmediate(sheet);

            Directory.CreateDirectory(Folder);
            var asset = AssetDatabase.LoadAssetAtPath<FontAsset>(AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<FontAsset>();
                AssetDatabase.CreateAsset(asset, AssetPath);
            }
            foreach (Object part in AssetDatabase.LoadAllAssetsAtPath(AssetPath))
            {
                if (part != asset)
                {
                    Object.DestroyImmediate(part, true);
                }
            }
            AssetDatabase.AddObjectToAsset(atlas, asset);
            var material = new Material(Shader.Find("Hidden/TextCore/Distance Field SSD") ?? Shader.Find("Text/Mobile/Distance Field")) { name = DMPadGlyphs.AssetName + " Material" };
            material.SetTexture("_MainTex", atlas);
            material.SetFloat("_TextureWidth", atlas.width);
            material.SetFloat("_TextureHeight", atlas.height);
            material.SetFloat("_GradientScale", Padding + 1);
            AssetDatabase.AddObjectToAsset(material, asset);

            Set(asset, "m_Version", "1.1.0");
            asset.faceInfo = new FaceInfo
            {
                familyName = DMPadGlyphs.AssetName, styleName = "Regular", pointSize = PixelsPerEm, scale = 1f, lineHeight = PixelsPerEm,
                ascentLine = PixelsPerEm * 0.8f, capLine = PixelsPerEm * 0.7f, meanLine = PixelsPerEm * 0.5f, baseline = 0f, descentLine = -PixelsPerEm * 0.2f,
            };
            Set(asset, "m_AtlasWidth", atlas.width);
            Set(asset, "m_AtlasHeight", atlas.height);
            Set(asset, "m_AtlasPadding", Padding);
            Set(asset, "m_AtlasRenderMode", GlyphRenderMode.SDFAA);
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            asset.isMultiAtlasTexturesEnabled = false;
            asset.atlasTextures = new[] { atlas };
            asset.material = material;
            asset.glyphTable.Clear();
            asset.characterTable.Clear();
            for (int i = 0; i < DMPadGlyphs.Names.Length; i++)
            {
                Vector2Int corner = Corner(i, atlas.height);
                var rect = new GlyphRect(corner.x + Padding, corner.y + Padding, Size, Size);
                var glyph = new Glyph((uint)i + 1, new GlyphMetrics(Size, Size, 0f, Size * OverTheLine, Size), rect, 1f, 0);
                asset.glyphTable.Add(glyph);
                asset.characterTable.Add(new Character((uint)(DMPadGlyphs.FirstLetter + i), asset, glyph));
            }
            asset.ReadFontAssetDefinition();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log($"[DreamMovers] gamepad pictures: {asset.characterTable.Count}, shader {material.shader.name}");
        }

        /// <summary>Lower left corner of a picture's place: rows from the top, textures begin at the bottom.</summary>
        static Vector2Int Corner(int index, int height) =>
            new Vector2Int(index % DMPadGlyphs.Columns * Cell, height - (index / DMPadGlyphs.Columns + 1) * Cell);

        /// <summary>For each place how far it is to the nearest edge, as fonts keep their letters: sharp at every size.</summary>
        static Texture2D Edges(Texture2D sheet)
        {
            int from = sheet.width / DMPadGlyphs.Columns;
            float step = (float)from / Size;
            int reach = Mathf.CeilToInt((Padding + 1) * step);
            Color32[] pixels = sheet.GetPixels32();
            var atlas = new Texture2D(1024, 512, TextureFormat.Alpha8, false) { name = DMPadGlyphs.AssetName + " Atlas" };
            var values = new byte[atlas.width * atlas.height];
            for (int i = 0; i < DMPadGlyphs.Names.Length; i++)
            {
                int left = i % DMPadGlyphs.Columns * from;
                int bottom = sheet.height - (i / DMPadGlyphs.Columns + 1) * from;
                Vector2Int corner = Corner(i, atlas.height);
                bool Filled(int x, int y) => x >= 0 && y >= 0 && x < from && y < from && pixels[(bottom + y) * sheet.width + left + x].r > 127;
                for (int y = 0; y < Cell; y++)
                {
                    for (int x = 0; x < Cell; x++)
                    {
                        float atX = (x - Padding + 0.5f) * step - 0.5f;
                        float atY = (y - Padding + 0.5f) * step - 0.5f;
                        int midX = Mathf.RoundToInt(atX);
                        int midY = Mathf.RoundToInt(atY);
                        bool inside = Filled(midX, midY);
                        float nearest = reach * reach;
                        for (int sy = midY - reach; sy <= midY + reach; sy++)
                        {
                            float up = (sy - atY) * (sy - atY);
                            for (int sx = midX - reach; up < nearest && sx <= midX + reach; sx++)
                            {
                                float away = up + (sx - atX) * (sx - atX);
                                if (away < nearest && Filled(sx, sy) != inside)
                                {
                                    nearest = away;
                                }
                            }
                        }
                        // The edge runs half a pixel before the first one of the other kind.
                        float distance = Mathf.Max(Mathf.Sqrt(nearest) - 0.5f, 0f) / step / (Padding + 1);
                        values[(corner.y + y) * atlas.width + corner.x + x] = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(0.5f + (inside ? 0.5f : -0.5f) * distance));
                    }
                }
            }
            atlas.LoadRawTextureData(values);
            atlas.Apply(false, false);
            return atlas;
        }

        /// <summary>Unity's own font maker fills these fields the same way; there is no public way to.</summary>
        static void Set(FontAsset asset, string field, object value)
        {
            for (System.Type type = typeof(FontAsset); type != null; type = type.BaseType)
            {
                FieldInfo info = type.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (info != null)
                {
                    info.SetValue(asset, value);
                    return;
                }
            }
            Debug.LogError($"[DreamMovers] FontAsset has no field '{field}' in this Unity version");
        }
    }
}
