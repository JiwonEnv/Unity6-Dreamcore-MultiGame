using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// What would make an atlas group bake wrong or go over its budget. Part of the project check, and run before every
    /// bake (where only what breaks the bake stops it; being over the triangle budget is only reported by the check).
    /// </summary>
    public static class AtlasCheck
    {
        /// <summary>A little room for UVs that sit on the edge of the texture.</summary>
        const float UVSlack = 0.001f;

        public static void Run(ProjectCheckReport report)
        {
            DMAtlasGroup[] atlases = AtlasBaker.AllAtlases().ToArray();
            foreach (DMAtlasGroup atlas in atlases)
            {
                Atlas(report, atlas, true);
            }
            // A model in two atlases would get two baked copies, and only one of them could be used.
            var owners = new Dictionary<GameObject, DMAtlasGroup>();
            foreach (DMAtlasGroup atlas in atlases)
            {
                foreach (DMAtlasEntry entry in atlas.entries.Where(e => !e.IsEmpty))
                {
                    if (owners.TryGetValue(entry.model, out DMAtlasGroup other) && other != atlas)
                    {
                        report.Fail($"{atlas.name}: {entry.name}의 모델이 {other.name}에도 있어요. 한 묶음에만 넣어 주세요", atlas);
                    }
                    owners[entry.model] = atlas;
                }
            }
        }

        /// <summary>wholeCheck: also what does not stop a bake (budget, not baked yet).</summary>
        public static void Atlas(ProjectCheckReport report, DMAtlasGroup atlas, bool wholeCheck)
        {
            string name = atlas.name;
            if (!AtlasLayout.IsPowerOfTwo(atlas.tileSize) || !AtlasLayout.IsPowerOfTwo(atlas.largestAtlas) || atlas.tileSize > atlas.largestAtlas)
            {
                report.Fail($"{name}: 칸 크기({atlas.tileSize})와 최대 크기({atlas.largestAtlas})는 2의 거듭제곱이고, 칸이 더 작아야 해요", atlas);
                return;
            }
            if (atlas.gutter * 4 > atlas.tileSize)
            {
                report.Fail($"{name}: 여백({atlas.gutter})이 칸({atlas.tileSize})에 비해 너무 커요. 칸의 1/4보다 작게", atlas);
            }
            int capacity = AtlasLayout.Capacity(atlas.tileSize, atlas.largestAtlas);
            if (atlas.entries.Count > capacity)
            {
                report.Fail($"{name}: 칸이 모자라요. 모델 {atlas.entries.Count}개, 최대 {capacity}개. 묶음을 하나 더 만들거나 칸을 줄여 주세요", atlas);
            }
            if (!string.IsNullOrWhiteSpace(atlas.outputFolder) && !atlas.outputFolder.StartsWith("Assets/"))
            {
                report.Fail($"{name}: 결과 폴더는 Assets/로 시작해야 해요 ({atlas.outputFolder})", atlas);
            }
            foreach (string folder in atlas.prefabFolders.Where(f => !AssetDatabase.IsValidFolder(f)))
            {
                report.Fail($"{name}: 프리팹 폴더가 없어요 ({folder})", atlas);
            }

            var names = new HashSet<string>();
            for (int tile = 0; tile < atlas.entries.Count; tile++)
            {
                DMAtlasEntry entry = atlas.entries[tile];
                if (entry == null || entry.IsEmpty)
                {
                    continue;
                }
                string at = $"{name} {tile}번 칸 ({entry.name})";
                if (string.IsNullOrWhiteSpace(entry.name) || entry.name.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
                {
                    report.Fail($"{at}: 이름이 비었거나 파일 이름에 못 쓰는 글자가 있어요", atlas);
                }
                else if (!names.Add(entry.name))
                {
                    report.Fail($"{at}: 같은 이름이 묶음 안에 또 있어요", atlas);
                }
                if (entry.color == null)
                {
                    report.Fail($"{at}: 색 텍스처가 비었어요", atlas);
                }
                foreach (Texture2D texture in new[] { entry.color, entry.metalSmooth, entry.normal }.Where(t => t != null))
                {
                    if (!AtlasTextures.CanRead(AssetDatabase.GetAssetPath(texture)))
                    {
                        report.Fail($"{at}: {texture.name}은 PNG나 JPG가 아니라서 읽을 수 없어요", texture);
                    }
                }

                Mesh[] meshes = AtlasBaker.SourceMeshes(entry.model).ToArray();
                if (meshes.Length == 0)
                {
                    report.Fail($"{at}: 모델에 메시가 없어요", entry.model);
                }
                foreach (Mesh mesh in meshes)
                {
                    var uvs = new List<Vector2>();
                    mesh.GetUVs(0, uvs);
                    if (uvs.Count == 0)
                    {
                        report.Fail($"{at}: {mesh.name}에 UV가 없어요", entry.model);
                    }
                    else if (uvs.Any(uv => uv.x < -UVSlack || uv.y < -UVSlack || uv.x > 1f + UVSlack || uv.y > 1f + UVSlack))
                    {
                        report.Fail($"{at}: {mesh.name}의 UV가 0~1 밖으로 나가요. 칸에 넣으면 옆 칸을 가리켜요", entry.model);
                    }
                }

                if (wholeCheck)
                {
                    int triangles = meshes.Sum(Triangles);
                    if (triangles > atlas.mostTriangles)
                    {
                        report.Fail($"{at}: 삼각형 {triangles}개로 예산 {atlas.mostTriangles}개를 넘어요", entry.model);
                    }
                }
            }

            if (wholeCheck && atlas.entries.Any(e => e != null && !e.IsEmpty))
            {
                int bakedEntries = atlas.baked.Count(pair => pair.source != null && pair.baked != null);
                int sourceMeshes = atlas.entries.Where(e => e != null && !e.IsEmpty).Sum(e => AtlasBaker.SourceMeshes(e.model).Count());
                if (atlas.material == null || bakedEntries != sourceMeshes)
                {
                    report.Fail($"{name}: 모델이 바뀌었는데 아직 굽지 않았어요 (Dream Movers/아틀라스 다시 굽기)", atlas);
                }
            }
        }

        public static int Triangles(Mesh mesh)
        {
            int indices = 0;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                indices += (int)mesh.GetIndexCount(sub);
            }
            return indices / 3;
        }
    }
}
