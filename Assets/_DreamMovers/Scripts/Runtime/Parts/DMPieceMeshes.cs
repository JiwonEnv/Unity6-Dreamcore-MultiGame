using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The small meshes of <see cref="DMPieceShape"/>, one unit across, each made once.</summary>
    public static class DMPieceMeshes
    {
        static Mesh shard;
        static Mesh puff;

        public static Mesh Of(DMPieceShape shape)
        {
            if (shape == DMPieceShape.Puff)
            {
                return puff != null ? puff : puff = Round();
            }
            return shard != null ? shard : shard = Wedge();
        }

        /// <summary>A flat broken triangle, one unit across.</summary>
        static Mesh Wedge()
        {
            Vector2[] outline = { new Vector2(-0.5f, -0.35f), new Vector2(0.45f, -0.2f), new Vector2(-0.1f, 0.5f) };
            const float half = 0.08f;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Face(params Vector3[] corners)
            {
                int first = vertices.Count;
                vertices.AddRange(corners);
                for (int i = 1; i + 1 < corners.Length; i++)
                {
                    triangles.Add(first);
                    triangles.Add(first + i);
                    triangles.Add(first + i + 1);
                }
            }
            Vector3 At(int i, float z) => new Vector3(outline[i].x, outline[i].y, z);
            Face(At(0, -half), At(2, -half), At(1, -half));
            Face(At(0, half), At(1, half), At(2, half));
            for (int i = 0; i < 3; i++)
            {
                int next = (i + 1) % 3;
                Face(At(i, -half), At(next, -half), At(next, half), At(i, half));
            }
            var wedge = new Mesh { name = "DM Shard" };
            wedge.SetVertices(vertices);
            wedge.SetTriangles(triangles, 0);
            wedge.RecalculateNormals();
            wedge.RecalculateBounds();
            return wedge;
        }

        /// <summary>A ball with few faces: hundreds may be in the air.</summary>
        static Mesh Round()
        {
            const int around = 8;
            const int rings = 5;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int ring = 0; ring <= rings; ring++)
            {
                float down = Mathf.PI * ring / rings;
                for (int i = 0; i < around; i++)
                {
                    float turn = 2f * Mathf.PI * i / around;
                    vertices.Add(new Vector3(Mathf.Sin(down) * Mathf.Cos(turn), Mathf.Cos(down), Mathf.Sin(down) * Mathf.Sin(turn)) * 0.5f);
                }
            }
            for (int ring = 0; ring < rings; ring++)
            {
                for (int i = 0; i < around; i++)
                {
                    int next = (i + 1) % around;
                    int a = ring * around + i, b = ring * around + next, c = a + around, d = b + around;
                    triangles.AddRange(new[] { a, b, c, b, d, c });
                }
            }
            var mesh = new Mesh { name = "DM Puff" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(vertices.ConvertAll(v => v.normalized));
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
