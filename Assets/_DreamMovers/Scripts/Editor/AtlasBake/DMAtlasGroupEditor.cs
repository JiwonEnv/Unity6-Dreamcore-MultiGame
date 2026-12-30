using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>The atlas asset's inspector: how full it is, about how much memory it takes, and the bake buttons.</summary>
    [CustomEditor(typeof(DMAtlasGroup))]
    public class DMAtlasGroupEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var atlas = (DMAtlasGroup)target;
            int used = atlas.entries.Count(e => e != null && !e.IsEmpty);
            int capacity = AtlasLayout.IsPowerOfTwo(atlas.tileSize) && atlas.tileSize <= atlas.largestAtlas
                ? AtlasLayout.Capacity(atlas.tileSize, atlas.largestAtlas) : 0;
            Vector2Int side = capacity > 0 ? AtlasLayout.AtlasSize(atlas.entries.Count, atlas.tileSize, atlas.largestAtlas) : Vector2Int.zero;
            float megabytes = side.x > 0
                ? AtlasLayout.Megabytes(side, atlas.metalMap)
                  + (atlas.normals ? AtlasLayout.Megabytes(side, false) : 0f)
                  + (atlas.metalMap ? AtlasLayout.Megabytes(side, false) : 0f)
                : 0f;
            string size = side.x > 0 ? $"{side.x}×{side.y}" : "칸이 모자라요";
            EditorGUILayout.HelpBox(
                $"모델 {used}개 · 칸 {atlas.entries.Count}/{capacity} · 아틀라스 {size}\n" +
                $"그래픽 메모리 약 {megabytes:0.#}MB (압축·밉맵 포함 어림값)", MessageType.Info);

            DrawDefaultInspector();

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("굽기 (텍스처 · 메시 · 머티리얼 · 아이콘 · 프리팹)", GUILayout.Height(28)))
                {
                    string result = AtlasBaker.Bake(atlas, out _);
                    EditorUtility.DisplayDialog("아틀라스 굽기", $"{atlas.displayName}: {result}", "확인");
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("프리팹에만 다시 끼우기"))
                    {
                        int changed = AtlasPrefabs.Apply(atlas);
                        EditorUtility.DisplayDialog("아틀라스 굽기", $"프리팹 {changed}개를 바꿨어요.", "확인");
                    }
                    if (GUILayout.Button("점검"))
                    {
                        var report = new ProjectCheckReport();
                        report.Begin(atlas.displayName);
                        AtlasCheck.Atlas(report, atlas, true);
                        report.Finish();
                        EditorUtility.DisplayDialog("아틀라스 점검", report.Summary, "확인");
                    }
                }
            }
        }
    }
}
