using NUnit.Framework;
using UnityEngine;

namespace DreamMovers.Editor.Tests
{
    /// <summary>The arithmetic and pixel work of the decor baker (EditMode: Test Runner → EditMode).</summary>
    public class DecorBakeTests
    {
        [Test]
        public void TheAtlasGrowsOnlyAsFarAsItsDecorNeed()
        {
            Assert.AreEqual(512, DecorLayout.AtlasSide(1, 512, 4096));
            Assert.AreEqual(1024, DecorLayout.AtlasSide(4, 512, 4096));
            Assert.AreEqual(2048, DecorLayout.AtlasSide(5, 512, 4096));
            Assert.AreEqual(4096, DecorLayout.AtlasSide(30, 512, 4096), "30 front decor in tiles of 512");
            Assert.AreEqual(0, DecorLayout.AtlasSide(65, 512, 4096), "more than 64 tiles of 512 do not fit in 4096");
            Assert.AreEqual(64, DecorLayout.Capacity(512, 4096));
        }

        [Test]
        public void AHalfFullAtlasIsHalfAsHigh()
        {
            Assert.AreEqual(new Vector2Int(4096, 2048), DecorLayout.AtlasSize(30, 512, 4096), "30 tiles fit in 8 × 4");
            Assert.AreEqual(new Vector2Int(4096, 4096), DecorLayout.AtlasSize(33, 512, 4096));
            Assert.AreEqual(new Vector2Int(512, 512), DecorLayout.AtlasSize(1, 512, 4096), "one tile stays square");
            Assert.AreEqual(new Vector2Int(1024, 512), DecorLayout.AtlasSize(2, 512, 4096));
            Assert.AreEqual(Vector2Int.zero, DecorLayout.AtlasSize(65, 512, 4096));
        }

        [Test]
        public void TilesFillRowsFromTheBottomLeft()
        {
            Assert.AreEqual(new RectInt(0, 0, 512, 512), DecorLayout.Tile(0, 512, 2048));
            Assert.AreEqual(new RectInt(1536, 0, 512, 512), DecorLayout.Tile(3, 512, 2048));
            Assert.AreEqual(new RectInt(512, 1024, 512, 512), DecorLayout.Tile(9, 512, 2048));
        }

        [Test]
        public void UVsLandInsideTheirTileAndClearOfTheGutter()
        {
            Rect inner = DecorLayout.InnerUV(5, 256, new Vector2Int(1024, 1024), 8);
            // tile 5 of a 4 × 4 grid: second row, second column
            Assert.AreEqual((256 + 8) / 1024f, DecorLayout.MapUV(Vector2.zero, inner).x, 1e-6f);
            Assert.AreEqual((256 + 8) / 1024f, DecorLayout.MapUV(Vector2.zero, inner).y, 1e-6f);
            Assert.AreEqual((512 - 8) / 1024f, DecorLayout.MapUV(Vector2.one, inner).x, 1e-6f);
            Assert.AreEqual((512 - 8) / 1024f, DecorLayout.MapUV(Vector2.one, inner).y, 1e-6f);

            // in a 1024 × 512 atlas the same tile is twice as tall in UV as in a square one
            Rect wide = DecorLayout.InnerUV(1, 256, new Vector2Int(1024, 512), 8);
            Assert.AreEqual((256 + 8) / 1024f, DecorLayout.MapUV(Vector2.zero, wide).x, 1e-6f);
            Assert.AreEqual(8 / 512f, DecorLayout.MapUV(Vector2.zero, wide).y, 1e-6f);
            Assert.AreEqual((256 - 8) / 512f, DecorLayout.MapUV(Vector2.one, wide).y, 1e-6f);
        }

        [Test]
        public void ShrinkingAveragesEveryPixel()
        {
            var source = new[]
            {
                new Color32(0, 0, 0, 0), new Color32(100, 200, 40, 255),
                new Color32(200, 0, 80, 255), new Color32(100, 200, 40, 255),
            };
            Color32[] one = DecorTextures.Resize(source, 2, 2, 1);
            Assert.AreEqual(new Color32(100, 100, 40, 191), one[0]);
        }

        [Test]
        public void TheGutterRepeatsTheEdgeOfThePicture()
        {
            const int side = 8;
            Color32[] atlas = DecorTextures.Filled(side * side, new Color32(0, 0, 0, 0));
            Color32 red = new Color32(255, 0, 0, 255);
            Color32 blue = new Color32(0, 0, 255, 255);
            // a 2 × 2 picture: bottom row red, top row blue
            var picture = new[] { red, red, blue, blue };
            DecorTextures.Place(atlas, side, new RectInt(4, 4, 4, 4), 1, picture, 2);

            Assert.AreEqual(red, atlas[4 * side + 4], "the gutter corner takes the nearest pixel");
            Assert.AreEqual(red, atlas[5 * side + 5], "the picture starts one pixel in");
            Assert.AreEqual(blue, atlas[7 * side + 7]);
            Assert.AreEqual(new Color32(0, 0, 0, 0), atlas[3 * side + 3], "outside the tile nothing changes");
        }

        [Test]
        public void SmoothnessGoesIntoTheColoursAlpha()
        {
            var color = new[] { new Color32(10, 20, 30, 255), new Color32(40, 50, 60, 255) };
            var metalSmooth = new[] { new Color32(0, 0, 0, 77), new Color32(0, 0, 0, 200) };
            DecorTextures.SmoothnessIntoAlpha(color, metalSmooth);
            Assert.AreEqual(77, color[0].a);
            Assert.AreEqual(200, color[1].a);
            Assert.AreEqual(10, color[0].r, "the colour stays");

            DecorTextures.SmoothnessIntoAlpha(color, null);
            Assert.AreEqual(255, color[0].a, "no map: fully smooth, scaled by the atlas's smoothness");
        }
    }
}
