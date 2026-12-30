using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Character test scene: imports the rigged dolls as Humanoids, makes their materials, animator and prefabs, and
    /// stands them side by side on a plain floor so a motion can be judged on all of them at once.
    /// Only the fox file holds clips; every other doll has the same skeleton and plays the fox's through Humanoid.
    /// Press Play to watch every clip in turn. Three dolls wear the Christmas charms and two the dream-mending ones:
    /// badges sit flat on the cloth, the rest hang from a safety pin and swing. Nothing in the game refers to these files.
    /// A second scene, BackPieceTest, shows the 24 wings, bags and tools worn on the back, one doll each, a row per theme.
    /// Charm models come from ArtSource/Tripo (export_charms.py).
    /// Menu: Dream Movers/Build Character Test. Batch: -executeMethod DreamMovers.Editor.CharacterTestBuilder.Build
    /// </summary>
    public static class CharacterTestBuilder
    {
        internal const string Folder = "Assets/_Sandbox/CharacterTest";
        const string Fox = "PC_Fox";
        static readonly string[] Dolls = { Fox, "PC_Bear", "PC_Monkey", "PC_Rabbit", "PC_Mouse" };
        internal const string ControllerPath = Folder + "/" + Fox + "/AC_PC_Fox.controller";
        const string CharmFolder = Folder + "/Charms";
        const string ScenePath = Folder + "/CharacterTest.unity";
        const string BackScenePath = Folder + "/BackPieceTest.unity";

        /// <summary>Where a charm goes: x and height on the doll, and whether it is on the back.</summary>
        static readonly Dictionary<string, (Vector2 at, bool back)> Spots = new()
        {
            ["Chest"] = (new Vector2(-0.085f, 0.56f), false),
            ["ChestHang"] = (new Vector2(0.062f, 0.572f), false),
            ["WaistHangL"] = (new Vector2(-0.095f, 0.435f), false),
            ["WaistHangR"] = (new Vector2(0.095f, 0.435f), false),
            ["Hood"] = (new Vector2(0.13f, 0.93f), false),
            ["Back"] = (new Vector2(0f, 0.51f), true),
            ["BackHang"] = (new Vector2(0.09f, 0.46f), true)
        };

        static readonly Dictionary<string, (string spot, string charm)[]> Outfits = new()
        {
            ["PC_Fox"] = new[] { ("Chest", "XmasWreath"), ("Hood", "XmasHolly"), ("Back", "XmasSnowflake"), ("ChestHang", "OrnBall"), ("WaistHangL", "OrnCandycane"), ("WaistHangR", "XmasBells") },
            ["PC_Bear"] = new[] { ("Chest", "XmasReindeer"), ("Hood", "XmasBow"), ("Back", "XmasMitten"), ("ChestHang", "OrnStocking"), ("WaistHangL", "OrnStar"), ("WaistHangR", "OrnPinecone"), ("BackHang", "OrnGingerbread") },
            ["PC_Rabbit"] = new[] { ("Chest", "XmasCandy"), ("Hood", "XmasMistletoe"), ("Back", "XmasHat"), ("ChestHang", "OrnSnowman"), ("WaistHangL", "OrnGift"), ("WaistHangR", "OrnTree"), ("BackHang", "OrnBell") },
            ["PC_Monkey"] = new[] { ("Chest", "CharmMoon"), ("Hood", "CharmButton"), ("Back", "CharmCloud"), ("WaistHangL", "CharmKey"), ("WaistHangR", "CharmSpool") },
            ["PC_Mouse"] = new[] { ("Chest", "CharmSheep"), ("Hood", "CharmHeart"), ("ChestHang", "CharmLock"), ("WaistHangL", "CharmPincushion"), ("WaistHangR", "CharmBottle") }
        };

        /// <summary>What is worn on the back, a row per theme. A doll keeps its own charms only where they suit the theme.</summary>
        static readonly (string doll, string piece)[][] BackRows =
        {
            new[] { (Fox, "BackAngel"), ("PC_Bear", "BackSack"), ("PC_Rabbit", "BackPresent"), ("PC_Monkey", "BackHouse"), ("PC_Mouse", "BackRibbon"), ("PC_Bear", "BackSled") },
            new[] { (Fox, "BackPatchwing"), ("PC_Mouse", "BackBasket"), ("PC_Bear", "BackWindkey"), ("PC_Monkey", "BackSpools"), ("PC_Rabbit", "BackBigbutton"), ("PC_Mouse", "BackNeedles") },
            new[] { ("PC_Mouse", "BackBatwing"), ("PC_Bear", "BackVacuum"), ("PC_Monkey", "BackLantern"), ("PC_Rabbit", "BackCatcher"), (Fox, "BackBedroll"), ("PC_Monkey", "BackShield") },
            new[] { ("PC_Rabbit", "BackStarwing"), ("PC_Mouse", "BackMoonbag"), (Fox, "BackComet"), ("PC_Bear", "BackRocket"), ("PC_Monkey", "BackPlanet"), (Fox, "BackCape") }
        };
        static readonly string[] ChristmasDolls = { Fox, "PC_Bear", "PC_Rabbit" };

        /// <summary>Wings are worn a little higher than bags, which must stay clear of the hood.</summary>
        const float WingHeight = 0.5f;
        const float BagHeight = 0.46f;

        /// <summary>These already have a loop or a bail on top, so a metal ring is enough; the others hang from a cord.</summary>
        static readonly string[] OnRing = { "OrnBall", "OrnStocking", "OrnBell", "XmasBells", "CharmKey", "CharmLock" };

        const int Width = 1920;
        const int HeightPx = 1080;

        internal static string ModelPath(string doll) => $"{Folder}/{doll}/SK_{doll}.fbx";

        [MenuItem("Dream Movers/Build Character Test")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            float scale = ImportFox();
            foreach (string doll in Dolls.Where(d => d != Fox))
            {
                ImportModel(doll, scale);
            }
            AnimatorController controller = MakeController();
            GameObject[] prefabs = Dolls.Select(d => MakeDoll(d, controller)).ToArray();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.GetComponent<Renderer>().sharedMaterial = MakeFloorMaterial();
            const float gap = 0.95f;
            for (int i = 0; i < prefabs.Length; i++)
            {
                Place(prefabs[i], Dolls[i], (i - (prefabs.Length - 1) / 2f) * gap, 180f);
            }
            Camera camera = Camera.main;
            camera.transform.position = new Vector3(0f, 0.85f, -6.4f);
            camera.transform.LookAt(new Vector3(0f, 0.62f, 0f));
            camera.fieldOfView = 24f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.86f, 0.83f, 0.92f);
            Object.FindFirstObjectByType<Light>().transform.rotation = Quaternion.Euler(40f, 25f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[DreamMovers] built {ScenePath}");
            BuildBackScene();
        }

        /// <summary>Needs the doll prefabs, so it runs after them.</summary>
        static void BuildBackScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.GetComponent<Renderer>().sharedMaterial = MakeFloorMaterial();
            for (int row = 0; row < BackRows.Length; row++)
            {
                for (int i = 0; i < BackRows[row].Length; i++)
                {
                    (string name, string piece) = BackRows[row][i];
                    var doll = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{name}/{name}.prefab"));
                    doll.name = piece;
                    bool suits = (row == 0) == ChristmasDolls.Contains(name);
                    foreach (DMClothSocket socket in doll.GetComponentsInChildren<DMClothSocket>())
                    {
                        if (!suits || socket.name.StartsWith("Socket_Back")) socket.gameObject.SetActive(false);
                    }
                    bool wings = piece.EndsWith("wing") || piece == "BackAngel";
                    Wear(wings ? MakeWings(piece) : MakeBadge(piece), doll, "Socket_BackPiece", new Vector2(0f, wings ? WingHeight : BagHeight), true, true);
                    doll.transform.position = new Vector3((i - 2.5f) * 1.05f, 0f, row * 1.6f);
                }
            }
            Camera camera = Camera.main;
            camera.transform.position = new Vector3(0f, 4.2f, -9.5f);
            camera.transform.LookAt(new Vector3(0f, 0.3f, 2f));
            camera.fieldOfView = 32f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.86f, 0.83f, 0.92f);
            Object.FindFirstObjectByType<Light>().transform.rotation = Quaternion.Euler(40f, 25f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);
            EditorSceneManager.SaveScene(scene, BackScenePath);
            Debug.Log($"[DreamMovers] built {BackScenePath}");
        }

        static GameObject MakeDoll(string doll, AnimatorController controller)
        {
            Material material = MakeMaterial(doll);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(doll)));
            foreach (Renderer part in instance.GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterial = material;
            }
            var animator = instance.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            foreach ((string spot, string charm) in Outfits[doll])
            {
                Wear(spot.Contains("Hang") ? MakeHanging(charm) : MakeBadge(charm), instance, "Socket_" + spot, Spots[spot].at, Spots[spot].back);
            }
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, $"{Folder}/{doll}/{doll}.prefab");
            Object.DestroyImmediate(instance);
            return prefab;
        }

        /// <summary>
        /// Ears included, the fox is as tall as the game's player capsule. The other dolls have the same body size in
        /// their files, so they take the same scale and only their ears reach higher or lower.
        /// </summary>
        static float ImportFox()
        {
            ImportModel(Fox, 1f);
            float scale = DMDoll.StandingHeight / Height(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(Fox)));
            ImportModel(Fox, scale);
            return scale;
        }

        internal static void ImportModel(string doll, float scale)
        {
            string path = ModelPath(doll);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.globalScale = scale;
            importer.SaveAndReimport();
            Debug.Log($"[DreamMovers] {doll} height {Height(AssetDatabase.LoadAssetAtPath<GameObject>(path)):0.000} m, import scale {scale:0.000}");

            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                clip.name = "A_PC_" + clip.takeName.Split('|').Last();
                clip.loopTime = true;
                // the doll stays on its spot; the game moves the player itself
                clip.lockRootRotation = clip.lockRootHeightY = clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = clip.keepOriginalPositionY = clip.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();

            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                throw new System.InvalidOperationException($"{path} has no valid Humanoid avatar");
            }
            Debug.Log($"[DreamMovers] {doll} humanoid ok, clips: {string.Join(", ", clips.Select(c => c.name))}");
        }

        /// <summary>Height of the mesh as it stands; renderer bounds are padded for animation, so they are no use here.</summary>
        static float Height(GameObject model)
        {
            var instance = Object.Instantiate(model);
            var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>();
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            float[] ys = baked.vertices.Select(v => skin.transform.TransformPoint(v).y).ToArray();
            Object.DestroyImmediate(baked);
            Object.DestroyImmediate(instance);
            return ys.Max() - ys.Min();
        }

        /// <summary>
        /// Puts a charm on the doll's front, or its back, at (x, height). It sits under an empty socket that follows that spot of
        /// cloth, +Z pointing out of it, so another charm can take its place. An upright one points straight out instead,
        /// so that a bag stands and does not lean with the slope of the back.
        /// </summary>
        static void Wear(GameObject charm, GameObject doll, string socketName, Vector2 spot, bool back, bool upright = false)
        {
            var skin = doll.GetComponentInChildren<SkinnedMeshRenderer>();
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            var surface = new GameObject("Surface").AddComponent<MeshCollider>();
            surface.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
            surface.transform.localScale = skin.transform.lossyScale;
            surface.sharedMesh = baked;
            if (!Touch(surface, spot, back, out RaycastHit hit))
            {
                throw new System.InvalidOperationException($"{socketName}: no cloth at {spot}");
            }
            // one triangle of knitting can lean anywhere, so the charm takes the slope of the cloth around it
            Vector3 normal = Vector3.zero;
            for (int x = -2; x <= 2; x++)
            {
                for (int y = -2; y <= 2; y++)
                {
                    if (Touch(surface, spot + new Vector2(x, y) * 0.01f, back, out RaycastHit near)
                        && Mathf.Abs(near.point.z - hit.point.z) < 0.03f)
                    {
                        normal += near.normal;
                    }
                }
            }
            if (upright) normal = back ? Vector3.back : Vector3.forward;
            Dictionary<Transform, float> bones = BonesAt(skin, hit);
            Object.DestroyImmediate(surface.gameObject);
            Object.DestroyImmediate(baked);

            Transform socket = new GameObject(socketName).transform;
            socket.SetPositionAndRotation(hit.point, Quaternion.LookRotation(normal, Vector3.up));
            socket.SetParent(doll.transform, true);
            socket.gameObject.AddComponent<DMClothSocket>().Bind(bones);
            PrefabUtility.InstantiatePrefab(charm, socket);
            Debug.Log($"[DreamMovers] {socketName} at {hit.point:0.000} facing {normal.normalized:0.00} on {string.Join(", ", bones.Select(b => $"{b.Key.name} {b.Value:0.00}"))}");
        }

        static bool Touch(Collider surface, Vector2 spot, bool back, out RaycastHit hit)
        {
            var ray = new Ray(new Vector3(spot.x, spot.y, back ? -2f : 2f), back ? Vector3.forward : Vector3.back);
            return surface.Raycast(ray, out hit, 4f);
        }

        /// <summary>The bones that move the hit spot, and how much each one does.</summary>
        static Dictionary<Transform, float> BonesAt(SkinnedMeshRenderer skin, RaycastHit hit)
        {
            BoneWeight[] weights = skin.sharedMesh.boneWeights;
            int[] corners = skin.sharedMesh.triangles;
            var bones = new Dictionary<Transform, float>();
            for (int i = 0; i < 3; i++)
            {
                BoneWeight w = weights[corners[hit.triangleIndex * 3 + i]];
                float share = hit.barycentricCoordinate[i];
                foreach ((int index, float weight) in new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) })
                {
                    if (weight <= 0f) continue;
                    Transform bone = skin.bones[index];
                    bones[bone] = bones.GetValueOrDefault(bone) + weight * share;
                }
            }
            return bones;
        }

        /// <summary>A badge: its flat back rests on the cloth.</summary>
        static GameObject MakeBadge(string charm)
        {
            var root = new GameObject("Charm_" + charm);
            Part(root.transform, charm, Vector3.zero);
            return SaveCharm(root);
        }

        /// <summary>The file holds the two wings apart, each with its pivot at its root.</summary>
        static GameObject MakeWings(string charm)
        {
            var root = new GameObject("Charm_" + charm);
            // the back bulges below the roots, so the wings stand off it a little
            Part(root.transform, charm, new Vector3(0f, 0f, 0.025f));
            Transform[] wings = root.GetComponentsInChildren<MeshFilter>().Select(m => m.transform)
                .OrderBy(t => t.TransformPoint(t.GetComponent<MeshFilter>().sharedMesh.bounds.center).x).ToArray();
            root.AddComponent<DMWings>().Setup(wings[0], wings[1]);
            return SaveCharm(root);
        }

        /// <summary>A safety pin on the cloth, and the charm swinging below it on a ring or a cord.</summary>
        static GameObject MakeHanging(string charm)
        {
            var root = new GameObject("Charm_" + charm);
            Bounds pin = Part(root.transform, "PartPin", Vector3.zero);
            Transform swing = new GameObject("Swing").transform;
            swing.SetParent(root.transform, false);
            swing.localPosition = new Vector3(0f, 0f, pin.max.z);
            Bounds link = Part(swing, OnRing.Contains(charm) ? "PartRing" : "PartLoop", Vector3.zero);
            // the charm's top overlaps the end of the link a little, so no gap shows while it swings
            Vector3 top = new(0f, link.min.y * 0.9f, 0f);
            Bounds body = Part(swing, charm, top);
            float length = -top.y - body.center.y;
            // a bulky charm held off by its full depth would stick out sideways; it may sink into the wool a little
            swing.gameObject.AddComponent<DMDangle>().Setup(length, Mathf.Min(body.extents.z, 0.3f * length));
            return SaveCharm(root);
        }

        /// <summary>Adds a charm model and returns its bounds, measured from its own pivot.</summary>
        static Bounds Part(Transform parent, string name, Vector3 position)
        {
            string asset = "Charm_" + name;
            string path = $"{CharmFolder}/{asset}/SM_{asset}.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.animationType = ModelImporterAnimationType.None;
                importer.SaveAndReimport();
            }
            var part = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            part.name = name;
            Material material = CharmMaterial(asset);
            foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
            // Once the decor is baked into an atlas (Dream Movers/아틀라스 다시 굽기), the prefab takes the baked mesh and material.
            AtlasPrefabs.Swap(part);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            return part.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
        }

        static GameObject SaveCharm(GameObject root)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{CharmFolder}/{root.name}/{root.name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static Material CharmMaterial(string asset)
        {
            string textures = $"{CharmFolder}/{asset}/T_{asset}_";
            Material material = LoadOrCreate($"{CharmFolder}/{asset}/M_{asset}.mat");
            material.SetTexture("_BaseMap", LoadTexture(textures + "BC.png", TextureImporterType.Default, true));
            material.SetTexture("_BumpMap", LoadTexture(textures + "N.png", TextureImporterType.NormalMap, false));
            material.SetTexture("_MetallicGlossMap", LoadTexture(textures + "MS.png", TextureImporterType.Default, false));
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetFloat("_Smoothness", 1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Texture2D LoadTexture(string path, TextureImporterType type, bool color)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != type || (type == TextureImporterType.Default && importer.sRGBTexture != color))
            {
                importer.textureType = type;
                if (type == TextureImporterType.Default) importer.sRGBTexture = color;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material MakeMaterial(string doll)
        {
            string colorPath = $"{Folder}/{doll}/T_{doll}_BC.png";
            string normalPath = $"{Folder}/{doll}/T_{doll}_N.png";
            var normal = (TextureImporter)AssetImporter.GetAtPath(normalPath);
            normal.textureType = TextureImporterType.NormalMap;
            normal.maxTextureSize = 4096;
            normal.SaveAndReimport();
            var color = (TextureImporter)AssetImporter.GetAtPath(colorPath);
            color.maxTextureSize = 4096;
            color.SaveAndReimport();

            Material material = LoadOrCreate($"{Folder}/{doll}/M_{doll}.mat");
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(colorPath));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
        }

        internal static Material MakeFloorMaterial()
        {
            Material material = LoadOrCreate(Folder + "/M_Floor.mat");
            material.SetColor("_BaseColor", new Color(0.62f, 0.6f, 0.68f));
            material.SetFloat("_Smoothness", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Material LoadOrCreate(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        /// <summary>One state per clip; each plays once and hands over to the next.</summary>
        static AnimatorController MakeController()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            var states = new List<AnimatorState>();
            foreach (AnimationClip clip in Clips())
            {
                AnimatorState state = machine.AddState(clip.name);
                state.motion = clip;
                states.Add(state);
            }
            machine.defaultState = states.FirstOrDefault(s => s.name == "A_PC_idle") ?? states[0];
            for (int i = 0; i < states.Count; i++)
            {
                AnimatorStateTransition next = states[i].AddTransition(states[(i + 1) % states.Count]);
                next.hasExitTime = true;
                next.exitTime = 1f;
                next.duration = 0.15f;
            }
            AssetDatabase.SaveAssets();
            return controller;
        }

        static IEnumerable<AnimationClip> Clips() => AssetDatabase.LoadAllAssetsAtPath(ModelPath(Fox))
            .OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).OrderBy(c => c.name);

        static void Place(GameObject prefab, string name, float x, float yaw)
        {
            var doll = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            doll.name = name;
            doll.transform.SetPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, yaw, 0f));
        }

        /// <summary>
        /// Renders clips frame by frame (30 fps) into one folder per clip.
        /// Batch: -executeMethod DreamMovers.Editor.CharacterTestBuilder.Capture -captureDir &lt;folder&gt; [-clips idle,greet_02]
        /// [-turn 180] turns every doll by that many degrees, to see the side or the back.
        /// </summary>
        public static void Capture()
        {
            string dir = "Recordings/CharacterTest";
            string[] only = null;
            float turn = 0f;
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-captureDir") dir = args[i + 1];
                if (args[i] == "-turn") turn = float.Parse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture);
                if (args[i] == "-clips") only = args[i + 1].Split(',').Select(c => "A_PC_" + c).ToArray();
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Animator[] dolls = Object.FindObjectsByType<Animator>(FindObjectsSortMode.None);
            foreach (Animator doll in dolls) doll.transform.Rotate(0f, turn, 0f);
            DMClothSocket[] sockets = Object.FindObjectsByType<DMClothSocket>(FindObjectsSortMode.None);
            DMDangle[] dangles = Object.FindObjectsByType<DMDangle>(FindObjectsSortMode.None);
            foreach (SkinnedMeshRenderer skin in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                skin.forceMatrixRecalculationPerRender = true;
                skin.updateWhenOffscreen = true;
            }
            var target = new RenderTexture(Width, HeightPx, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var image = new Texture2D(Width, HeightPx, TextureFormat.RGB24, false);
            Camera.main.targetTexture = target;
            foreach (AnimationClip clip in Clips().Where(c => only == null || only.Contains(c.name)))
            {
                string folder = Path.Combine(dir, clip.name);
                Directory.CreateDirectory(folder);
                int frames = Mathf.CeilToInt(Mathf.Min(clip.length, 8f) * 30f);
                for (int f = 0; f < frames; f++)
                {
                    foreach (Animator doll in dolls)
                    {
                        doll.Play(clip.name, 0, f / 30f / clip.length);
                        doll.Update(0f);
                    }
                    // LateUpdate does not run here, so the charms are moved by hand
                    foreach (DMClothSocket socket in sockets) socket.Follow();
                    foreach (DMDangle dangle in dangles)
                    {
                        if (f == 0) dangle.ResetSwing();
                        else dangle.Step(1f / 30f);
                    }
                    Camera.main.Render();
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, Width, HeightPx), 0, 0);
                    image.Apply();
                    File.WriteAllBytes(Path.Combine(folder, f.ToString("0000") + ".jpg"), image.EncodeToJPG(92));
                }
                Debug.Log($"[DreamMovers] captured {clip.name}: {clip.length:0.00}s, {frames} frames");
            }
            RenderTexture.active = null;
            Camera.main.targetTexture = null;
        }
    }
}
