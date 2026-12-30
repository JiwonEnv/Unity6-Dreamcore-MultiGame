using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Fills decor atlases from a folder of decor that each sit in a folder of their own, named the way the character
    /// test's are: Charm_Name/SM_Charm_Name.fbx and T_Charm_Name_BC / _MS / _N.png. Decor already in an atlas keeps its
    /// tile; only new decor is added at the end. The budgets of a new atlas are first values to tune in its asset.
    /// Menu: Dream Movers/Sandbox/장식 묶음 채우기 (캐릭터 테스트). Then bake with Dream Movers/장식 다시 굽기.
    /// </summary>
    public static class DecorAtlasSetup
    {
        const string CharmFolder = CharacterTestBuilder.Folder + "/Charms";
        const string AtlasFolder = CharacterTestBuilder.Folder + "/DecorAtlas";

        /// <summary>
        /// Which atlas a decor goes in, by the start of its name, and that atlas's first budget. The triangle budgets fit
        /// the Tripo models as they are (12/30: front up to 5,029, back 5,203, parts 2,098), since on PC the texture
        /// memory was what mattered; lower them in the atlas asset once models are reduced.
        /// </summary>
        static readonly (string prefix, string asset, string label, int tile, int triangles, bool normals, bool metalMap)[] Groups =
        {
            ("Back", "DMDecorAtlas_Back", "등 장식", 512, 5500, true, false),
            ("Part", "DMDecorAtlas_Parts", "다는 부품", 256, 2200, false, true),
            ("", "DMDecorAtlas_Front", "앞 장식", 512, 5500, false, false),
        };

        [MenuItem("Dream Movers/Sandbox/장식 묶음 채우기 (캐릭터 테스트)")]
        public static void FillCharacterTest()
        {
            int added = Fill(CharmFolder, AtlasFolder);
            EditorUtility.DisplayDialog("장식 묶음", $"새 장식 {added}개를 묶음에 넣었어요. Dream Movers/장식 다시 굽기로 구워 주세요.", "확인");
        }

        public static int Fill(string decorFolder, string atlasFolder)
        {
            if (!AssetDatabase.IsValidFolder(atlasFolder))
            {
                AssetDatabase.CreateFolder(Path.GetDirectoryName(atlasFolder).Replace('\\', '/'), Path.GetFileName(atlasFolder));
            }
            int added = 0;
            foreach (string folder in AssetDatabase.GetSubFolders(decorFolder).OrderBy(f => f, System.StringComparer.Ordinal))
            {
                string asset = Path.GetFileName(folder);
                string name = asset.StartsWith("Charm_") ? asset.Substring("Charm_".Length) : asset;
                var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/SM_{asset}.fbx");
                if (model == null)
                {
                    continue;
                }
                var group = Groups.First(g => name.StartsWith(g.prefix));
                DMDecorAtlas atlas = Atlas(atlasFolder, group, decorFolder);
                if (atlas.entries.Any(e => e.model == model))
                {
                    continue;
                }
                atlas.entries.Add(new DMDecorEntry
                {
                    name = name,
                    model = model,
                    color = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/T_{asset}_BC.png"),
                    metalSmooth = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/T_{asset}_MS.png"),
                    normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/T_{asset}_N.png"),
                });
                EditorUtility.SetDirty(atlas);
                added++;
            }
            AssetDatabase.SaveAssets();
            return added;
        }

        static DMDecorAtlas Atlas(string atlasFolder, (string prefix, string asset, string label, int tile, int triangles, bool normals, bool metalMap) group, string prefabFolder)
        {
            string path = $"{atlasFolder}/{group.asset}.asset";
            var atlas = AssetDatabase.LoadAssetAtPath<DMDecorAtlas>(path);
            if (atlas != null)
            {
                return atlas;
            }
            atlas = ScriptableObject.CreateInstance<DMDecorAtlas>();
            atlas.displayName = group.label;
            atlas.tileSize = group.tile;
            atlas.mostTriangles = group.triangles;
            atlas.normals = group.normals;
            atlas.metalMap = group.metalMap;
            atlas.prefabFolders = new List<string> { prefabFolder };
            AssetDatabase.CreateAsset(atlas, path);
            return atlas;
        }
    }
}
