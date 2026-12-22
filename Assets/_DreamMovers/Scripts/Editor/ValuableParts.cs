using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Puts the parts of an antique on an object (Scripts/Runtime/Parts/README.md). Used for the game's own prefab and by
    /// GameObject > Dream Movers > "선택한 오브젝트를 골동품으로 만들기" for any model.
    /// </summary>
    public static class ValuableParts
    {
        /// <summary>Body and network sync: physics runs on the server, clients get a kinematic body that follows.</summary>
        public static void AddCarryBase(GameObject root)
        {
            Ensure<Rigidbody>(root);
            Ensure<NetworkObject>(root);
            NetworkTransform sync = Ensure<NetworkTransform>(root);
            sync.SyncScaleX = sync.SyncScaleY = sync.SyncScaleZ = false;
            Ensure<NetworkRigidbody>(root);
        }

        /// <summary>Everything an antique does.</summary>
        public static void AddAntiqueParts(GameObject root)
        {
            Ensure<DMImpactSensor>(root);
            Preset(Ensure<DMBreakable>(root), GameDataBuilder.Break());
            Preset(Ensure<DMBumpNoise>(root), GameDataBuilder.Noise());
            Preset(Ensure<DMShardBurst>(root), GameDataBuilder.Shards());
            Preset(Ensure<DMRotatable>(root), GameDataBuilder.Rotate());
            Ensure<DMPriceTag>(root);
            Ensure<DMDeliverable>(root);
            Ensure<DMStirReaction>(root);
        }

        static T Ensure<T>(GameObject root) where T : Component => root.TryGetComponent(out T part) ? part : root.AddComponent<T>();

        /// <summary>Only an empty slot is filled.</summary>
        static void Preset(Component part, ScriptableObject preset)
        {
            var serialized = new SerializedObject(part);
            SerializedProperty slot = serialized.FindProperty("preset");
            if (slot.objectReferenceValue == null)
            {
                slot.objectReferenceValue = preset;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        const string MenuPath = "GameObject/Dream Movers/선택한 오브젝트를 골동품으로 만들기";

        [MenuItem(MenuPath, true)]
        static bool CanMakeAntique() => Selection.gameObjects.Length > 0;

        [MenuItem(MenuPath, false, 10)]
        static void MakeSelectionAntique(MenuCommand command)
        {
            // From the hierarchy's right-click menu this runs once per selected object.
            if (command.context != null && command.context != Selection.activeObject)
            {
                return;
            }
            foreach (GameObject root in Selection.gameObjects)
            {
                Undo.RegisterFullObjectHierarchyUndo(root, "골동품으로 만들기");
                MakeAntique(root);
                Debug.Log($"[DreamMovers] '{root.name}'을(를) 골동품으로 만들었어요. 이름·가치·무게는 인스펙터의 DM Valuable에서 바꿔요. " +
                    "프리팹으로 저장해 코드로 소환하려면 Gameplay/NetworkPrefabs 목록에도 넣어 주세요.", root);
            }
        }

        /// <summary>Turns any model into an antique that keeps its own look and colliders.</summary>
        public static DMValuable MakeAntique(GameObject root)
        {
            bool isNew = !root.TryGetComponent(out DMValuable _);
            // A moving body only accepts convex colliders.
            Collider[] colliders = root.GetComponentsInChildren<Collider>();
            foreach (Collider existing in colliders)
            {
                if (existing is MeshCollider mesh)
                {
                    mesh.convex = true;
                }
            }
            if (colliders.Length == 0)
            {
                foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    MeshCollider hull = filter.gameObject.AddComponent<MeshCollider>();
                    hull.sharedMesh = filter.sharedMesh;
                    hull.convex = true;
                }
            }
            AddCarryBase(root);
            DMValuable valuable = Ensure<DMValuable>(root);
            AddAntiqueParts(root);
            if (isNew)
            {
                var serialized = new SerializedObject(valuable);
                serialized.FindProperty("keepOwnModel").boolValue = true;
                serialized.FindProperty("displayName").stringValue = root.name.Length > 20 ? root.name.Substring(0, 20) : root.name;
                serialized.FindProperty("size").vector3Value = WorldSize(root);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(root);
            return valuable;
        }

        static Vector3 WorldSize(GameObject root)
        {
            Renderer[] looks = root.GetComponentsInChildren<Renderer>();
            if (looks.Length == 0)
            {
                return Vector3.one * 0.3f;
            }
            Bounds bounds = looks[0].bounds;
            foreach (Renderer look in looks)
            {
                bounds.Encapsulate(look.bounds);
            }
            return bounds.size;
        }
    }
}
