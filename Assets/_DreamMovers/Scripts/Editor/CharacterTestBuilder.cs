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
    /// Character test scene: imports the rigged fox doll as a Humanoid, makes its material, animator and prefab, and
    /// stands three of them (front, side, back) on a plain floor so a motion can be judged from every side at once.
    /// Press Play to watch every clip in turn. Nothing in the game refers to these files.
    /// Menu: Dream Movers/Build Character Test. Batch: -executeMethod DreamMovers.Editor.CharacterTestBuilder.Build
    /// </summary>
    public static class CharacterTestBuilder
    {
        const string Folder = "Assets/_Sandbox/CharacterTest";
        const string Doll = Folder + "/PC_Fox";
        const string ModelPath = Doll + "/SK_PC_Fox.fbx";
        const string ControllerPath = Doll + "/AC_PC_Fox.controller";
        const string PrefabPath = Doll + "/PC_Fox.prefab";
        const string ScenePath = Folder + "/CharacterTest.unity";

        [MenuItem("Dream Movers/Build Character Test")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            ImportModel();
            Material material = MakeMaterial();
            AnimatorController controller = MakeController();

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
            foreach (Renderer part in instance.GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterial = material;
            }
            var animator = instance.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            Object.DestroyImmediate(instance);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.GetComponent<Renderer>().sharedMaterial = MakeFloorMaterial();
            Place(prefab, "Fox_Front", -0.85f, 180f);
            Place(prefab, "Fox_Side", 0f, 90f);
            Place(prefab, "Fox_Back", 0.85f, 0f);
            Camera camera = Camera.main;
            camera.transform.position = new Vector3(0f, 0.75f, -3.9f);
            camera.transform.LookAt(new Vector3(0f, 0.55f, 0f));
            camera.fieldOfView = 24f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.86f, 0.83f, 0.92f);
            Object.FindFirstObjectByType<Light>().transform.rotation = Quaternion.Euler(40f, 25f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[DreamMovers] built {ScenePath}");
        }

        static void ImportModel()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.globalScale = 1f;
            importer.SaveAndReimport();
            // ears included, the doll is as tall as the game's player capsule
            float height = Height(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
            importer.globalScale = DMDoll.StandingHeight / height;
            importer.SaveAndReimport();
            float scaled = Height(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
            Debug.Log($"[DreamMovers] height {height:0.000} -> {scaled:0.000} m, import scale {importer.globalScale:0.000}");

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

            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                throw new System.InvalidOperationException("SK_PC_Fox has no valid Humanoid avatar");
            }
            Debug.Log($"[DreamMovers] humanoid ok, clips: {string.Join(", ", clips.Select(c => c.name))}");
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

        static Material MakeMaterial()
        {
            string normalPath = Doll + "/T_PC_Fox_N.png";
            var normal = (TextureImporter)AssetImporter.GetAtPath(normalPath);
            normal.textureType = TextureImporterType.NormalMap;
            normal.maxTextureSize = 4096;
            normal.SaveAndReimport();
            var color = (TextureImporter)AssetImporter.GetAtPath(Doll + "/T_PC_Fox_BC.png");
            color.maxTextureSize = 4096;
            color.SaveAndReimport();

            Material material = LoadOrCreate(Doll + "/M_PC_Fox.mat");
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Doll + "/T_PC_Fox_BC.png"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
        }

        static Material MakeFloorMaterial()
        {
            Material material = LoadOrCreate(Folder + "/M_Floor.mat");
            material.SetColor("_BaseColor", new Color(0.62f, 0.6f, 0.68f));
            material.SetFloat("_Smoothness", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material LoadOrCreate(string path)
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

        static IEnumerable<AnimationClip> Clips() => AssetDatabase.LoadAllAssetsAtPath(ModelPath)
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
        /// </summary>
        public static void Capture()
        {
            string dir = "Recordings/CharacterTest";
            string[] only = null;
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-captureDir") dir = args[i + 1];
                if (args[i] == "-clips") only = args[i + 1].Split(',').Select(c => "A_PC_" + c).ToArray();
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Animator[] dolls = Object.FindObjectsByType<Animator>(FindObjectsSortMode.None);
            foreach (SkinnedMeshRenderer skin in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                skin.forceMatrixRecalculationPerRender = true;
                skin.updateWhenOffscreen = true;
            }
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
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
                    Camera.main.Render();
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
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
