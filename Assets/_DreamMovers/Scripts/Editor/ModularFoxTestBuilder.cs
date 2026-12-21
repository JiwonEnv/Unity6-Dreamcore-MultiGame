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
    /// Builds the test scene for the fox in separate parts: one body, one outfit, ears and button eyes.
    /// P1 and P2 are the two Tripo models; Mix takes the better part of each. The rest are the mix in other colors.
    /// </summary>
    public static class ModularFoxTestBuilder
    {
        const string Folder = CharacterTestBuilder.Folder;
        const string ScenePath = Folder + "/ModularFoxTest.unity";
        static readonly string[] Models = { "PC_FoxParts_P1", "PC_FoxParts_P2", "PC_FoxParts_Mix" };

        static readonly Color Brown = new(0.42f, 0.34f, 0.35f);

        static readonly (string name, string model, Color outfit, Color ears, Color buttons)[] Dolls =
        {
            ("PartP1", Models[0], Hex("E0602F"), Hex("E0602F"), Brown),
            ("PartP2", Models[1], Hex("E0602F"), Hex("E0602F"), Brown),
            ("PartFox", Models[2], Hex("E0602F"), Hex("E0602F"), Brown),
            ("PartBear", Models[2], Hex("8A5638"), Hex("8A5638"), Hex("3B3B45")),
            ("PartPink", Models[2], Hex("D9708F"), Hex("D9708F"), Hex("F0E6D2")),
            ("PartMint", Models[2], Hex("5FB79F"), Hex("F2C14E"), Hex("5A78C8")),
            ("PartGrey", Models[2], Color.white, Color.white, Color.white),
        };

        static Color Hex(string rgb) => ColorUtility.TryParseHtmlString("#" + rgb, out Color c) ? c : Color.magenta;

        [MenuItem("Dream Movers/Build Modular Fox Test")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            // the parts are fitted to the fox's skeleton, so they take the fox's import scale
            float scale = ((ModelImporter)AssetImporter.GetAtPath(CharacterTestBuilder.ModelPath("PC_Fox"))).globalScale;
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CharacterTestBuilder.ControllerPath);
            Dictionary<string, GameObject> prefabs = Models.ToDictionary(m => m, m => MakeDoll(m, scale, controller));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.GetComponent<Renderer>().sharedMaterial = CharacterTestBuilder.MakeFloorMaterial();
            for (int i = 0; i < Dolls.Length; i++)
            {
                var doll = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[Dolls[i].model]);
                doll.name = Dolls[i].name;
                doll.transform.SetPositionAndRotation(new Vector3((i - (Dolls.Length - 1) / 2f) * 0.85f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
                var colors = doll.GetComponent<DMDollColors>();
                colors.SetColor("Outfit", Dolls[i].outfit);
                colors.SetColor("Ears", Dolls[i].ears);
                colors.SetColor("Buttons", Dolls[i].buttons);
                PrefabUtility.RecordPrefabInstancePropertyModifications(colors);
            }
            Camera camera = Camera.main;
            camera.transform.position = new Vector3(0f, 0.85f, -8f);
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

        static GameObject MakeDoll(string model, float scale, AnimatorController controller)
        {
            CharacterTestBuilder.ImportModel(model, scale);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterTestBuilder.ModelPath(model)));
            var tinted = new List<DMDollColors.Part>();
            foreach (SkinnedMeshRenderer part in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                string label = part.name.Split('_')[0];
                Material[] materials = MaterialNames(label).Select(m => MakeMaterial(model, m)).ToArray();
                if (part.sharedMesh.subMeshCount != materials.Length)
                {
                    throw new System.InvalidOperationException($"{model}/{part.name} has {part.sharedMesh.subMeshCount} submeshes, expected {materials.Length}");
                }
                part.sharedMaterials = materials;
                if (materials.Length > 1) tinted.Add(new DMDollColors.Part { name = label, renderer = part, materialIndex = 0, color = Color.white });
            }
            instance.AddComponent<DMDollColors>().Setup(tinted.ToArray());
            var animator = instance.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, $"{Folder}/{model}/{model}.prefab");
            Object.DestroyImmediate(instance);
            return prefab;
        }

        /// <summary>Same order as the submeshes that the Blender export writes.</summary>
        static string[] MaterialNames(string part) => part switch
        {
            "Body" => new[] { "Body" },
            "Buttons" => new[] { "Buttons_Tint", "Buttons_Detail", "Nose" },
            _ => new[] { part + "_Tint", part + "_Detail" },
        };

        static Material MakeMaterial(string model, string name)
        {
            Material material = CharacterTestBuilder.LoadOrCreate($"{Folder}/{model}/M_{name}.mat");
            if (name == "Nose")
            {
                material.SetColor("_BaseColor", new Color(0.31f, 0.26f, 0.26f));
            }
            else
            {
                material.SetTexture("_BaseMap", CharacterTestBuilder.LoadTexture($"{Folder}/{model}/T_{name}_BC.png", TextureImporterType.Default, true));
                material.SetTexture("_BumpMap", CharacterTestBuilder.LoadTexture($"{Folder}/{model}/T_{name}_N.png", TextureImporterType.NormalMap, false));
                material.EnableKeyword("_NORMALMAP");
            }
            material.SetFloat("_Smoothness", name.StartsWith("Buttons_Tint") ? 0.35f : 0.1f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
