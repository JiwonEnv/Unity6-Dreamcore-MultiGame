using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Lost scripts and references to deleted files in every prefab and data asset. An empty slot is not one: many may be
    /// left empty on purpose (those that may not are in <see cref="SceneCheck"/> and <see cref="DataCheck"/>).
    /// </summary>
    static class ReferenceCheck
    {
        public static void Run(ProjectCheckReport report)
        {
            string[] game = { ProjectFolders.Root };
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", game))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                CheckTree(report, AssetDatabase.LoadAssetAtPath<GameObject>(path), path);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject", game))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                // Screen layouts and styles count as ScriptableObjects too, but Unity checks those when it imports them.
                // The render pipeline's own files keep leftovers of Unity's template and of removed URP fields: harmless.
                if (!path.EndsWith(".asset") || path.StartsWith(ProjectFolders.Root + "/Settings/"))
                {
                    continue;
                }
                foreach (Object part in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (part == null)
                    {
                        report.Fail($"{path}: 스크립트를 찾을 수 없어요", AssetDatabase.LoadMainAssetAtPath(path));
                        continue;
                    }
                    CheckSlots(report, part, path, part);
                }
            }
        }

        /// <summary>Everything under this object. where: how the report calls the prefab or scene.</summary>
        public static void CheckTree(ProjectCheckReport report, GameObject root, string where)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                int lost = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (lost > 0)
                {
                    report.Fail($"{where}: '{t.name}'에 스크립트를 찾을 수 없는 컴포넌트가 {lost}개 있어요", root);
                }
                foreach (Component component in t.GetComponents<Component>())
                {
                    if (component != null)
                    {
                        CheckSlots(report, component, $"{where} '{t.name}'", root);
                    }
                }
            }
        }

        static void CheckSlots(ProjectCheckReport report, Object target, string where, Object context)
        {
            using var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.GetIterator();
            bool enter = true;
            while (property.Next(enter))
            {
                // Lists of plain values (a mesh's or a texture's bytes) hold no references and can be millions long.
                enter = property.propertyType == SerializedPropertyType.Generic && !(property.isArray && IsPlain(property.arrayElementType));
                // Null now, but the file still names something: what it pointed at is gone.
                if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null
                    && property.objectReferenceInstanceIDValue != 0)
                {
                    report.Fail($"{where}: {target.GetType().Name}의 '{property.propertyPath}' 칸이 없어진 것을 가리켜요", context);
                }
            }
        }

        static bool IsPlain(string type) => type is "char" or "bool" or "int" or "unsigned int" or "float" or "double" or "string" or "UInt8" or "SInt8"
            or "SInt16" or "UInt16" or "SInt64" or "UInt64" or "Vector2f" or "Vector3f" or "Vector4f" or "ColorRGBA";
    }
}
