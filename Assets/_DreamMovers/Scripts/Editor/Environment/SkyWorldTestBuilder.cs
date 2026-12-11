using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Builds the reusable sky world (materials, cloud sea mesh, default profiles, SkyWorld prefab) under
    /// Art/Environment/Sky, then fills the sandbox test scene with the prefab and a camera 50 m above the cloud sea.
    /// Profiles are only created when missing, so hand edits survive a rebuild; "Reset Sky Profiles" rewrites them.
    /// Menu: Dream Movers/Build Sky World Test. Batch: -executeMethod DreamMovers.Editor.SkyWorldTestBuilder.Build
    /// Captures (batch): -executeMethod DreamMovers.Editor.SkyWorldTestBuilder.Capture -captureDir &lt;folder&gt;
    /// </summary>
    public static class SkyWorldTestBuilder
    {
        public const string SkyRoot = "Assets/_DreamMovers/Art/Environment/Sky";
        public const string PrefabPath = SkyRoot + "/Prefabs/SkyWorld.prefab";
        public const string SettingsPath = SkyRoot + "/Profiles/DMSkySettings_Workshop.asset";
        public const string ScenePath = "Assets/_Sandbox/SkyWorldTest/SkyWorldTest.unity";

        const string ShaderFolder = SkyRoot + "/Shaders";
        const string MaterialFolder = SkyRoot + "/Materials";
        const string ProfileFolder = SkyRoot + "/Profiles";
        const string MeshFolder = SkyRoot + "/Meshes";

        // The prefab origin is the island surface; the cloud sea lies this far below it.
        const float UpperSeaY = -50f;
        const float LowerSeaY = -72f;
        const float SeaRadius = 5000f;
        const float CameraFar = 8000f;

        [MenuItem("Dream Movers/Build Sky World Test")]
        public static void Build()
        {
            BuildAll(false);
        }

        [MenuItem("Dream Movers/Sky/Reset Sky Profiles To Defaults (기본값으로 되돌리기)")]
        public static void ResetProfilesMenu()
        {
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("하늘 프로필 되돌리기",
                    "Sky/Profiles 의 시간대 프로필 · 천체 · 설정을 기본값으로 덮어씁니다. 손으로 고친 값은 사라집니다.", "되돌리기", "취소"))
            {
                return;
            }
            BuildAll(true);
        }

        /// <summary>Batch entry that also rewrites the profiles with the defaults in this file.</summary>
        public static void BuildWithDefaultProfiles()
        {
            BuildAll(true);
        }

        static void BuildAll(bool overwriteProfiles)
        {
            EnsureFolder(MaterialFolder);
            EnsureFolder(ProfileFolder);
            EnsureFolder(MeshFolder);
            EnsureFolder(SkyRoot + "/Prefabs");

            DMSkySettings settings = BuildProfiles(overwriteProfiles);
            Materials materials = BuildMaterials();
            Mesh seaMesh = BuildSeaMesh();
            AssetDatabase.SaveAssets();

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            BuildPrefab(settings, materials, seaMesh);
            BuildTestScene(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[DreamMovers] built {PrefabPath} and {ScenePath}");
        }

        // ---------------------------------------------------------------- profiles (defaults)

        static DMSkySettings BuildProfiles(bool overwrite)
        {
            DMSkyTimeProfile day = Profile("DMSkyTime_Day", overwrite, "낮 — 맑고 밝은 하늘, 흰 구름 바다", DayLook());
            DMSkyTimeProfile dusk = Profile("DMSkyTime_Dusk", overwrite, "해 질 녘 — 컨셉 B: 라벤더·분홍 하늘, 연분홍 달, 분홍 구름 바다", DuskLook());
            DMSkyTimeProfile night = Profile("DMSkyTime_Night", overwrite, "밤 — 남보라 하늘, 따뜻한 별, 달빛 받은 구름", NightLook());

            DMSkyBody sun = Body("DMSkyBody_Sun", overwrite, b =>
            {
                b.discColor = new Color(1.6f, 1.45f, 1.25f);
                b.radius = 2.2f;
                b.edgeSoftness = 0.1f;
                b.faceShading = 0f;
                b.glowColor = new Color(1f, 0.78f, 0.6f);
                b.glowIntensity = 0.55f;
                b.glowSize = 14f;
                b.riseHour = 6f;
                b.setHour = 19.6f;
                b.riseAzimuth = 100f;
                b.setAzimuth = 260f;
                b.peakElevation = 62f;
                b.lightColor = new Color(1f, 0.93f, 0.85f);
                b.lightIntensity = 1.3f;
                b.fullLightElevation = 12f;
            });
            DMSkyBody moon = Body("DMSkyBody_Moon", overwrite, b =>
            {
                b.discColor = new Color(1.15f, 0.9f, 0.98f);
                b.radius = 7f;
                b.edgeSoftness = 0.03f;
                b.faceShading = 0.3f;
                b.glowColor = new Color(1f, 0.72f, 0.86f);
                b.glowIntensity = 0.45f;
                b.glowSize = 18f;
                b.riseHour = 15f;
                b.setHour = 7f;
                b.riseAzimuth = 120f;
                b.setAzimuth = 240f;
                b.peakElevation = 50f;
                b.lightColor = new Color(0.8f, 0.78f, 1f);
                b.lightIntensity = 0.4f;
                b.fullLightElevation = 20f;
            });

            var settings = AssetDatabase.LoadAssetAtPath<DMSkySettings>(SettingsPath);
            bool created = settings == null;
            if (created)
            {
                settings = ScriptableObject.CreateInstance<DMSkySettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            if (created || overwrite)
            {
                settings.keys = new List<DMSkySettings.TimeKey>
                {
                    new DMSkySettings.TimeKey { hour = 3f, profile = night },
                    new DMSkySettings.TimeKey { hour = 5.5f, profile = dusk },
                    new DMSkySettings.TimeKey { hour = 8f, profile = day },
                    new DMSkySettings.TimeKey { hour = 16.5f, profile = day },
                    new DMSkySettings.TimeKey { hour = 19f, profile = dusk },
                    new DMSkySettings.TimeKey { hour = 21.5f, profile = night },
                };
                settings.bodies = new List<DMSkyBody> { sun, moon };
                EditorUtility.SetDirty(settings);
            }
            return settings;
        }

        static DMSkyTimeProfile Profile(string name, bool overwrite, string note, DMSkyLook look)
        {
            string path = $"{ProfileFolder}/{name}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<DMSkyTimeProfile>(path);
            bool created = profile == null;
            if (created)
            {
                profile = ScriptableObject.CreateInstance<DMSkyTimeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            if (created || overwrite)
            {
                profile.note = note;
                profile.look = look;
                EditorUtility.SetDirty(profile);
            }
            return profile;
        }

        static DMSkyBody Body(string name, bool overwrite, System.Action<DMSkyBody> fill)
        {
            string path = $"{ProfileFolder}/{name}.asset";
            var body = AssetDatabase.LoadAssetAtPath<DMSkyBody>(path);
            bool created = body == null;
            if (created)
            {
                body = ScriptableObject.CreateInstance<DMSkyBody>();
                AssetDatabase.CreateAsset(body, path);
            }
            if (created || overwrite)
            {
                fill(body);
                EditorUtility.SetDirty(body);
            }
            return body;
        }

        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        static DMSkyLook DuskLook() => new DMSkyLook
        {
            zenith = C(0.55f, 0.5f, 0.8f),
            mid = C(0.86f, 0.66f, 0.86f),
            horizon = C(1f, 0.8f, 0.77f),
            below = C(0.96f, 0.77f, 0.8f),
            midHeight = 0.35f,
            exposure = 1f,
            bandColor = C(1f, 0.76f, 0.6f),
            bandIntensity = 0.32f,
            bandWidth = 0.1f,
            bandFocus = 1.2f,
            starIntensity = 0.5f,
            streakColor = C(1f, 0.87f, 0.9f),
            streakAmount = 0.4f,
            streakCover = 0.55f,
            ambientSky = C(0.75f, 0.66f, 0.9f),
            ambientEquator = C(0.95f, 0.76f, 0.8f),
            ambientGround = C(0.8f, 0.62f, 0.75f),
            fogColor = C(1f, 0.8f, 0.77f),
            fogStart = 150f,
            fogEnd = 2600f,
            cloudLit = C(1f, 0.83f, 0.85f),
            cloudShade = C(0.7f, 0.6f, 0.83f),
            cloudRim = new Color(1.25f, 0.95f, 0.85f),
            moteColor = new Color(1.2f, 0.95f, 0.8f),
            postExposure = 0f,
            contrast = -5f,
            saturation = 5f,
            colorFilter = Color.white,
            bloomIntensity = 0.6f,
            bloomThreshold = 1.1f,
            bloomTint = C(1f, 0.9f, 0.95f),
            vignette = 0.18f,
            vignetteColor = C(0.3f, 0.15f, 0.3f),
        };

        static DMSkyLook DayLook() => new DMSkyLook
        {
            zenith = C(0.48f, 0.66f, 0.92f),
            mid = C(0.7f, 0.82f, 0.96f),
            horizon = C(0.94f, 0.91f, 0.96f),
            below = C(0.9f, 0.88f, 0.95f),
            midHeight = 0.35f,
            exposure = 1f,
            bandColor = C(1f, 0.96f, 0.92f),
            bandIntensity = 0.25f,
            bandWidth = 0.15f,
            bandFocus = 0.6f,
            starIntensity = 0f,
            streakColor = C(1f, 1f, 1f),
            streakAmount = 0.5f,
            streakCover = 0.5f,
            ambientSky = C(0.75f, 0.85f, 1f),
            ambientEquator = C(0.92f, 0.92f, 0.95f),
            ambientGround = C(0.75f, 0.72f, 0.8f),
            fogColor = C(0.94f, 0.91f, 0.96f),
            fogStart = 300f,
            fogEnd = 3500f,
            cloudLit = C(0.98f, 0.97f, 0.98f),
            cloudShade = C(0.62f, 0.68f, 0.88f),
            cloudRim = new Color(1.1f, 1.05f, 1f),
            moteColor = new Color(1f, 1f, 0.9f),
            postExposure = 0f,
            contrast = 0f,
            saturation = 0f,
            colorFilter = Color.white,
            bloomIntensity = 0.3f,
            bloomThreshold = 1.2f,
            bloomTint = Color.white,
            vignette = 0.12f,
            vignetteColor = C(0.2f, 0.2f, 0.35f),
        };

        static DMSkyLook NightLook() => new DMSkyLook
        {
            zenith = C(0.1f, 0.1f, 0.26f),
            mid = C(0.2f, 0.18f, 0.4f),
            horizon = C(0.38f, 0.3f, 0.55f),
            below = C(0.3f, 0.24f, 0.45f),
            midHeight = 0.35f,
            exposure = 1f,
            bandColor = C(0.6f, 0.5f, 0.85f),
            bandIntensity = 0.3f,
            bandWidth = 0.1f,
            bandFocus = 1f,
            starIntensity = 1.6f,
            streakColor = C(0.45f, 0.4f, 0.65f),
            streakAmount = 0.3f,
            streakCover = 0.55f,
            ambientSky = C(0.25f, 0.25f, 0.5f),
            ambientEquator = C(0.3f, 0.26f, 0.5f),
            ambientGround = C(0.2f, 0.16f, 0.32f),
            fogColor = C(0.38f, 0.3f, 0.55f),
            fogStart = 150f,
            fogEnd = 2400f,
            cloudLit = C(0.62f, 0.58f, 0.88f),
            cloudShade = C(0.24f, 0.22f, 0.45f),
            cloudRim = new Color(0.9f, 0.85f, 1.3f),
            moteColor = new Color(0.8f, 0.85f, 1.2f),
            postExposure = 0f,
            contrast = 0f,
            saturation = 0f,
            colorFilter = Color.white,
            bloomIntensity = 0.8f,
            bloomThreshold = 0.8f,
            bloomTint = C(0.9f, 0.9f, 1f),
            vignette = 0.25f,
            vignetteColor = C(0.05f, 0.03f, 0.12f),
        };

        // ---------------------------------------------------------------- materials and mesh

        struct Materials
        {
            public Material sky, seaUpper, seaLower, puff, mote;
        }

        static Materials BuildMaterials()
        {
            var m = new Materials
            {
                sky = MaterialAsset("M_DMSky", "Dream Movers/Sky/Sky"),
                seaUpper = MaterialAsset("M_DMCloudSea_Upper", "Dream Movers/Sky/Cloud Sea"),
                seaLower = MaterialAsset("M_DMCloudSea_Lower", "Dream Movers/Sky/Cloud Sea"),
                puff = MaterialAsset("M_DMCloudPuff", "Dream Movers/Sky/Cloud Puff"),
                mote = MaterialAsset("M_DMSkyMote", "Dream Movers/Sky/Mote"),
            };

            // Upper layer: puffy, with gaps that show the lower layer (parallax); transparent.
            m.seaUpper.SetFloat("_NoiseScale", 110f);
            m.seaUpper.SetFloat("_BillowHeight", 22f);
            m.seaUpper.SetFloat("_DetailScale", 28f);
            m.seaUpper.SetFloat("_DetailAmount", 0.4f);
            m.seaUpper.SetFloat("_Coverage", 0.42f);
            m.seaUpper.SetFloat("_LayerShade", 0f);
            m.seaUpper.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.seaUpper.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.seaUpper.SetFloat("_ZWrite", 0f);
            m.seaUpper.SetOverrideTag("RenderType", "Transparent");
            m.seaUpper.renderQueue = (int)RenderQueue.Transparent - 10;

            // Lower layer: bigger, slower, in shadow; opaque so the sea never has holes.
            m.seaLower.SetFloat("_NoiseScale", 200f);
            m.seaLower.SetFloat("_BillowHeight", 26f);
            m.seaLower.SetVector("_WindSpeed", new Vector4(1.4f, 0f, 0.5f, 0f));
            m.seaLower.SetFloat("_Coverage", 0f);
            m.seaLower.SetFloat("_LayerShade", 0.45f);
            m.seaLower.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.seaLower.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.seaLower.SetFloat("_ZWrite", 1f);
            m.seaLower.SetOverrideTag("RenderType", "Opaque");
            m.seaLower.renderQueue = (int)RenderQueue.Geometry;

            foreach (Material material in new[] { m.sky, m.seaUpper, m.seaLower, m.puff, m.mote })
            {
                EditorUtility.SetDirty(material);
            }
            return m;
        }

        static Material MaterialAsset(string name, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new System.InvalidOperationException($"셰이더를 찾을 수 없음: {shaderName}");
            }
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            return material;
        }

        /// <summary>Flat ring mesh, dense near the centre and coarse far away (rings grow quadratically).</summary>
        static Mesh BuildSeaMesh()
        {
            string path = MeshFolder + "/DMCloudSea_Ring.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "DMCloudSea_Ring" };
                AssetDatabase.CreateAsset(mesh, path);
            }
            const int segments = 128;
            const int rings = 72;
            var vertices = new List<Vector3> { Vector3.zero };
            for (int i = 1; i <= rings; i++)
            {
                float r = SeaRadius * Mathf.Pow(i / (float)rings, 2.2f);
                for (int j = 0; j < segments; j++)
                {
                    float a = j * Mathf.PI * 2f / segments;
                    vertices.Add(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                }
            }
            int Index(int ring, int seg) => ring == 0 ? 0 : 1 + (ring - 1) * segments + seg % segments;
            var triangles = new List<int>();
            for (int i = 0; i < rings; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    // clockwise seen from above (Unity front face)
                    if (i == 0)
                    {
                        triangles.Add(0);
                        triangles.Add(Index(1, j + 1));
                        triangles.Add(Index(1, j));
                        continue;
                    }
                    int a = Index(i, j), b = Index(i, j + 1), c = Index(i + 1, j + 1), d = Index(i + 1, j);
                    triangles.Add(a); triangles.Add(b); triangles.Add(c);
                    triangles.Add(a); triangles.Add(c); triangles.Add(d);
                }
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            // displacement happens in the shader: give the bounds room for the billows
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(SeaRadius * 2f, 80f, SeaRadius * 2f));
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // ---------------------------------------------------------------- prefab

        static void BuildPrefab(DMSkySettings settings, Materials materials, Mesh seaMesh)
        {
            var root = new GameObject("SkyWorld");
            var world = root.AddComponent<DMSkyWorld>();

            var lights = Child(root, "SkyLights");
            Light sunLight = DirectionalLight(lights, "SunLight");
            Light moonLight = DirectionalLight(lights, "MoonLight");

            var follow = Child(root, "FollowCamera (구름 바다 · 구름 · 반짝이)");
            SeaLayer(follow, "CloudSea_Upper", UpperSeaY, seaMesh, materials.seaUpper);
            SeaLayer(follow, "CloudSea_Lower", LowerSeaY, seaMesh, materials.seaLower);
            CloudPuffs(follow, materials.puff);
            WindMotes(follow, materials.mote);

            var volumeGo = Child(root, "SkyVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;

            world.settings = settings;
            world.timeOfDay = 19f;
            world.skyMaterial = materials.sky;
            world.bodyLights = new Light[DMSkySettings.MaxBodies];
            world.bodyLights[0] = sunLight;
            world.bodyLights[1] = moonLight;
            world.followRoot = follow.transform;
            world.volume = volume;

            // the volume profile is made at run time from the profiles; never save it with the prefab
            volume.sharedProfile = null;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        static GameObject Child(GameObject parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        static Light DirectionalLight(GameObject parent, string name)
        {
            var go = Child(parent, name);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            if (!go.TryGetComponent(out UniversalAdditionalLightData _))
            {
                go.AddComponent<UniversalAdditionalLightData>();
            }
            return light;
        }

        static void SeaLayer(GameObject parent, string name, float y, Mesh mesh, Material material)
        {
            var go = Child(parent, name);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        static void CloudPuffs(GameObject parent, Material material)
        {
            var go = Child(parent, "CloudPuffs");
            // just above the upper cloud sea, so the clumps sit on it
            go.transform.localPosition = new Vector3(0f, UpperSeaY + 13f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 60f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(400f, 700f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(60f, 190f);
            main.startRotation = 0f;
            main.maxParticles = 90;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.playOnAwake = true;
            ps.useAutoRandomSeed = false;
            ps.randomSeed = 1207;

            var emission = ps.emission;
            emission.rateOverTime = 0.16f;

            var shape = ps.shape;
            // a flat ring: nothing spawns within ~250 m, so no clump fills the camera
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1700f;
            shape.radiusThickness = 0.85f;
            shape.rotation = new Vector3(90f, 0f, 0f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(2.5f);
            velocity.y = new ParticleSystem.MinMaxCurve(0f);
            velocity.z = new ParticleSystem.MinMaxCurve(0.8f);

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.06f), new GradientAlphaKey(1f, 0.94f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = material;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            renderer.minParticleSize = 0f;
            renderer.maxParticleSize = 20f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position,
                ParticleSystemVertexStream.Color,
                ParticleSystemVertexStream.UV,
                ParticleSystemVertexStream.StableRandomX,
            });
        }

        static void WindMotes(GameObject parent, Material material)
        {
            var go = Child(parent, "WindMotes");
            go.transform.localPosition = new Vector3(0f, 2f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ps.useAutoRandomSeed = false;
            ps.randomSeed = 77;

            var emission = ps.emission;
            emission.rateOverTime = 20f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 22f;

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0.8f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.1f);
            velocity.z = new ParticleSystem.MinMaxCurve(0.3f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.5f;
            noise.frequency = 0.25f;

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0.6f, 0.7f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // ---------------------------------------------------------------- test scene (sandbox only)

        static void BuildTestScene(Scene scene)
        {
            foreach (GameObject top in scene.GetRootGameObjects())
            {
                // the URP template light is replaced by the sky object lights; rebuilds replace the old prefab
                if (top.name == "SkyWorld" || top.name == "Directional Light")
                {
                    Object.DestroyImmediate(top);
                }
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.SetAsFirstSibling();

            GameObject cameraGo = GameObject.Find("Main Camera");
            if (cameraGo == null)
            {
                cameraGo = new GameObject("Main Camera", typeof(Camera));
                cameraGo.tag = "MainCamera";
            }
            // 1.6 m above the prefab origin (island surface level) = about 50 m above the cloud sea
            cameraGo.transform.SetPositionAndRotation(new Vector3(0f, 1.6f, 0f), Quaternion.Euler(4f, 250f, 0f));
            var camera = cameraGo.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = CameraFar;
            camera.fieldOfView = 60f;
            if (!cameraGo.TryGetComponent(out UniversalAdditionalCameraData cameraData))
            {
                cameraData = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            }
            cameraData.renderPostProcessing = true;

            instance.GetComponent<DMSkyWorld>().Refresh();
        }

        // ---------------------------------------------------------------- captures for review (batch only)

        public static void Capture()
        {
            string dir = "TestEvidence/SkyWorldTest";
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-captureDir")
                {
                    dir = args[i + 1];
                }
            }
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var world = Object.FindFirstObjectByType<DMSkyWorld>();
            var eye = new Vector3(0f, 1.6f, 0f);
            DMSkyBody sun = world.settings.bodies[0];
            DMSkyBody moon = world.settings.bodies[1];

            Shot(world, dir, "01_dusk_horizon_sun", 19f, eye, Toward(sun, 19f, -3f), 60f);
            Shot(world, dir, "02_dusk_moon_up", 19f, eye, Toward(moon, 19f, null), 60f);
            Shot(world, dir, "03_dusk_look_down", 19f, eye, Quaternion.Euler(68f, 200f, 0f), 75f);
            Shot(world, dir, "04_dusk_wide_moon_side", 19f, eye, Toward(moon, 19f, 6f), 70f);
            Shot(world, dir, "05_day_horizon", 12f, eye, Quaternion.Euler(2f, 200f, 0f), 60f);
            Shot(world, dir, "06_night_horizon", 0f, eye, Toward(moon, 0f, 8f), 60f);
            Shot(world, dir, "07_dawn_horizon", 5.5f, eye, Quaternion.Euler(2f, 100f, 0f), 60f);
            Shot(world, dir, "08_night_look_down", 0f, eye, Quaternion.Euler(60f, 160f, 0f), 75f);
            world.SetTime(19f);
            Debug.Log($"[DreamMovers] sky captures in {dir}");
        }

        /// <summary>
        /// One capture per feature with the other layers hidden, for the feature review pages. Sky layer toggles
        /// and renderers are restored afterwards so no asset keeps the test state.
        /// </summary>
        public static void CaptureFeatures()
        {
            string dir = "TestEvidence/SkyWorldTest/features";
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-captureDir")
                {
                    dir = args[i + 1];
                }
            }
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var world = Object.FindFirstObjectByType<DMSkyWorld>();
            Material sky = world.skyMaterial;
            string[] layers = { "_UseBand", "_UseStars", "_UseBodies", "_UseStreaks" };
            var saved = new Dictionary<string, float>();
            foreach (string layer in layers)
            {
                saved[layer] = sky.GetFloat(layer);
            }
            Renderer[] renderers = world.followRoot.GetComponentsInChildren<Renderer>(true);
            var eye = new Vector3(0f, 1.6f, 0f);
            DMSkyBody moon = world.settings.bodies[1];
            DMSkyBody sun = world.settings.bodies[0];

            void Only(string[] skyLayers, params string[] objects)
            {
                foreach (string layer in layers)
                {
                    sky.SetFloat(layer, System.Array.IndexOf(skyLayers, layer) >= 0 ? 1f : 0f);
                }
                foreach (Renderer r in renderers)
                {
                    r.enabled = System.Array.IndexOf(objects, r.gameObject.name) >= 0;
                }
            }
            System.Action noFog = () => RenderSettings.fog = false;
            try
            {
                Only(new[] { "_UseBand" });
                Shot(world, dir, "f1_gradient_band", 19f, eye, Toward(sun, 19f, -12f), 70f, noFog);
                Only(new[] { "_UseBodies" });
                Shot(world, dir, "f2_bodies_moon", 19f, eye, Toward(moon, 19f, null), 60f, noFog);
                Shot(world, dir, "f2_bodies_sun", 19f, eye, Toward(sun, 19f, null), 60f, noFog);
                Only(new[] { "_UseStars", "_UseStreaks" });
                Shot(world, dir, "f3_stars_streaks_night", 0f, eye, Quaternion.Euler(-35f, 200f, 0f), 75f, noFog);
                Only(new[] { "_UseBand", "_UseBodies" }, "CloudSea_Upper", "CloudSea_Lower");
                Shot(world, dir, "f4_cloud_sea", 5.5f, eye, Quaternion.Euler(8f, 100f, 0f), 60f);
                Only(new[] { "_UseBand", "_UseBodies" }, "CloudSea_Lower");
                Shot(world, dir, "f4_cloud_sea_lower_only", 5.5f, eye, Quaternion.Euler(8f, 100f, 0f), 60f);
                Only(new[] { "_UseBand", "_UseBodies" }, "CloudPuffs");
                Shot(world, dir, "f5_cloud_puffs", 5.5f, eye, Quaternion.Euler(2f, 100f, 0f), 60f);
                Only(new string[0], "WindMotes");
                Shot(world, dir, "f6_wind_motes", 0f, eye, Quaternion.Euler(0f, 160f, 0f), 50f, noFog);
                Only(layers, "CloudSea_Upper", "CloudSea_Lower", "CloudPuffs", "WindMotes");
                Shot(world, dir, "f7_full_with_fog_volume", 19f, eye, Toward(moon, 19f, 6f), 70f);
                Shot(world, dir, "f7_no_fog_no_volume", 19f, eye, Toward(moon, 19f, 6f), 70f, () =>
                {
                    RenderSettings.fog = false;
                    world.volume.enabled = false;
                });
                world.volume.enabled = true;
                float[] hours = { 0f, 5.5f, 8f, 12f, 17.5f, 19f, 20.5f, 21.5f };
                foreach (float h in hours)
                {
                    Shot(world, dir, $"f8_time_{h:00.0}", h, eye, Quaternion.Euler(2f, 250f, 0f), 70f);
                }
            }
            finally
            {
                foreach (KeyValuePair<string, float> pair in saved)
                {
                    sky.SetFloat(pair.Key, pair.Value);
                }
                foreach (Renderer r in renderers)
                {
                    r.enabled = true;
                }
                world.volume.enabled = true;
                world.SetTime(19f);
                AssetDatabase.SaveAssets();
            }
            Debug.Log($"[DreamMovers] feature captures in {dir}");
        }

        /// <summary>Rotation looking at a sky object's azimuth; with pitch null it looks straight at the object.</summary>
        static Quaternion Toward(DMSkyBody body, float hour, float? elevation)
        {
            Vector3 dir = body.Evaluate(hour, out _, out _);
            if (elevation.HasValue)
            {
                dir.y = 0f;
                dir = Quaternion.AngleAxis(-elevation.Value, Vector3.Cross(Vector3.up, dir).normalized) * dir.normalized;
            }
            return Quaternion.LookRotation(dir);
        }

        static void Shot(DMSkyWorld world, string dir, string name, float hour, Vector3 from, Quaternion rotation, float fov, System.Action afterApply = null)
        {
            var go = new GameObject("CaptureCamera");
            var cam = go.AddComponent<Camera>();
            go.transform.SetPositionAndRotation(from, rotation);
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = CameraFar;
            if (!go.TryGetComponent(out UniversalAdditionalCameraData data))
            {
                data = go.AddComponent<UniversalAdditionalCameraData>();
            }
            data.renderPostProcessing = true;

            world.followTarget = go.transform;
            world.SetTime(hour);
            afterApply?.Invoke();
            world.Follow();
            foreach (ParticleSystem ps in world.GetComponentsInChildren<ParticleSystem>())
            {
                ps.Simulate(30f, true, true);
            }

            var rt = new RenderTexture(1920, 1080, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            world.followTarget = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
