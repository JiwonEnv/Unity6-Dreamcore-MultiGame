using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Draws the whole quilt into one picture, cloth and cross-stitches, so that any number of patches is a single thing to draw.
    /// Only pixels: no scene, no network.
    /// </summary>
    public class DMPatchPainter
    {
        /// <summary>Pixels of one stitch, and of the cloth around the picture.</summary>
        const int Stitch = 4;
        const int Border = 8;
        public const int Cell = DMPatchMotif.Size * Stitch + Border * 2;

        readonly int columns;
        readonly int rows;
        readonly Color32[] pixels;

        public DMPatchPainter(int columns, int rows)
        {
            this.columns = columns;
            this.rows = rows;
            pixels = new Color32[Width * Height];
        }

        public int Width => columns * Cell;
        public int Height => rows * Cell;
        public Color32[] Pixels => pixels;

        /// <summary>A place nothing is sewn on yet.</summary>
        public void Empty(int place, Color cloth, Color seam)
        {
            Cloth(place, cloth);
            Seam(place, seam);
        }

        /// <summary>A patch with this many of its stitches in (all: int.MaxValue).</summary>
        public void Patch(int place, DMPatchMotif motif, Color seam, int stitches = int.MaxValue)
        {
            Cloth(place, motif.cloth);
            Seam(place, seam);
            List<(int X, int Y, Color Thread)> all = motif.Stitches();
            for (int i = 0; i < all.Count && i < stitches; i++)
            {
                Cross(place, Border + all[i].X * Stitch, Border + all[i].Y * Stitch, all[i].Thread);
            }
        }

        /// <summary>Woven: every other thread a little darker, and a dark line where two patches meet.</summary>
        void Cloth(int place, Color cloth)
        {
            for (int y = 0; y < Cell; y++)
            {
                for (int x = 0; x < Cell; x++)
                {
                    bool meets = x == 0 || y == 0 || x == Cell - 1 || y == Cell - 1;
                    float light = meets ? 0.55f : (x / 2 + y / 2) % 2 == 0 ? 1f : 0.94f;
                    Set(place, x, y, Shade(cloth, light));
                }
            }
        }

        /// <summary>A running stitch all the way round.</summary>
        void Seam(int place, Color thread)
        {
            const int inset = 3;
            const int dash = 4;
            for (int i = inset; i < Cell - inset; i++)
            {
                if ((i - inset) / dash % 2 == 0)
                {
                    Set(place, i, inset, thread);
                    Set(place, i, Cell - 1 - inset, thread);
                    Set(place, inset, i, thread);
                    Set(place, Cell - 1 - inset, i, thread);
                }
            }
        }

        void Cross(int place, int left, int top, Color thread)
        {
            for (int y = 0; y < Stitch; y++)
            {
                for (int x = 0; x < Stitch; x++)
                {
                    bool onThread = x == y || x + y == Stitch - 1;
                    Set(place, left + x, top + y, Shade(thread, onThread ? 1f : 0.78f));
                }
            }
        }

        static Color Shade(Color color, float light) => new Color(color.r * light, color.g * light, color.b * light);

        /// <summary>x from the left and y from the top of a place; places run from the top left, row by row.</summary>
        void Set(int place, int x, int y, Color color)
        {
            color.a = 1f;
            pixels[(Height - 1 - (place / columns * Cell + y)) * Width + place % columns * Cell + x] = color;
        }
    }
}
