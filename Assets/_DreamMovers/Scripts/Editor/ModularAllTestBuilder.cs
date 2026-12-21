using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Builds the five dolls from shared parts: one base prefab (body, outfit, button eyes) and one pair of ears per animal.
    /// Each doll is a variant of the base prefab with its ears on the head bone, so a change to the base reaches all five.
    /// </summary>
    public static class ModularAllTestBuilder
    {
        const string Folder = CharacterTestBuilder.Folder;
        const string ScenePath = Folder + "/ModularAllTest.unity";
        const string Base = "PC_PartsBase";

        static readonly (string animal, Color cloth)[] Animals =
        {
            ("Fox", Hex("E0602F")),
            ("Bear", Hex("8A5638")),
            ("Rabbit", Hex("D0708C")),
            ("Monkey", Hex("E2A23A")),
            ("Mouse", Hex("BDB9BC")),
        };

        static readonly Color Brown = Hex("6B5759");

        /// <summary>Extra dolls that show other colors on the same parts.</summary>
        static readonly (string animal, Color outfit, Color ears, Color buttons)[] Mixes =
        {
            ("Fox", Hex("6FA8DC"), Hex("6FA8DC"), Hex("F0E6D2")),
            ("Bear", Hex("C0392B"), Hex("F3EDE2"), Hex("2F6B4F")),
            ("Rabbit", Hex("F3EDE2"), Hex("F3EDE2"), Hex("5A78C8")),
            ("Monkey", Hex("5FB79F"), Hex("F2C14E"), Hex("3B3B45")),
            ("Mouse", Hex("9A7FC7"), Hex("9A7FC7"), Hex("F2C14E")),
        };

        static Color Hex(string rgb) => ColorUtility.TryParseHtmlString("#" + rgb, out Color c) ? c : Color.magenta;

        [MenuItem("Dream Movers/Build Modular All Test")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            // the parts are fitted to the fox's skeleton, so they take the fox's import scale
            float scale = ((ModelImporter)AssetImporter.GetAtPath(CharacterTestBuilder.ModelPath("PC_Fox"))).globalScale;
            GameObject basePrefab = MakeBase(scale);
            Dictionary<string, GameObject> dolls = Animals.ToDictionary(a => a.animal, a => MakeDoll(basePrefab, a.animal, a.cloth, scale));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.GetComponent<Renderer>().sharedMaterial = CharacterTestBuilder.MakeFloorMaterial();
            for (int i = 0; i < Animals.Length; i++) Place(dolls[Animals[i].animal], "All" + Animals[i].animal, i, 0f);
            for (int i = 0; i < Mixes.Length; i++)
            {
                DMDollColors colors = Place(dolls[Mixes[i].animal], "Mix" + Mixes[i].animal, i, 1.4f);
                colors.SetColor("Outfit", Mixes[i].outfit);
                colors.SetColor("Ears", Mixes[i].ears);
                colors.SetColor("Buttons", Mixes[i].buttons);
                PrefabUtility.RecordPrefabInstancePropertyModifications(colors);
            }
            Camera camera = Camera.main;
            camera.transform.position = new Vector3(0f, 2.2f, -8f);
            camera.transform.LookAt(new Vector3(0f, 0.6f, 0.7f));
            camera.fieldOfView = 26f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.86f, 0.83f, 0.92f);
            Object.FindFirstObjectByType<Light>().transform.rotation = Quaternion.Euler(40f, 25f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[DreamMovers] built {ScenePath}");
        }

        static DMDollColors Place(GameObject prefab, string name, int column, float z)
        {
            var doll = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            doll.name = name;
            doll.transform.SetPositionAndRotation(new Vector3((column - (Animals.Length - 1) / 2f) * 0.95f, 0f, z), Quaternion.Euler(0f, 180f, 0f));
            return doll.GetComponent<DMDollColors>();
        }

        static GameObject MakeBase(float scale)
        {
            CharacterTestBuilder.ImportModel(Base, scale);
            var doll = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterTestBuilder.ModelPath(Base)));
            Renderer Part(string name, params Material[] materials)
            {
                var part = doll.transform.Find(name).GetComponent<SkinnedMeshRenderer>();
                if (part.sharedMesh.subMeshCount != materials.Length)
                {
                    throw new System.InvalidOperationException($"{name} has {part.sharedMesh.subMeshCount} submeshes, expected {materials.Length}");
                }
                part.sharedMaterials = materials;
                return part;
            }
            Material nose = CharacterTestBuilder.LoadOrCreate($"{Folder}/{Base}/M_Nose.mat");
            nose.SetColor("_BaseColor", new Color(0.31f, 0.26f, 0.26f));
            nose.SetFloat("_Smoothness", 0.1f);
            Material body = CharacterTestBuilder.LoadOrCreate($"{Folder}/{Base}/M_Body.mat");
            SetTextures(body, Base, "Body", 0.1f);
            body.EnableKeyword("_NORMALMAP");
            Part("Body", body);
            doll.AddComponent<DMDollColors>().Setup(new[]
            {
                new DMDollColors.Part { name = "Outfit", renderer = Part("Outfit", Tinted(Base, "Outfit", 0.1f)), color = Color.white },
                new DMDollColors.Part { name = "Buttons", renderer = Part("Buttons", Tinted(Base, "Buttons", 0.35f), nose), color = Brown },
            });
            var animator = doll.GetComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(CharacterTestBuilder.ControllerPath);
            animator.applyRootMotion = false;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(doll, $"{Folder}/{Base}/{Base}.prefab");
            Object.DestroyImmediate(doll);
            return prefab;
        }

        static GameObject MakeDoll(GameObject basePrefab, string animal, Color cloth, float scale)
        {
            string ears = "PC_Ears_" + animal;
            var importer = (ModelImporter)AssetImporter.GetAtPath(CharacterTestBuilder.ModelPath(ears));
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.animationType = ModelImporterAnimationType.None;
            importer.globalScale = scale;
            importer.SaveAndReimport();

            var doll = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            // the ears are modelled in place on the bind pose, so they go in at the root first and then onto the head
            var pair = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterTestBuilder.ModelPath(ears)), doll.transform);
            pair.name = "Ears";
            pair.transform.SetParent(doll.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head), true);
            var renderer = pair.GetComponentInChildren<MeshRenderer>();
            renderer.sharedMaterial = Tinted(ears, "Ears_" + animal, 0.1f);
            var colors = doll.GetComponent<DMDollColors>();
            colors.AddPart(new DMDollColors.Part { name = "Ears", renderer = renderer, color = cloth });
            colors.SetColor("Outfit", cloth);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(doll, $"{Folder}/{ears}/PC_Parts_{animal}.prefab");
            Object.DestroyImmediate(doll);
            return prefab;
        }

        static Material Tinted(string asset, string name, float smoothness)
        {
            Material material = CharacterTestBuilder.LoadOrCreate($"{Folder}/{asset}/M_{name}.mat");
            material.shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_DreamMovers/Art/MaterialLibrary/Shaders/SH_DollTint.shader");
            SetTextures(material, asset, name, smoothness);
            return material;
        }

        static void SetTextures(Material material, string asset, string name, float smoothness)
        {
            material.SetTexture("_BaseMap", CharacterTestBuilder.LoadTexture($"{Folder}/{asset}/T_{name}_BC.png", TextureImporterType.Default, true));
            material.SetTexture("_BumpMap", CharacterTestBuilder.LoadTexture($"{Folder}/{asset}/T_{name}_N.png", TextureImporterType.NormalMap, false));
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
        }
    }
}
