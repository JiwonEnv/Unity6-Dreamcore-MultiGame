using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Puts the baked meshes and the atlas material where the originals were. Matching goes by the mesh asset itself,
    /// never by names. A mesh that is already baked matches too, so running this again only refreshes the material.
    /// Builders that make prefabs from these models call <see cref="Swap(GameObject)"/> on what they build, so a rebuild keeps the
    /// baked look; prefabs made by hand are done from the atlas's prefab folders.
    /// </summary>
    public static class AtlasPrefabs
    {
        /// <summary>Original or baked mesh → the baked mesh and the material of its atlas.</summary>
        public static Dictionary<Mesh, (Mesh baked, Material material)> MapOf(DMAtlasGroup atlas)
        {
            var map = new Dictionary<Mesh, (Mesh, Material)>();
            Add(map, atlas);
            return map;
        }

        /// <summary>The same for every atlas in the project.</summary>
        public static Dictionary<Mesh, (Mesh baked, Material material)> MapOfAll()
        {
            var map = new Dictionary<Mesh, (Mesh, Material)>();
            foreach (DMAtlasGroup atlas in AtlasBaker.AllAtlases())
            {
                Add(map, atlas);
            }
            return map;
        }

        static void Add(Dictionary<Mesh, (Mesh, Material)> map, DMAtlasGroup atlas)
        {
            if (atlas.material == null)
            {
                return;
            }
            foreach (DMAtlasBakedMesh pair in atlas.baked)
            {
                if (pair.source != null && pair.baked != null)
                {
                    map[pair.source] = (pair.baked, atlas.material);
                    map[pair.baked] = (pair.baked, atlas.material);
                }
            }
        }

        /// <summary>For builders: swaps what is baked under root, using every atlas. True when anything changed.</summary>
        public static bool Swap(GameObject root) => Swap(root, MapOfAll());

        public static bool Swap(GameObject root, Dictionary<Mesh, (Mesh baked, Material material)> map)
        {
            bool changed = false;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh != null && map.TryGetValue(filter.sharedMesh, out (Mesh baked, Material material) to))
                {
                    changed |= Use(filter.GetComponent<Renderer>(), to.material);
                    if (filter.sharedMesh != to.baked)
                    {
                        filter.sharedMesh = to.baked;
                        changed = true;
                    }
                }
            }
            foreach (SkinnedMeshRenderer skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skin.sharedMesh != null && map.TryGetValue(skin.sharedMesh, out (Mesh baked, Material material) to))
                {
                    changed |= Use(skin, to.material);
                    if (skin.sharedMesh != to.baked)
                    {
                        skin.sharedMesh = to.baked;
                        changed = true;
                    }
                }
            }
            return changed;
        }

        static bool Use(Renderer renderer, Material material)
        {
            if (renderer == null || renderer.sharedMaterials.All(m => m == material))
            {
                return false;
            }
            renderer.sharedMaterials = Enumerable.Repeat(material, Mathf.Max(1, renderer.sharedMaterials.Length)).ToArray();
            return true;
        }

        /// <summary>Every prefab in the atlas's prefab folders. Returns how many changed.</summary>
        public static int Apply(DMAtlasGroup atlas)
        {
            string[] folders = atlas.prefabFolders.Where(AssetDatabase.IsValidFolder).ToArray();
            if (folders.Length == 0)
            {
                return 0;
            }
            Dictionary<Mesh, (Mesh, Material)> map = MapOf(atlas);
            int changed = 0;
            foreach (string path in AssetDatabase.FindAssets("t:Prefab", folders).Select(AssetDatabase.GUIDToAssetPath).Distinct())
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (Swap(root, map))
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        changed++;
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            return changed;
        }
    }
}
