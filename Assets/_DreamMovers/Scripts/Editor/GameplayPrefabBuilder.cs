using System.Collections.Generic;
using System.Reflection;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Editor.Configuration;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Builds the network prefabs the game spawns (in Assets/_DreamMovers/Gameplay) and the prefab list the
    /// NetworkManager registers. Everything visual is made in code at runtime (placeholder shapes, like the UE5
    /// version), so these prefabs only carry components and their data assets (<see cref="GameDataBuilder"/>). Safe to run again: only missing prefabs are
    /// made, so values changed in the inspector stay. Delete a prefab to get a fresh one. Menu: Dream Movers/Build Gameplay Prefabs.
    /// Batch: -executeMethod DreamMovers.Editor.GameplayPrefabBuilder.Build
    /// </summary>
    public static class GameplayPrefabBuilder
    {
        public const string Folder = ProjectFolders.Root + "/Gameplay";
        public const string PrefabListPath = Folder + "/NetworkPrefabs.asset";

        public const string GameStatePath = Folder + "/GameState.prefab";
        public const string DollPath = Folder + "/DollPlayer.prefab";
        public const string ValuablePath = Folder + "/Valuable.prefab";
        public const string CottonBallPath = Folder + "/CottonBall.prefab";
        public const string ToyPath = Folder + "/Toy.prefab";
        public const string HidingSpotPath = Folder + "/HidingSpot.prefab";
        public const string ButlerPath = Folder + "/CandleButler.prefab";
        public const string SpawnedBucketPath = Folder + "/BucketSpawned.prefab";
        public const string MopPath = Folder + "/Mop.prefab";
        public const string OldMopPath = Folder + "/OldMop.prefab";
        public const string BucketPath = Folder + "/Bucket.prefab";
        public const string StainFieldPath = Folder + "/StainField.prefab";
        public const string CartPath = Folder + "/Cart.prefab";
        public const string DecoyPath = Folder + "/Decoy.prefab";
        public const string KnittingNeedlePath = Folder + "/KnittingNeedle.prefab";
        public const string SlingshotPath = Folder + "/Slingshot.prefab";
        public const string LullabyBoxPath = Folder + "/LullabyBox.prefab";
        public const string MapDevicePath = Folder + "/MapDevice.prefab";
        public const string CosmeticPickupPath = Folder + "/CosmeticPickup.prefab";
        public const string BellHorsePath = Folder + "/BellHorse.prefab";

        [MenuItem("Dream Movers/Build Gameplay Prefabs")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                ProjectFolders.Create();
            }
            StopDefaultPrefabList();
            GameObject bucket = GetOrMake(SpawnedBucketPath, MakeSpawnedBucket);
            GameObject cart = GetOrMake(CartPath, MakeCart);
            GameObject decoy = GetOrMake(DecoyPath, MakeDecoy);
            GameObject needle = GetOrMake(KnittingNeedlePath, () => MakeTool<DMMeleeWeapon>("KnittingNeedle", GameDataBuilder.KnittingNeedle()));
            GameObject slingshot = GetOrMake(SlingshotPath, () => MakeTool<DMRangedWeapon>("Slingshot", GameDataBuilder.Slingshot()));
            GameObject lullaby = GetOrMake(LullabyBoxPath, () => MakeTool<DMPurifier>("LullabyBox", GameDataBuilder.LullabyBox()));
            GameObject mapDevice = GetOrMake(MapDevicePath, () => MakeTool<DMMapDevice>("MapDevice", GameDataBuilder.MapDevice()));
            GameObject cosmetic = GetOrMake(CosmeticPickupPath, MakeCosmeticPickup);
            WithPart<DMToolGrip>(AssetDatabase.LoadAssetAtPath<GameObject>(MopPath), g => Reference(g, "settings", GameDataBuilder.MopGrip()));
            WithPart<DMSoils>(AssetDatabase.LoadAssetAtPath<GameObject>(MopPath), soils => Reference(soils, "settings", GameDataBuilder.MopSoil()));
            GameObject oldMop = GetOrMake(OldMopPath, MakeOldMop);
            FillEmpty(AssetDatabase.LoadAssetAtPath<GameObject>(BucketPath).GetComponent<DMCleanStation>(), "gives", GameDataBuilder.Water());
            PrefabUtility.SavePrefabAsset(AssetDatabase.LoadAssetAtPath<GameObject>(BucketPath));
            GameDataBuilder.Build();
            TakesHome(CartPath, "Cart");
            TakesHome(MopPath, "Mop");
            TakesHome(OldMopPath, "OldMop");
            TakesHome(KnittingNeedlePath, "KnittingNeedle");
            TakesHome(SlingshotPath, "Slingshot");
            TakesHome(LullabyBoxPath, "LullabyBox");
            TakesHome(MapDevicePath, "MapDevice");
            var prefabs = new List<GameObject>
            {
                WithPart<DMTossBoard>(WithPart<DMLearning>(WithNotes(WithPart<DMDeparture>(WithPart<DMQuestChoice>(WithPart<DMQuestWishes>(WithPart<DMFavors>(WithPart<DMWeatherSky>(WithPart<DMRoundSounds>(WithCollection(WithPart<DMToolsHome>(WithWorkshop(WithFriends(WithRoundNumbers(GetOrMake(GameStatePath, MakeGameState))))), cosmetic)))))))), l => Reference(l, "settings", GameDataBuilder.Learning()))),
                WithPart<DMDollEmote>(WithPart<DMDollExposure>(WithPart<DMDollLamp>(WithPocket(WithPart<DMDollEquipment>(WithPart<DMDollSounds>(WithPoint(WithThrow(WithDollNumbers(GetOrMake(DollPath, MakeDoll)))))))),
                    e => Reference(e, "settings", GameDataBuilder.Exposure())), e => Reference(e, "set", EmoteDataBuilder.Set())),
                WithPart<DMQuirkLook>(WithPart<DMQuirky>(WithPart<DMFearLook>(WithPart<DMFear>(GetOrMake(ValuablePath, MakeAntique), fear => Reference(fear, "settings", GameDataBuilder.Fear()))),
                    quirky => Reference(quirky, "set", GameDataBuilder.Quirks()))),
                GetOrMake(CottonBallPath, MakeCottonBall),
                GetOrMake(ToyPath, MakeToy),
                GetOrMake(HidingSpotPath, MakeHidingSpot),
                WithAbility<DMMimicAbility>(WithAbility<DMBellAbility>(WithAbility<DMCatchAbility>(WithPart<DMMonsterSounds>(WithHealth(WithPart<DMMonsterGait>(WithProfile(GetOrMake(ButlerPath, () => MakeMonster<DMButler>("CandleButler")), GameDataBuilder.Butler())), GameDataBuilder.ButlerHealth()),
                    s => FillMonsterSounds(s, DMSoundCue.ButlerStep, (DMMonsterState.Chase, DMSoundCue.Spotted, null), (DMMonsterState.Suspicious, DMSoundCue.MonsterDoubt, null),
                        (DMMonsterState.Patrol, DMSoundCue.MonsterGiveUp, new[] { DMMonsterState.Suspicious, DMMonsterState.Wary, DMMonsterState.Search }))), GameDataBuilder.ButlerCatch()), GameDataBuilder.ButlerBell()), GameDataBuilder.ButlerMimic()),
                WithAbility<DMChargeAbility>(WithAbility<DMCatchAbility>(WithPart<DMMonsterSounds>(WithHealth(WithPart<DMMonsterGait>(WithProfile(GetOrMake(BellHorsePath, () => MakeMonster<DMBellHorse>("BellHorse")), GameDataBuilder.BellHorse())), GameDataBuilder.BellHorseHealth()),
                    s => FillMonsterSounds(s, DMSoundCue.HorseStep, (DMMonsterState.Alert, DMSoundCue.HorseListen, null))), GameDataBuilder.BellHorseCatch()), GameDataBuilder.BellHorseCharge()),
                bucket,
                oldMop,
                cart,
                decoy,
                needle,
                slingshot,
                lullaby,
                mapDevice,
                cosmetic,
            };

            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(PrefabListPath);
            if (list == null)
            {
                list = ScriptableObject.CreateInstance<NetworkPrefabsList>();
                AssetDatabase.CreateAsset(list, PrefabListPath);
            }
            // Only what is missing: other builders and hand-made antiques add theirs to the same list.
            foreach (GameObject prefab in prefabs)
            {
                if (!list.Contains(prefab))
                {
                    list.Add(new NetworkPrefab { Prefab = prefab });
                }
            }
            EditorUtility.SetDirty(list);
            MonsterBookDataBuilder.Pages(AssetDatabase.LoadAssetAtPath<GameObject>(ButlerPath), AssetDatabase.LoadAssetAtPath<GameObject>(BellHorsePath));
            AssetDatabase.SaveAssets();
            Debug.Log($"[DreamMovers] {prefabs.Count} gameplay prefabs ready and {PrefabListPath}");
        }

        /// <summary>
        /// NGO keeps its own list of every network prefab in Assets/DefaultNetworkPrefabs.asset, outside the project
        /// folder. The game registers the list made here instead, so that one is turned off (Project Settings >
        /// Multiplayer > Netcode for GameObjects) and removed.
        /// </summary>
        static void StopDefaultPrefabList()
        {
            NetcodeForGameObjectsProjectSettings settings = NetcodeForGameObjectsProjectSettings.instance;
            if (settings.GenerateDefaultNetworkPrefabs)
            {
                settings.GenerateDefaultNetworkPrefabs = false;
                typeof(NetcodeForGameObjectsProjectSettings).GetMethod("SaveSettings", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(settings, null);
            }
            if (AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(settings.NetworkPrefabsPath) != null)
            {
                AssetDatabase.DeleteAsset(settings.NetworkPrefabsPath);
            }
        }

        static GameObject GetOrMake(string path, System.Func<GameObject> make)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return existing != null ? existing : Save(path, make());
        }

        static GameObject Save(string path, GameObject root)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            // NGO fills the network ID (GlobalObjectIdHash) in NetworkObject.OnValidate, which a prefab saved from a
            // script (or in batch mode) never gets; without it every prefab has ID 0 and spawning fails.
            var networkObject = prefab.GetComponent<NetworkObject>();
            typeof(NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(networkObject, null);
            EditorUtility.SetDirty(prefab);
            AssetDatabase.SaveAssetIfDirty(prefab);
            return prefab;
        }

        static GameObject MakeGameState()
        {
            var root = new GameObject("GameState");
            root.AddComponent<NetworkObject>();
            root.AddComponent<DMGameState>();
            root.AddComponent<DMSoloPause>();
            var effects = root.AddComponent<DMRoundEffects>();
            Reference(effects, "shardMaterial", GameDataBuilder.ShardMaterial());
            Reference(effects, "sparkMaterial", GameDataBuilder.SparkMaterial());
            Reference(effects, "moments", GameDataBuilder.Moments());
            return root;
        }

        /// <summary>
        /// Voice, pings and their corner of the screen on the room's state. A prefab made before them gets only what is
        /// missing; everything set by hand stays.
        /// </summary>
        static GameObject WithFriends(GameObject prefab)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
            {
                GameObject root = scope.prefabContentsRoot;
                if (root.GetComponent<DMVoiceChat>() == null)
                {
                    Reference(root.AddComponent<DMVoiceChat>(), "settings", GameDataBuilder.Voice());
                }
                if (root.GetComponent<DMVoiceKeeper>() == null)
                {
                    Reference(root.AddComponent<DMVoiceKeeper>(), "settings", GameDataBuilder.VoiceMemory());
                }
                if (root.GetComponent<DMConnectionWatch>() == null)
                {
                    Reference(root.AddComponent<DMConnectionWatch>(), "settings", GameDataBuilder.Connection());
                }
                if (root.GetComponent<DMQuickTalk>() == null)
                {
                    Reference(root.AddComponent<DMQuickTalk>(), "set", TalkDataBuilder.Set());
                }
                if (root.GetComponentInChildren<DMFriendsHud>(true) == null)
                {
                    HudUIBuilder.AddFriendsTo(root.transform);
                }
                GameObject friends = root.GetComponentInChildren<DMFriendsHud>(true).gameObject;
                if (friends.GetComponent<DMNameTags>() == null)
                {
                    friends.AddComponent<DMNameTags>();
                }
                if (friends.GetComponent<DMPointMarks>() == null)
                {
                    friends.AddComponent<DMPointMarks>();
                }
                if (friends.GetComponent<DMRescueMarks>() == null)
                {
                    friends.AddComponent<DMRescueMarks>();
                }
                if (friends.GetComponent<DMSoundCaptions>() == null)
                {
                    friends.AddComponent<DMSoundCaptions>();
                }
                if (friends.GetComponent<DMTalkView>() == null)
                {
                    friends.AddComponent<DMTalkView>();
                }
                if (friends.GetComponent<DMOldToolsGuide>() == null)
                {
                    friends.AddComponent<DMOldToolsGuide>();
                }
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>The run between dreams and its settlement screen, in the same way.</summary>
        static GameObject WithWorkshop(GameObject prefab)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
            {
                GameObject root = scope.prefabContentsRoot;
                if (root.GetComponent<DMWorkshop>() == null)
                {
                    Reference(root.AddComponent<DMWorkshop>(), "rules", GameDataBuilder.Workshop());
                }
                if (root.GetComponent<DMLoadouts>() == null)
                {
                    root.AddComponent<DMLoadouts>();
                }
                if (root.GetComponentInChildren<DMHotbar>(true) == null)
                {
                    HudUIBuilder.AddHotbarTo(root.transform);
                }
                if (root.GetComponentInChildren<DMToolHud>(true) == null)
                {
                    HudUIBuilder.AddToolTo(root.transform);
                }
                if (root.GetComponentInChildren<DMSpectateBar>(true) == null)
                {
                    HudUIBuilder.AddSpectateTo(root.transform);
                }
                if (root.GetComponentInChildren<DMWheel>(true) == null)
                {
                    HudUIBuilder.AddEmotesTo(root.transform);
                }
                if (root.GetComponentInChildren<DMPrompts>(true) == null)
                {
                    HudUIBuilder.AddPromptsTo(root.transform);
                }
                if (root.GetComponentInChildren<DMDepartureView>(true) == null)
                {
                    HudUIBuilder.AddDepartureTo(root.transform);
                }
                if (root.GetComponentInChildren<DMResultView>(true) == null)
                {
                    WorkshopUIBuilder.AddResultTo(root.transform);
                }
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>What players collect: handing out, counting toward challenges, and the note when something new comes in.</summary>
        static GameObject WithCollection(GameObject prefab, GameObject pickup)
        {
            WithPart<DMDreamTally>(WithPart<DMCosmeticExchange>(prefab, exchange => Reference(exchange, "pickupPrefab", pickup.GetComponent<DMCosmeticPickup>())));
            string path = AssetDatabase.GetAssetPath(prefab);
            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
            {
                if (scope.prefabContentsRoot.GetComponentInChildren<DMCollectionNote>(true) == null)
                {
                    WorkshopUIBuilder.AddCollectionNoteTo(scope.prefabContentsRoot.transform);
                }
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>What is written down about a dream: titles for its end, the monsters met in it, and its log.</summary>
        static GameObject WithNotes(GameObject prefab) =>
            WithPart<DMRunRecorder>(WithPart<DMMonsterSighting>(WithPart<DMDeedWatch>(WithPart<DMTitles>(prefab, titles => Reference(titles, "set", TitleDataBuilder.Set())))));

        /// <summary>Adds a part to a prefab made before the part existed. One that is there already stays as it is.</summary>
        /// <summary>It can be carried out of a dream, and is this on the shelf then. A variant has its base's part, not its base's thing.</summary>
        static void TakesHome(string path, string equipment)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            DMEquipmentData item = GameDataBuilder.EquipmentOf(equipment);
            WithPart<DMTakeHome>(prefab);
            var part = prefab.GetComponent<DMTakeHome>();
            var inherited = PrefabUtility.GetCorrespondingObjectFromSource(part);
            if (part.Item == null || (inherited != null && part.Item == inherited.Item))
            {
                Reference(part, "item", item);
                PrefabUtility.SavePrefabAsset(prefab);
            }
        }

        static GameObject WithPart<T>(GameObject prefab, System.Action<T> fill = null) where T : Component
        {
            if (prefab.GetComponent<T>() != null)
            {
                return prefab;
            }
            string path = AssetDatabase.GetAssetPath(prefab);
            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
            {
                T part = scope.prefabContentsRoot.AddComponent<T>();
                fill?.Invoke(part);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static void FillMonsterSounds(DMMonsterSounds sounds, DMSoundCue step, params (DMMonsterState state, DMSoundCue cue, DMMonsterState[] from)[] whenIn)
        {
            var serialized = new SerializedObject(sounds);
            serialized.FindProperty("step").intValue = (int)step;
            SerializedProperty states = serialized.FindProperty("states");
            states.arraySize = whenIn.Length;
            for (int i = 0; i < whenIn.Length; i++)
            {
                SerializedProperty one = states.GetArrayElementAtIndex(i);
                one.FindPropertyRelative("state").intValue = (int)whenIn[i].state;
                one.FindPropertyRelative("cue").intValue = (int)whenIn[i].cue;
                SerializedProperty from = one.FindPropertyRelative("from");
                from.arraySize = whenIn[i].from?.Length ?? 0;
                for (int k = 0; k < from.arraySize; k++)
                {
                    from.GetArrayElementAtIndex(k).intValue = (int)whenIn[i].from[k];
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Reference(Component target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject MakeDoll()
        {
            var root = new GameObject("DollPlayer");
            // The level generator's checks look for the player by this tag.
            root.tag = "Player";
            root.AddComponent<CharacterController>();
            root.AddComponent<NetworkObject>();
            NetworkTransform sync = root.AddComponent<NetworkTransform>();
            // The owner moves its doll; only position and yaw matter (pitch is a separate synced value).
            sync.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            sync.SyncRotAngleX = false;
            sync.SyncRotAngleZ = false;
            sync.SyncScaleX = sync.SyncScaleY = sync.SyncScaleZ = false;
            root.AddComponent<DMDoll>();
            root.AddComponent<DMGrab>();
            return root;
        }

        static GameObject MakeAntique()
        {
            var root = new GameObject("Valuable");
            ValuableParts.AddCarryBase(root);
            root.AddComponent<DMValuable>();
            ValuableParts.AddAntiqueParts(root);
            return root;
        }

        static GameObject MakeCart()
        {
            var root = new GameObject("Cart");
            ValuableParts.AddCarryBase(root);
            root.AddComponent<DMCart>();
            return root;
        }

        static GameObject MakeTool<T>(string name, DMHandToolData data) where T : DMToolWork
        {
            var root = new GameObject(name);
            ValuableParts.AddCarryBase(root);
            Reference(root.AddComponent<DMHandTool>(), "data", data);
            root.AddComponent<T>();
            return root;
        }

        static GameObject MakeCosmeticPickup()
        {
            var root = new GameObject("CosmeticPickup");
            ValuableParts.AddCarryBase(root);
            root.AddComponent<DMCosmeticPickup>();
            return root;
        }

        static GameObject MakeDecoy()
        {
            var root = new GameObject("Decoy");
            ValuableParts.AddCarryBase(root);
            root.AddComponent<DMDecoy>();
            return root;
        }

        /// <summary>A caught player: carried and brought back like an antique, but soft, so it never cracks or makes a sound.</summary>
        static GameObject MakeCottonBall()
        {
            var root = new GameObject("CottonBall");
            ValuableParts.AddCarryBase(root);
            root.AddComponent<DMCottonBall>();
            root.AddComponent<DMDeliverable>();
            return root;
        }

        /// <summary>Something to throw about in the workshop. What it is comes from the toy list.</summary>
        static GameObject MakeToy()
        {
            var root = new GameObject("Toy");
            ValuableParts.AddCarryBase(root);
            Reference(root.AddComponent<DMToy>(), "settings", GameDataBuilder.Toys());
            return root;
        }

        /// <summary>The cleaning scenes' bucket, for a dream that puts it in while playing. A variant, so its look follows the original.</summary>
        static GameObject MakeSpawnedBucket()
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BucketPath));
            root.AddComponent<NetworkObject>();
            return root;
        }

        /// <summary>The mop, with its own name and its own number of stains.</summary>
        static GameObject MakeOldMop()
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MopPath));
            root.name = "OldMop";
            Reference(root.GetComponent<DMSoils>(), "settings", GameDataBuilder.OldMopSoil());
            var mop = new SerializedObject(root.GetComponent<DMMop>());
            mop.FindProperty("toolName").stringValue = "낡은 대걸레";
            mop.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        static GameObject MakeHidingSpot()
        {
            var root = new GameObject("HidingSpot");
            root.AddComponent<NetworkObject>();
            root.AddComponent<DMHidingSpot>();
            return root;
        }

        /// <summary>One dream run's numbers, unless it has some already.</summary>
        static GameObject WithRoundNumbers(GameObject prefab)
        {
            FillEmpty(prefab.GetComponent<DMGameState>(), "settings", GameDataBuilder.Round());
            FillEmpty(prefab.GetComponent<DMRoundEffects>(), "sparkMaterial", GameDataBuilder.SparkMaterial());
            FillEmpty(prefab.GetComponent<DMRoundEffects>(), "moments", GameDataBuilder.Moments());
            PrefabUtility.SavePrefabAsset(prefab);
            return prefab;
        }

        /// <summary>The doll's and its thread's numbers, unless it has some already.</summary>
        static GameObject WithDollNumbers(GameObject prefab)
        {
            FillEmpty(prefab.GetComponent<DMDoll>(), "settings", GameDataBuilder.Doll());
            FillEmpty(prefab.GetComponent<DMGrab>(), "settings", GameDataBuilder.Grab());
            PrefabUtility.SavePrefabAsset(prefab);
            return prefab;
        }

        static GameObject WithThrow(GameObject prefab) =>
            WithPart<DMThrow>(prefab, t => Reference(t, "settings", GameDataBuilder.Throw()));

        static GameObject WithPoint(GameObject prefab) =>
            WithPart<DMPointer>(prefab, p => Reference(p, "settings", GameDataBuilder.Point()));

        static GameObject WithPocket(GameObject prefab) =>
            WithPart<DMPocket>(prefab, pocket => Reference(pocket, "settings", GameDataBuilder.Pocket()));

        static void FillEmpty(Component target, string field, Object value)
        {
            if (new SerializedObject(target).FindProperty(field).objectReferenceValue == null)
            {
                Reference(target, field, value);
            }
        }

        /// <summary>Its numbers, unless it has some already.</summary>
        static GameObject WithProfile(GameObject prefab, DMMonsterProfile profile)
        {
            var monster = prefab.GetComponent<DMMonster>();
            if (monster.Profile == null)
            {
                Reference(monster, "profile", profile);
                PrefabUtility.SavePrefabAsset(prefab);
            }
            return prefab;
        }

        /// <summary>It can be driven off, and shows when it is hurt.</summary>
        static GameObject WithHealth(GameObject prefab, DMHealthSettings settings) =>
            WithPart<DMMonsterHurtLook>(WithPart<DMMonsterHealth>(prefab, h => Reference(h, "settings", settings)));

        /// <summary>It can do this, and its body moves with it.</summary>
        static GameObject WithAbility<T>(GameObject prefab, DMAbilitySettings settings) where T : DMMonsterAbility =>
            WithPart<DMMonsterPose>(WithPart<T>(prefab, a => Reference(a, "settings", settings)));

        static GameObject MakeMonster<T>(string name) where T : DMMonster
        {
            var root = new GameObject(name);
            root.AddComponent<NavMeshAgent>().enabled = false;
            root.AddComponent<NetworkObject>();
            NetworkTransform sync = root.AddComponent<NetworkTransform>();
            sync.SyncRotAngleX = false;
            sync.SyncRotAngleZ = false;
            sync.SyncScaleX = sync.SyncScaleY = sync.SyncScaleZ = false;
            root.AddComponent<T>();
            return root;
        }
    }
}
