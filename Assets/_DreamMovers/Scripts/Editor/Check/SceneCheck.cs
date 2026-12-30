using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DreamMovers.Editor
{
    /// <summary>The network prefabs and the game's scenes: is everything there, and are the slots filled that may not be empty.</summary>
    static class SceneCheck
    {
        /// <summary>What must be in the scenes between the dreams.</summary>
        static readonly Dictionary<string, Type[]> Needed = new Dictionary<string, Type[]>
        {
            [MainMenuSceneBuilder.ScenePath] = new[] { typeof(DMOutGameUI) },
            [WaitingRoomSceneBuilder.ScenePath] = new[] { typeof(DMOutGameUI), typeof(DMNetworkBootstrap), typeof(NetworkManager), typeof(DMWaitingRoom), typeof(DMViewCamera), typeof(DMHud) },
            [WorkshopSceneBuilder.ScenePath] = new[] { typeof(DMOutGameUI), typeof(DMNetworkBootstrap), typeof(NetworkManager), typeof(DMWaitingRoom), typeof(DMViewCamera), typeof(DMHud), typeof(DMStationScreens) },
        };

        /// <summary>What must be in the scene of a dream, whatever its ground is.</summary>
        static readonly Type[] NeededInDreams = { typeof(DMOutGameUI), typeof(DMNetworkBootstrap), typeof(NetworkManager), typeof(DMGameMode), typeof(DMDreamGround), typeof(DMViewCamera), typeof(DMHud), typeof(DMEscapePoint), typeof(DMExtractionZone) };

        /// <summary>Slots that may not be empty. When one of these is renamed in the code, rename it here too (the check says so).</summary>
        static readonly Dictionary<Type, string[]> Filled = new Dictionary<Type, string[]>
        {
            [typeof(DMGameMode)] = new[] { "gameStatePrefab", "dollPrefab", "valuablePrefab", "cottonBallPrefab", "hidingSpotPrefab", "butlerPrefab", "bellHorsePrefab", "ground", "playerStarts", "settings", "valuableSet", "stainFieldPrefab" },
            [typeof(DMGameState)] = new[] { "settings" },
            [typeof(DMRoundEffects)] = new[] { "shardMaterial", "sparkMaterial", "moments" },
            [typeof(DMHudView)] = new[] { "priceTagLayout" },
            [typeof(DMWaitingRoom)] = new[] { "gameStatePrefab", "dollPrefab", "playerStarts" },
            [typeof(DMNetworkBootstrap)] = new[] { "network" },
            [typeof(DMDoll)] = new[] { "settings" },
            [typeof(DMGrab)] = new[] { "settings" },
            [typeof(DMThrow)] = new[] { "settings" },
            [typeof(DMPointer)] = new[] { "settings" },
            [typeof(DMQuirky)] = new[] { "set" },
            [typeof(DMPocket)] = new[] { "settings" },
            [typeof(DMDollExposure)] = new[] { "settings" },
            [typeof(DMMonster)] = new[] { "profile" },
            [typeof(DMMonsterHealth)] = new[] { "settings" },
            [typeof(DMMonsterAbility)] = new[] { "settings" },
            [typeof(DMHandTool)] = new[] { "data" },
            [typeof(DMFear)] = new[] { "settings" },
            [typeof(DMWorkshop)] = new[] { "rules" },
            [typeof(DMLearning)] = new[] { "settings" },
            [typeof(DMVoiceKeeper)] = new[] { "settings" },
            [typeof(DMVoiceChat)] = new[] { "settings" },
            [typeof(DMTitles)] = new[] { "set" },
            [typeof(DMMonsterStand)] = new[] { "tileLayout" },
            [typeof(DMCosmeticExchange)] = new[] { "pickupPrefab" },
            [typeof(DMConnectionWatch)] = new[] { "settings" },
        };

        public static void Run(ProjectCheckReport report)
        {
            Prefabs(report);
            foreach (string scene in GameScenes.All.Where(path => AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null))
            {
                CheckScene(report, scene, Needed.TryGetValue(scene, out Type[] needed) ? needed : NeededInDreams);
            }
        }

        // ---- Prefabs ----

        static void Prefabs(ProjectCheckReport report)
        {
            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(GameplayPrefabBuilder.PrefabListPath);
            if (list == null)
            {
                report.Fail($"네트워크 프리팹 목록이 없어요: {GameplayPrefabBuilder.PrefabListPath}");
                return;
            }
            if (list.PrefabList.Any(entry => entry.Prefab == null))
            {
                report.Fail("네트워크 프리팹 목록에 빈 칸이 있어요", list);
            }
            var ids = new Dictionary<uint, string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { ProjectFolders.Root }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                CheckFilled(report, prefab, prefab.name, prefab);
                if (prefab.TryGetComponent(out DMToolWork work) && prefab.GetComponent<DMHandTool>().ToolData is DMHandToolData data && !work.DataType.IsInstanceOfType(data))
                {
                    report.Fail($"{prefab.name}: {work.GetType().Name}에는 {work.DataType.Name} 숫자가 필요한데 {data.name}이(가) 들어 있어요", prefab);
                }
                if (!prefab.TryGetComponent(out NetworkObject network))
                {
                    continue;
                }
                if (!list.Contains(prefab))
                {
                    report.Fail($"{prefab.name}: 네트워크 프리팹 목록(Gameplay/NetworkPrefabs)에 없어서 게임 중에 소환할 수 없어요", prefab);
                }
                uint id = network.PrefabIdHash;
                if (id == 0)
                {
                    report.Fail($"{prefab.name}: 네트워크 번호가 0이에요. 프리팹을 열어 다시 저장해 주세요", prefab);
                }
                else if (!ids.TryAdd(id, prefab.name))
                {
                    report.Fail($"{prefab.name}: {ids[id]}와 네트워크 번호가 같아요", prefab);
                }
            }
        }

        // ---- Scenes ----

        static void CheckScene(ProjectCheckReport report, string path, Type[] needed)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen)
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }
            try
            {
                var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                GameObject[] roots = scene.GetRootGameObjects();
                foreach (Type type in needed)
                {
                    int count = roots.Sum(root => root.GetComponentsInChildren(type, true).Length);
                    if (count != 1)
                    {
                        report.Fail($"{scene.name}: {type.Name}은 하나여야 하는데 {count}개예요", asset);
                    }
                }
                foreach (GameObject root in roots)
                {
                    ReferenceCheck.CheckTree(report, root, scene.name);
                    CheckFilled(report, root, scene.name, asset);
                    foreach (DMGroundByHand ground in root.GetComponentsInChildren<DMGroundByHand>(true))
                    {
                        DreamMapCheck.CheckGround(report, ground, scene.name);
                    }
                }
            }
            finally
            {
                if (!wasOpen)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        static void CheckFilled(ProjectCheckReport report, GameObject root, string where, Object context)
        {
            foreach (KeyValuePair<Type, string[]> rule in Filled)
            {
                foreach (Component component in root.GetComponentsInChildren(rule.Key, true))
                {
                    var serialized = new SerializedObject(component);
                    foreach (string slot in rule.Value)
                    {
                        SerializedProperty property = serialized.FindProperty(slot);
                        if (property == null)
                        {
                            report.Fail($"{rule.Key.Name}에 '{slot}' 칸이 없어요. 이름을 바꿨다면 SceneCheck.cs의 표도 바꿔 주세요");
                        }
                        else if (IsEmpty(property))
                        {
                            report.Fail($"{where} '{component.name}': {component.GetType().Name}의 '{slot}' 칸이 비어 있어요", context);
                        }
                    }
                }
            }
        }

        static bool IsEmpty(SerializedProperty property)
        {
            if (!property.isArray)
            {
                return property.objectReferenceValue == null;
            }
            for (int i = 0; i < property.arraySize; i++)
            {
                if (property.GetArrayElementAtIndex(i).objectReferenceValue == null)
                {
                    return true;
                }
            }
            return property.arraySize == 0;
        }
    }
}
