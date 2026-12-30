using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Bakes an atlas group: the textures of every entry into one atlas each (colour, and normal or metal-smooth when the
    /// atlas asks), a copy of every mesh with its UVs moved into its tile, one material, an icon for the screens, and
    /// then the prefabs in the atlas's folders. The originals are only read. Baked files keep their paths and GUIDs, so
    /// prefabs and scenes that use them update by themselves on the next bake.
    /// Menu: Dream Movers/아틀라스 다시 굽기 (every atlas), or the buttons on an atlas asset.
    /// Batch: -executeMethod DreamMovers.Editor.AtlasBaker.BakeAllBatch (exit code 1 when an atlas could not be baked).
    /// </summary>
    public static class AtlasBaker
    {
        static readonly Color32 NoColor = new Color32(128, 128, 128, 255);
        static readonly Color32 FlatNormal = new Color32(128, 128, 255, 255);
        static readonly Color32 NoMetalSmooth = new Color32(0, 0, 0, 255);

        public static IEnumerable<DMAtlasGroup> AllAtlases() =>
            AssetDatabase.FindAssets("t:" + nameof(DMAtlasGroup)).Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .Select(AssetDatabase.LoadAssetAtPath<DMAtlasGroup>).Where(atlas => atlas != null);

        [MenuItem("Dream Movers/아틀라스 다시 굽기")]
        public static void BakeAllFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("아틀라스 굽기", "플레이를 멈춘 뒤에 구워 주세요.", "확인");
                return;
            }
            EditorUtility.DisplayDialog("아틀라스 굽기", BakeAll(out _), "확인");
        }

        public static void BakeAllBatch()
        {
            string summary = BakeAll(out bool allBaked);
            Debug.Log("[AtlasBake] " + summary.Replace("\n", " / "));
            EditorApplication.Exit(allBaked ? 0 : 1);
        }

        /// <summary>One line per atlas, for the dialog.</summary>
        public static string BakeAll(out bool allBaked)
        {
            var lines = new List<string>();
            allBaked = true;
            DMAtlasGroup[] atlases = AllAtlases().ToArray();
            if (atlases.Length == 0)
            {
                return "아틀라스 묶음(DMAtlasGroup)이 없어요.";
            }
            foreach (DMAtlasGroup atlas in atlases)
            {
                string line = Bake(atlas, out bool baked);
                allBaked &= baked;
                lines.Add($"{atlas.displayName}: {line}");
            }
            return string.Join("\n", lines);
        }

        /// <summary>Checks the atlas first and bakes only when nothing is wrong. Returns what happened, in a line.</summary>
        public static string Bake(DMAtlasGroup atlas, out bool baked)
        {
            baked = false;
            var report = new ProjectCheckReport();
            report.Begin(atlas.displayName);
            AtlasCheck.Atlas(report, atlas, false);
            report.Finish();
            if (report.Problems > 0)
            {
                return $"굽지 않았어요. 문제 {report.Problems}개 (Console 창)";
            }

            List<(int tile, DMAtlasEntry entry)> used = atlas.entries.Select((entry, tile) => (tile, entry)).Where(t => !t.entry.IsEmpty).ToList();
            Vector2Int size = AtlasLayout.AtlasSize(atlas.entries.Count, atlas.tileSize, atlas.largestAtlas);
            string folder = OutputFolder(atlas);
            try
            {
                Folder(folder);
                Folder(folder + "/Meshes");
                if (atlas.iconPixels > 0)
                {
                    Folder(folder + "/Icons");
                }
                // No StartAssetEditing here: each atlas texture is loaded right after it is imported.
                Textures(atlas, used, size, folder, out Texture2D color, out Texture2D normal, out Texture2D metalSmooth);
                Meshes(atlas, used, size, folder);
                atlas.material = MakeMaterial(atlas, folder, color, normal, metalSmooth);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            EditorUtility.SetDirty(atlas);
            AssetDatabase.SaveAssets();

            Icons(atlas, used, folder);
            int prefabs = AtlasPrefabs.Apply(atlas);
            EditorUtility.SetDirty(atlas);
            AssetDatabase.SaveAssets();
            baked = true;
            return $"모델 {used.Count}개, 아틀라스 {size.x}×{size.y}, 프리팹 {prefabs}개를 바꿨어요";
        }

        public static string OutputFolder(DMAtlasGroup atlas)
        {
            if (!string.IsNullOrWhiteSpace(atlas.outputFolder))
            {
                return atlas.outputFolder.TrimEnd('/');
            }
            string path = AssetDatabase.GetAssetPath(atlas);
            return Path.GetDirectoryName(path).Replace('\\', '/') + "/" + atlas.name;
        }

        static void Textures(DMAtlasGroup atlas, List<(int tile, DMAtlasEntry entry)> used, Vector2Int size, string folder,
            out Texture2D color, out Texture2D normal, out Texture2D metalSmooth)
        {
            int inner = AtlasLayout.Inner(atlas.tileSize, atlas.gutter);
            int width = size.x;
            int pixels = size.x * size.y;
            Color32[] colors = AtlasTextures.Filled(pixels, NoColor);
            Color32[] normals = atlas.normals ? AtlasTextures.Filled(pixels, FlatNormal) : null;
            Color32[] metal = atlas.metalMap ? AtlasTextures.Filled(pixels, NoMetalSmooth) : null;

            for (int i = 0; i < used.Count; i++)
            {
                (int tile, DMAtlasEntry entry) = used[i];
                EditorUtility.DisplayProgressBar("아틀라스 굽기", $"{atlas.displayName}: {entry.name}", (float)i / used.Count);
                RectInt cell = AtlasLayout.Tile(tile, atlas.tileSize, width);

                Color32[] picture = AtlasTextures.Picture(entry.color, inner, NoColor);
                Color32[] smooth = entry.metalSmooth != null ? AtlasTextures.Picture(entry.metalSmooth, inner, NoMetalSmooth) : null;
                if (!atlas.metalMap)
                {
                    AtlasTextures.SmoothnessIntoAlpha(picture, smooth);
                }
                AtlasTextures.Place(colors, width, cell, atlas.gutter, picture, inner);
                if (metal != null)
                {
                    AtlasTextures.Place(metal, width, cell, atlas.gutter, smooth ?? AtlasTextures.Filled(inner * inner, NoMetalSmooth), inner);
                }
                if (normals != null)
                {
                    AtlasTextures.Place(normals, width, cell, atlas.gutter, AtlasTextures.Picture(entry.normal, inner, FlatNormal), inner);
                }
            }

            string name = "T_" + atlas.name;
            color = AtlasTextures.Save($"{folder}/{name}_BC.png", colors, size,
                atlas.metalMap ? AtlasTextures.Kind.ColorNoAlpha : AtlasTextures.Kind.Color);
            normal = normals != null ? AtlasTextures.Save($"{folder}/{name}_N.png", normals, size, AtlasTextures.Kind.Normal) : null;
            metalSmooth = metal != null ? AtlasTextures.Save($"{folder}/{name}_MS.png", metal, size, AtlasTextures.Kind.MetalSmooth) : null;
        }

        static void Meshes(DMAtlasGroup atlas, List<(int tile, DMAtlasEntry entry)> used, Vector2Int size, string folder)
        {
            atlas.baked.Clear();
            foreach ((int tile, DMAtlasEntry entry) in used)
            {
                Rect inner = AtlasLayout.InnerUV(tile, atlas.tileSize, size, atlas.gutter);
                foreach (Mesh source in SourceMeshes(entry.model))
                {
                    Mesh copy = Object.Instantiate(source);
                    copy.name = $"SM_{entry.name}_{source.name}";
                    var uvs = new List<Vector2>();
                    source.GetUVs(0, uvs);
                    for (int i = 0; i < uvs.Count; i++)
                    {
                        uvs[i] = AtlasLayout.MapUV(uvs[i], inner);
                    }
                    copy.SetUVs(0, uvs);

                    // Overwritten in place, so what already uses the baked mesh keeps it.
                    string path = $"{folder}/Meshes/{copy.name}.asset";
                    var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (existing == null)
                    {
                        AssetDatabase.CreateAsset(copy, path);
                        existing = copy;
                    }
                    else
                    {
                        // Emptied first: a mesh already drawn keeps its old vertices on the GPU when only overwritten,
                        // so an open scene (and the icons taken in it) would show the old tiles until Unity restarts.
                        existing.Clear(false);
                        EditorUtility.CopySerialized(copy, existing);
                        Object.DestroyImmediate(copy);
                    }
                    atlas.baked.Add(new DMAtlasBakedMesh { source = source, baked = existing });
                }
            }
        }

        /// <summary>Every mesh drawn by the model, once each.</summary>
        public static IEnumerable<Mesh> SourceMeshes(GameObject model) =>
            model.GetComponentsInChildren<MeshFilter>(true).Select(filter => filter.sharedMesh)
                .Concat(model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(skin => skin.sharedMesh))
                .Where(mesh => mesh != null).Distinct();

        static Material MakeMaterial(DMAtlasGroup atlas, string folder, Texture2D color, Texture2D normal, Texture2D metalSmooth)
        {
            string path = $"{folder}/M_{atlas.name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", color);
            material.SetColor("_BaseColor", Color.white);

            material.SetTexture("_BumpMap", normal);
            SetKeyword(material, "_NORMALMAP", normal != null);

            // Smoothness from the metal-smooth atlas's alpha, or from the colour's alpha (URP Lit: Smoothness Source).
            material.SetTexture("_MetallicGlossMap", metalSmooth);
            SetKeyword(material, "_METALLICSPECGLOSSMAP", metalSmooth != null);
            material.SetFloat("_SmoothnessTextureChannel", metalSmooth != null ? 0f : 1f);
            SetKeyword(material, "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A", metalSmooth == null);
            material.SetFloat("_Metallic", metalSmooth != null ? 1f : atlas.metallic);
            material.SetFloat("_Smoothness", atlas.smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void SetKeyword(Material material, string keyword, bool on)
        {
            if (on)
            {
                material.EnableKeyword(keyword);
            }
            else
            {
                material.DisableKeyword(keyword);
            }
        }

        static void Icons(DMAtlasGroup atlas, List<(int tile, DMAtlasEntry entry)> used, string folder)
        {
            atlas.icons.Clear();
            if (atlas.iconPixels <= 0 || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                return;
            }
            try
            {
                for (int i = 0; i < used.Count; i++)
                {
                    DMAtlasEntry entry = used[i].entry;
                    EditorUtility.DisplayProgressBar("아틀라스 아이콘", $"{atlas.displayName}: {entry.name}", (float)i / used.Count);
                    Texture2D picture = AtlasIcons.Take(atlas, entry, $"{folder}/Icons/Icon_{entry.name}.png", atlas.iconPixels);
                    if (picture != null)
                    {
                        atlas.icons.Add(new DMAtlasIcon { name = entry.name, picture = picture });
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
