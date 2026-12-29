using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Draws the picture of a cloth element (its background, with its slices) bent like a <see cref="DMClothSheet"/>. With
    /// "shade" it only draws the shadows of the folds, to lie over what is sewn on.
    /// </summary>
    public class DMClothDrawing : VisualElement
    {
        /// <summary>How far away the viewer is, in heights of the cloth.</summary>
        const float ViewerAway = 2.4f;
        const float EyeHeight = 0.35f;
        const float DarkestFold = 0.6f;
        const float DarkByLean = 1.7f;
        const float RollShadow = 0.6f;
        const float RollShadowReach = 0.12f;
        const int Across = 8;
        const int Down = 40;

        readonly VisualElement cloth;
        readonly bool shade;
        readonly List<Vector2> columns = new List<Vector2>();
        readonly List<Vector2> rows = new List<Vector2>();
        DMClothSheet sheet;
        float bent;

        public DMClothDrawing(VisualElement cloth, bool shade)
        {
            this.cloth = cloth;
            this.shade = shade;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            generateVisualContent += Draw;
        }

        /// <param name="next">Null draws nothing.</param>
        /// <param name="nextBent">1 is as the sheet is, 0 is flat.</param>
        public void Show(DMClothSheet next, float nextBent)
        {
            sheet = next;
            bent = nextBent;
            Rect place = cloth.layout;
            style.left = place.x;
            style.top = place.y;
            style.width = place.width;
            style.height = place.height;
            MarkDirtyRepaint();
        }

        /// <summary>Where a spot of a cloth of this size is seen.</summary>
        public static Vector2 Seen(DMClothSheet sheet, Vector2 size, float across, float down, float bent)
        {
            Vector3 at = sheet.At(across, down);
            float nearer = ViewerAway * size.y / (ViewerAway * size.y - at.z);
            var eye = new Vector2(size.x * 0.5f, size.y * EyeHeight);
            Vector2 seen = eye + (new Vector2(at.x, at.y) - eye) * nearer;
            return Vector2.LerpUnclamped(new Vector2(across * size.x, down * size.y), seen, bent);
        }

        void Draw(MeshGenerationContext context)
        {
            Texture2D picture = cloth.resolvedStyle.backgroundImage.texture;
            Vector2 size = cloth.layout.size;
            if (sheet == null || picture == null || !(size.x > 0f && size.y > 0f) || sheet.Out <= 0f)
            {
                return;
            }
            IResolvedStyle look = cloth.resolvedStyle;
            float scale = look.unitySliceScale;
            Lines(columns, size.x, picture.width, look.unitySliceLeft, look.unitySliceRight, scale, Across, 1f);
            Lines(rows, size.y, picture.height, look.unitySliceTop, look.unitySliceBottom, scale, Down, sheet.Out);
            MeshWriteData mesh = context.Allocate(columns.Count * rows.Count, (columns.Count - 1) * (rows.Count - 1) * 6, picture);
            Rect region = mesh.uvRegion;
            foreach (Vector2 row in rows)
            {
                foreach (Vector2 column in columns)
                {
                    Vector2 seen = Seen(sheet, size, column.x, row.x, bent);
                    mesh.SetNextVertex(new Vertex
                    {
                        position = new Vector3(seen.x, seen.y, Vertex.nearZ),
                        tint = shade ? new Color(0f, 0f, 0f, Darkness(column.x, row.x)) : Color.white,
                        uv = new Vector2(region.x + column.y * region.width, region.y + (1f - row.y) * region.height)
                    });
                }
            }
            for (int row = 0; row < rows.Count - 1; row++)
            {
                for (int column = 0; column < columns.Count - 1; column++)
                {
                    int i = row * columns.Count + column, below = i + columns.Count;
                    foreach (int corner in new[] { i, i + 1, below + 1, below + 1, below, i })
                    {
                        mesh.SetNextIndex((ushort)corner);
                    }
                }
            }
        }

        float Darkness(float across, float down) =>
            Mathf.Clamp(-sheet.Lean(across, down) * DarkByLean + UnderRoll(down), 0f, DarkestFold) * bent;

        /// <summary>The roll in front of it throws a shadow on what is just above.</summary>
        float UnderRoll(float down) =>
            sheet.Out < 1f ? RollShadow * Mathf.Clamp01(1f - (sheet.Out - down) / RollShadowReach) : 0f;

        /// <summary>Which part of a sliced picture (0..1) is at this part of the element.</summary>
        public static float InPicture(float at, float length, float pictureLength, float first, float last, float scale)
        {
            float firstEnd = first * scale / length, lastStart = 1f - last * scale / length;
            return at <= firstEnd ? at * length / scale / pictureLength
                : at >= lastStart ? 1f - (1f - at) * length / scale / pictureLength
                : Mathf.Lerp(first / pictureLength, 1f - last / pictureLength, Mathf.InverseLerp(firstEnd, lastStart, at));
        }

        /// <summary>
        /// The lines of the net one way: where on the cloth (x, 0..1) and where in the picture (y, 0..1). The slices are lines
        /// of their own, so that the edges look just as in the element's background.
        /// </summary>
        static void Lines(List<Vector2> lines, float length, float pictureLength, float first, float last, float scale, int count, float until)
        {
            lines.Clear();
            float firstEnd = first * scale / length, lastStart = 1f - last * scale / length;
            void Add(float at) => lines.Add(new Vector2(at, InPicture(at, length, pictureLength, first, last, scale)));
            float previous = 0f;
            Add(0f);
            for (int i = 1; i <= count; i++)
            {
                float next = Mathf.Min((float)i / count, until);
                foreach (float edge in new[] { firstEnd, lastStart })
                {
                    if (edge > previous && edge < next)
                    {
                        Add(edge);
                    }
                }
                if (next > previous)
                {
                    Add(next);
                }
                previous = next;
            }
        }
    }
}
