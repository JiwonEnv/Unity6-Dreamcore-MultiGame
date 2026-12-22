using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// First versions of the numbers the game reads from assets (Data/...): chapter one's 15 antiques and their list, the
    /// part presets, dream stir, escape point and appraisal rule. An asset that already exists is never touched, so
    /// values changed in the inspector survive every rebuild; delete one to get its first version back.
    /// Menu: Dream Movers/Create Missing Game Data. Batch: -executeMethod DreamMovers.Editor.GameDataBuilder.Build
    /// </summary>
    public static class GameDataBuilder
    {
        public const string Folder = ProjectFolders.Root + "/Data";
        const string Presets = Folder + "/Parts";
        const string Valuables = Folder + "/Valuables";
        const string Rules = Folder + "/Rules";

        [MenuItem("Dream Movers/Create Missing Game Data")]
        public static void Build()
        {
            Break();
            Noise();
            Shards();
            Rotate();
            Stir();
            Escape();
            Appraisal();
            Voice();
            Connection();
            ChapterOne();
            AssetDatabase.SaveAssets();
        }

        public static DMBreakPreset Break() => Get<DMBreakPreset>(Presets + "/DMBreak_Antique.asset");
        public static DMNoisePreset Noise() => Get<DMNoisePreset>(Presets + "/DMNoise_Antique.asset");
        public static DMShardPreset Shards() => Get<DMShardPreset>(Presets + "/DMShard_Antique.asset");
        public static DMRotatePreset Rotate() => Get<DMRotatePreset>(Presets + "/DMRotate_Default.asset");
        public static DMStirSettings Stir() => Get<DMStirSettings>(Rules + "/DMStirSettings_Default.asset");
        public static DMEscapeSettings Escape() => Get<DMEscapeSettings>(Rules + "/DMEscapeSettings_MusicBox.asset");
        public static DMAppraisalRule Appraisal() => Get<DMRemainingValueAppraisal>(Rules + "/DMAppraisal_RemainingValue.asset");

        public static DMVoiceSettings Voice() => Get<DMVoiceSettings>(Rules + "/DMVoiceSettings_Default.asset");
        public static DMConnectionSettings Connection() => Get<DMConnectionSettings>(Rules + "/DMConnectionSettings_Default.asset");

        /// <summary>Shards differ in color, so their material must read the particle's color.</summary>
        public static Material ShardMaterial()
        {
            const string path = ProjectFolders.Root + "/Art/VFX/M_Shard.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Simple Lit")) { name = "M_Shard" };
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        static T Get<T>(string path, System.Action<T> fill = null) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }
            string folder = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(folder).Replace('\\', '/'), System.IO.Path.GetFileName(folder));
            }
            asset = ScriptableObject.CreateInstance<T>();
            fill?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Chapter one's antiques (GDD), each placed once on a generated map. Same set and numbers as UE5, in m.</summary>
        public static DMValuableSet ChapterOne()
        {
            const string setPath = Valuables + "/DMValuableSet_ChapterOne.asset";
            var existing = AssetDatabase.LoadAssetAtPath<DMValuableSet>(setPath);
            if (existing != null)
            {
                return existing;
            }

            // UE sizes and speeds were in cm and cm/s.
            DMValuableData Item(string file, string name, DMShape shape, Vector3 sizeCm, float mass, float crackCmPerS, int value, Color tint, float rough = 0.6f, float metal = 0f) =>
                Get<DMValuableData>($"{Valuables}/DMValuable_{file}.asset", data =>
                {
                    data.displayName = name;
                    data.shape = shape;
                    // UE (depth X, width Y, height Z) to Unity (width X, height Y, depth Z).
                    data.size = new Vector3(sizeCm.y, sizeCm.z, sizeCm.x) * 0.01f;
                    data.massKg = mass;
                    data.crackSpeed = crackCmPerS * 0.01f;
                    data.value = value;
                    data.tint = tint;
                    data.roughness = rough;
                    data.metallic = metal;
                });

            Color gold = new Color(0.95f, 0.75f, 0.3f);
            Color glass = new Color(0.7f, 0.85f, 1f);
            Color red = new Color(0.8f, 0.1f, 0.12f);
            Color wood = new Color(0.45f, 0.28f, 0.15f);
            Color brass = new Color(0.75f, 0.55f, 0.25f);

            var items = new List<DMValuableData>
            {
                // Small (S): one hand, light, mostly fragile
                Item("CrystalCoupe", "크리스탈 쿠페 잔", DMShape.Sphere, new Vector3(25f, 25f, 25f), 0.5f, 220f, 1200, glass, 0.05f),
                Item("PorcelainTeacup", "도자기 찻잔", DMShape.Cube, new Vector3(22f, 22f, 15f), 0.6f, 260f, 600, new Color(0.95f, 0.85f, 0.9f)),
                Item("RabbitKey", "토끼 머리 열쇠", DMShape.Cube, new Vector3(10f, 35f, 8f), 0.4f, 600f, 800, new Color(0.8f, 0.8f, 0.85f)),
                Item("PocketWatch", "회중시계", DMShape.Cylinder, new Vector3(18f, 18f, 6f), 0.5f, 380f, 700, brass, 0.25f, 1f),
                Item("PerfumeBottle", "향수병", DMShape.Cylinder, new Vector3(14f, 14f, 25f), 0.4f, 200f, 900, new Color(1f, 0.6f, 0.75f), 0.05f),
                Item("GildedEgg", "금박 달걀", DMShape.Sphere, new Vector3(20f, 20f, 26f), 0.8f, 350f, 1500, gold, 0.2f, 1f),
                // Medium (M): one player, heavy-ish
                Item("OilLamp", "황동 오일 램프", DMShape.Cylinder, new Vector3(35f, 35f, 70f), 6f, 330f, 1400, brass, 0.25f, 1f),
                Item("HeartReliquary", "붉은 하트 성물함", DMShape.Sphere, new Vector3(50f, 45f, 55f), 8f, 300f, 2500, red, 0.08f),
                Item("GlassLantern", "유리 랜턴", DMShape.Cube, new Vector3(40f, 40f, 70f), 7f, 300f, 1800, glass, 0.05f),
                Item("PorcelainClown", "도자기 광대 인형", DMShape.Cube, new Vector3(35f, 30f, 50f), 5f, 280f, 1100, new Color(0.95f, 0.9f, 0.7f)),
                Item("StarGlobe", "별자리 지구본", DMShape.Sphere, new Vector3(55f, 55f, 55f), 9f, 450f, 1000, new Color(0.25f, 0.35f, 0.6f)),
                // Large (L): two players
                Item("CarouselHorse", "회전목마 말", DMShape.Cube, new Vector3(120f, 40f, 90f), 32f, 400f, 3500, new Color(0.95f, 0.9f, 0.95f)),
                Item("LargeMusicBox", "대형 오르골", DMShape.Cube, new Vector3(100f, 70f, 60f), 35f, 300f, 4000, wood),
                Item("Gramophone", "축음기", DMShape.Cylinder, new Vector3(80f, 80f, 90f), 30f, 400f, 3000, new Color(0.5f, 0.35f, 0.2f)),
                Item("GildedPainting", "금박 액자 그림", DMShape.Cube, new Vector3(10f, 140f, 110f), 25f, 380f, 2800, gold, 0.3f, 1f),
            };
            return Get<DMValuableSet>(setPath, set =>
            {
                var serialized = new SerializedObject(set);
                SerializedProperty list = serialized.FindProperty("items");
                list.arraySize = items.Count;
                for (int i = 0; i < items.Count; ++i)
                {
                    list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            });
        }
    }
}
