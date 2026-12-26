using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// The pieces graybox test scenes are built from: boxes, walls with openings, signs, colored materials and review
    /// shots. Use it with "using static DreamMovers.Editor.GrayboxKit" and call <see cref="Begin"/> first.
    /// </summary>
    public static class GrayboxKit
    {
        internal static readonly Color WallColor = new Color(0.85f, 0.82f, 0.78f);
        internal static readonly Color Wood = new Color(0.62f, 0.45f, 0.32f);
        internal static readonly Color MarkColor = new Color(0.9f, 0.8f, 0.45f);

        const float WallThickness = 0.2f;

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static string assetFolder;
        static Font labelFont;

        /// <summary>Materials and meshes made from here on go into this folder.</summary>
        internal static void Begin(string folder)
        {
            assetFolder = folder;
            materials.Clear();
            labelFont = DMFontSet.Current.title;
        }

        // ---- Walls ----

        internal struct Opening
        {
            public float From, To, Bottom, Top;
            public Opening(float from, float to, float bottom, float top) { From = from; To = to; Bottom = bottom; Top = top; }
        }

        /// <summary>A wall running along X at a fixed z, split around its openings (spans on X).</summary>
        internal static void WallAlongX(GameObject parent, string name, float z, float x0, float x1, float y0, float y1, Opening[] openings = null)
        {
            Wall(parent, name, x0, x1, y0, y1, openings, (a, b, c, d) => Span(a, c, z - WallThickness * 0.5f, b, d, z + WallThickness * 0.5f));
        }

        /// <summary>A wall running along Z at a fixed x, split around its openings (spans on Z).</summary>
        internal static void WallAlongZ(GameObject parent, string name, float x, float z0, float z1, float y0, float y1, Opening[] openings = null)
        {
            Wall(parent, name, z0, z1, y0, y1, openings, (a, b, c, d) => Span(x - WallThickness * 0.5f, c, a, x + WallThickness * 0.5f, d, b));
        }

        internal static void Wall(GameObject parent, string name, float from, float to, float y0, float y1, Opening[] openings, System.Func<float, float, float, float, Bounds> make)
        {
            var cuts = new List<Opening>(openings ?? new Opening[0]);
            cuts.Sort((a, b) => a.From.CompareTo(b.From));
            float cursor = from;
            int n = 0;
            foreach (Opening o in cuts)
            {
                if (o.From > cursor)
                {
                    Box(parent, $"{name}_{n++}", make(cursor, o.From, y0, y1), "Wall", WallColor);
                }
                if (o.Bottom > y0)
                {
                    Box(parent, $"{name}_{n++}_Below", make(o.From, o.To, y0, o.Bottom), "Wall", WallColor);
                }
                if (o.Top < y1)
                {
                    Box(parent, $"{name}_{n++}_Above", make(o.From, o.To, o.Top, y1), "Wall", WallColor);
                }
                cursor = o.To;
            }
            if (to > cursor)
            {
                Box(parent, $"{name}_{n}", make(cursor, to, y0, y1), "Wall", WallColor);
            }
        }

        // ---- Shapes ----

        internal static Bounds Span(float x0, float y0, float z0, float x1, float y1, float z1)
        {
            var b = new Bounds();
            b.SetMinMax(new Vector3(Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Min(z0, z1)), new Vector3(Mathf.Max(x0, x1), Mathf.Max(y0, y1), Mathf.Max(z0, z1)));
            return b;
        }

        internal static GameObject Group(GameObject parent, string name)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent.transform, false);
            return group;
        }

        internal static GameObject Box(GameObject parent, string name, Bounds bounds, string material, Color color, bool collider = true)
        {
            GameObject box = Box(parent, name, Vector3.zero, material, color, collider);
            box.transform.localPosition = bounds.center;
            box.transform.localScale = bounds.size;
            return box;
        }

        internal static GameObject Box(GameObject parent, string name, Vector3 center, string material, Color color, bool collider = true)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent.transform, false);
            box.transform.localPosition = center;
            if (!collider)
            {
                Object.DestroyImmediate(box.GetComponent<Collider>());
            }
            Paint(box, material, color);
            box.isStatic = true;
            return box;
        }

        internal static void Paint(GameObject target, string name, Color color)
        {
            target.GetComponent<MeshRenderer>().sharedMaterial = MaterialFor(name, color);
        }

        internal static Material MaterialFor(string name, Color color)
        {
            string key = name.Split(' ')[0].Replace('.', '_');
            if (materials.TryGetValue(key, out Material cached))
            {
                return cached;
            }
            string folder = assetFolder + "/Materials";
            EnsureFolder(folder);
            string path = $"{folder}/M_{key}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(material);
            materials[key] = material;
            return material;
        }

        internal static void Label(GameObject parent, string text, Vector3 position, float size = 0.6f)
        {
            var label = new GameObject($"Label · {text}");
            label.transform.SetParent(parent.transform, false);
            label.transform.localPosition = position;
            var mesh = label.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = labelFont;
            mesh.fontSize = 64;
            mesh.characterSize = size * 0.1f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.color = new Color(0.17f, 0.11f, 0.2f);
            label.GetComponent<MeshRenderer>().sharedMaterial = labelFont.material;
        }

        /// <summary>
        /// A sign on a wall: light letters on a dark board that fits them, hidden by what is in front of it. at: on the
        /// wall's face; look: the way somebody reading it looks (into the wall); height: of the letters (m).
        /// </summary>
        internal static GameObject Sign(GameObject parent, string text, Vector3 at, Vector3 look, float height = 0.26f)
        {
            const float thick = 0.06f;
            const float letterFontSize = 64f;
            var sign = new GameObject($"Sign · {text}");
            sign.transform.SetParent(parent.transform, false);
            sign.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look));

            var letters = new GameObject("Letters");
            letters.transform.SetParent(sign.transform, false);
            letters.transform.localPosition = Vector3.back * (thick + 0.01f);
            var mesh = letters.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = labelFont;
            mesh.fontSize = (int)letterFontSize;
            mesh.characterSize = height * 10f / letterFontSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = new Color(1f, 0.97f, 0.9f);
            var renderer = letters.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = LetterMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Korean letters are about as wide as they are high, spaces a third of it.
            string[] lines = text.Split('\n');
            float width = 0f;
            foreach (string line in lines)
            {
                float length = 0f;
                foreach (char letter in line)
                {
                    length += height * (letter == ' ' || letter == '·' ? 0.35f : 0.95f);
                }
                width = Mathf.Max(width, length);
            }
            GameObject board = Box(sign, "Board", Vector3.back * (thick * 0.5f), "SignBoard", new Color(0.13f, 0.09f, 0.18f), false);
            board.transform.localScale = new Vector3(width + height * 1.2f, height * (0.4f + 1.3f * lines.Length), thick);
            return sign;
        }

        static Material LetterMaterial()
        {
            string path = $"{assetFolder}/Materials/M_SignText.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                EnsureFolder(assetFolder + "/Materials");
                material = new Material(Shader.Find("DreamMovers/Sign Text"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.mainTexture = labelFont.material.mainTexture;
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        internal static void Figure(GameObject parent, string name, Vector3 feet, float height, float radius, Color color)
        {
            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = name;
            capsule.transform.SetParent(parent.transform, false);
            capsule.transform.localPosition = feet + Vector3.up * height * 0.5f;
            capsule.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            Object.DestroyImmediate(capsule.GetComponent<Collider>());
            Paint(capsule, name, color);
        }

        internal static Mesh ConeMesh(Vector3 center, float rx, float rz, float tipY)
        {
            string path = assetFolder + "/Island_Underside.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                EnsureFolder(assetFolder);
                mesh = new Mesh { name = "Island_Underside" };
                AssetDatabase.CreateAsset(mesh, path);
            }
            const int segments = 40;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var tip = new Vector3(center.x, tipY, center.z);
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments;
                float a1 = (i + 1) * Mathf.PI * 2f / segments;
                var p0 = new Vector3(center.x + Mathf.Cos(a0) * rx, center.y, center.z + Mathf.Sin(a0) * rz);
                var p1 = new Vector3(center.x + Mathf.Cos(a1) * rx, center.y, center.z + Mathf.Sin(a1) * rz);
                int start = vertices.Count;
                vertices.Add(p0);
                vertices.Add(tip);
                vertices.Add(p1);
                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // ---- Review shots ----

        /// <summary>The folder after -captureDir on the command line, or this one.</summary>
        internal static string CaptureFolder(string dir)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-captureDir")
                {
                    dir = args[i + 1];
                }
            }
            Directory.CreateDirectory(dir);
            return dir;
        }

        internal static void Shot(string dir, string name, Vector3 from, Vector3 at, float fov, float ortho = 0f)
        {
            var go = new GameObject("CaptureCamera");
            var cam = go.AddComponent<Camera>();
            go.transform.position = from;
            go.transform.LookAt(at);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.82f, 0.78f, 0.88f);
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;
            if (ortho > 0f)
            {
                cam.orthographic = true;
                cam.orthographicSize = ortho;
            }
            else
            {
                cam.fieldOfView = fov;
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
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }
}
