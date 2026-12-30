using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>All the signs of one map as a single mesh: two hundred of them are drawn at once, like one.</summary>
    public class DMMapSigns
    {
        const float EdgeWidth = 0.005f;

        readonly List<Vector3> corners = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> triangles = new List<int>();

        public Mesh Mesh { get; } = new Mesh { name = "Map signs" };
        public int Count { get; private set; }

        public DMMapSigns() => Mesh.MarkDynamic();

        public void Clear()
        {
            corners.Clear();
            colors.Clear();
            triangles.Clear();
            Count = 0;
        }

        /// <param name="turn">Clockwise (degrees).</param>
        public void Add(Vector2 at, DMMapSign sign, float turn, Color color, Color edge)
        {
            float radius = sign.size * 0.5f;
            Shape(at, sign, radius + EdgeWidth, turn, edge);
            Shape(at, sign, radius, turn, color);
            Count++;
        }

        void Shape(Vector2 at, DMMapSign sign, float radius, float turn, Color32 color)
        {
            int first = corners.Count;
            corners.Add(at);
            colors.Add(color);
            int around = sign.points * 2;
            float tilt = turn * Mathf.Deg2Rad;
            float sin = Mathf.Sin(tilt), cos = Mathf.Cos(tilt);
            for (int i = 0; i < around; i++)
            {
                float angle = i * Mathf.PI * 2f / around;
                float reach = i % 2 == 0 ? radius : radius * sign.waist;
                float x = Mathf.Sin(angle) * reach;
                float y = Mathf.Cos(angle) * reach * sign.stretch;
                corners.Add(new Vector3(at.x + x * cos + y * sin, at.y - x * sin + y * cos, 0f));
                colors.Add(color);
                triangles.Add(first);
                triangles.Add(first + 1 + i);
                triangles.Add(first + 1 + (i + 1) % around);
            }
        }

        public void Draw()
        {
            Mesh.Clear();
            Mesh.SetVertices(corners);
            Mesh.SetColors(colors);
            Mesh.SetTriangles(triangles, 0, false);
            Mesh.bounds = new Bounds(Vector3.zero, Vector3.one);
        }
    }
}
