using System.IO;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Takes the pictures of a <see cref="DMMapFromPicture"/>: every floor once from straight above, with whatever is over it
    /// cut away. They are saved beside the scene and used from then on; press again after the place has changed.
    /// </summary>
    [CustomEditor(typeof(DMMapFromPicture))]
    public class DMMapBaker : UnityEditor.Editor
    {
        /// <summary>Doors and shelves still show, the ceiling does not (m above the floor).</summary>
        const float CutAt = 2.2f;
        const float Under = 1f;
        /// <summary>Out of doors, on the highest floor, nothing is cut: trees and roofs are what one knows a place by.</summary>
        const float Sky = 300f;
        const int Longest = 2048;

        bool outdoors;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("그림을 직접 그려 넣거나, 아래 단추로 지금 씬을 위에서 한 번 찍어 넣어요. 게임 중에는 카메라가 찍지 않아요.", MessageType.Info);
            outdoors = EditorGUILayout.Toggle(new GUIContent("맨 위층은 지붕까지", "야외 지형처럼 천장을 자르지 않고 맨 위층을 찍어요."), outdoors);
            if (GUILayout.Button("지도 굽기 (위에서 한 번 찍기)"))
            {
                Bake((DMMapFromPicture)target, outdoors);
            }
        }

        public static void Bake(DMMapFromPicture map, bool outdoors)
        {
            string scene = map.gameObject.scene.path;
            string folder = string.IsNullOrEmpty(scene) ? "Assets" : Path.GetDirectoryName(scene).Replace('\\', '/');
            string start = string.IsNullOrEmpty(scene) ? "Map" : Path.GetFileNameWithoutExtension(scene);
            Undo.RecordObject(map, "Bake map");
            for (int i = 0; i < map.Floors; i++)
            {
                float height = map.HeightOf(i);
                float top = outdoors && i == map.Floors - 1 ? height + Sky : height + CutAt;
                string path = $"{folder}/{start}_Map{i}.png";
                File.WriteAllBytes(path, Shoot(map.Area, height - Under, top));
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = Longest;
                importer.SaveAndReimport();
                map.SetPicture(i, AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            }
            EditorUtility.SetDirty(map);
        }

        static byte[] Shoot(Rect area, float bottom, float top)
        {
            float scale = Longest / Mathf.Max(area.width, area.height);
            int width = Mathf.Max(1, Mathf.RoundToInt(area.width * scale));
            int height = Mathf.Max(1, Mathf.RoundToInt(area.height * scale));
            var holder = new GameObject("Map camera") { hideFlags = HideFlags.HideAndDontSave };
            var target = new RenderTexture(width, height, 24);
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture before = RenderTexture.active;
            try
            {
                holder.transform.SetPositionAndRotation(new Vector3(area.center.x, top, area.center.y), Quaternion.Euler(90f, 0f, 0f));
                var camera = holder.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = area.height * 0.5f;
                camera.aspect = area.width / area.height;
                camera.nearClipPlane = 0f;
                camera.farClipPlane = top - bottom;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.2f, 0.16f, 0.24f);
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                camera.targetTexture = null;
                return picture.EncodeToPNG();
            }
            finally
            {
                RenderTexture.active = before;
                DestroyImmediate(holder);
                DestroyImmediate(target);
                DestroyImmediate(picture);
            }
        }
    }
}
