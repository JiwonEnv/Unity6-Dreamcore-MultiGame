using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Where each tile sits in an atlas group. Tiles fill a square grid row by row from the bottom left, which is where
    /// both pixel (0, 0) and UV (0, 0) are. Only arithmetic, so it is tested on its own.
    /// </summary>
    public static class AtlasLayout
    {
        /// <summary>How many tiles the largest atlas holds.</summary>
        public static int Capacity(int tile, int largest)
        {
            int columns = largest / tile;
            return columns * columns;
        }

        /// <summary>The smallest square side (tile × a power of two) that holds count tiles; 0 when even the largest is too small.</summary>
        public static int AtlasSide(int count, int tile, int largest)
        {
            int side = tile;
            while ((side / tile) * (side / tile) < count)
            {
                side *= 2;
            }
            return side <= largest ? side : 0;
        }

        /// <summary>
        /// The atlas's width and height: the square side above, or half as high when the models fill no more than its
        /// lower half (a 4096 × 2048 holds 32 tiles of 512 in half the memory). Zero when even the largest is too small.
        /// </summary>
        public static Vector2Int AtlasSize(int count, int tile, int largest)
        {
            int side = AtlasSide(count, tile, largest);
            if (side == 0)
            {
                return Vector2Int.zero;
            }
            int half = side / 2;
            bool halfDoes = half >= tile && (side / tile) * (half / tile) >= count;
            return new Vector2Int(side, halfDoes ? half : side);
        }

        /// <summary>The tile's pixels, gutter included. width: the atlas's.</summary>
        public static RectInt Tile(int index, int tile, int width)
        {
            int columns = width / tile;
            return new RectInt(index % columns * tile, index / columns * tile, tile, tile);
        }

        /// <summary>Side of the picture inside a tile, once the gutter is taken off both edges.</summary>
        public static int Inner(int tile, int gutter) => tile - 2 * gutter;

        /// <summary>The picture's part of the tile, in atlas UV.</summary>
        public static Rect InnerUV(int index, int tile, Vector2Int atlas, int gutter)
        {
            RectInt cell = Tile(index, tile, atlas.x);
            int inner = Inner(tile, gutter);
            return new Rect((cell.x + gutter) / (float)atlas.x, (cell.y + gutter) / (float)atlas.y, inner / (float)atlas.x, inner / (float)atlas.y);
        }

        /// <summary>A UV of the original texture (0~1) moved into its tile.</summary>
        public static Vector2 MapUV(Vector2 uv, Rect inner) =>
            new Vector2(inner.x + uv.x * inner.width, inner.y + uv.y * inner.height);

        public static bool IsPowerOfTwo(int value) => value > 0 && (value & (value - 1)) == 0;

        /// <summary>
        /// About how much GPU memory one atlas texture takes, with mipmaps: compressed formats keep 1 byte a pixel
        /// (BC7, BC5), or half that when there is no alpha (BC1). A rough figure for the inspector, not a measurement.
        /// </summary>
        public static float Megabytes(Vector2Int atlas, bool halfByte) => atlas.x * (float)atlas.y * (halfByte ? 0.5f : 1f) * 4f / 3f / (1024f * 1024f);
    }
}
