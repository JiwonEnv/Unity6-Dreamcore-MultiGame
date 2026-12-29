using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The turning front of the rolled up cloth, between the two ends in the roll's picture (its left and right slices): the
    /// cloth's own picture around a cylinder, so that weave and stitches run round as it unwinds.
    /// </summary>
    public class DMClothRoll : VisualElement
    {
        const int Around = 12;
        const float Darkest = 0.45f;
        /// <summary>The light comes from this far above the viewer, in radians.</summary>
        const float LightFrom = 0.5f;
        /// <summary>The spiral at each end, as a part of the picture's slice there.</summary>
        const float EndOfSlice = 0.62f;

        /// <summary>The ends in the picture do not reach its very edge.</summary>
        const float Flush = 0.94f;

        readonly VisualElement cloth;
        float part;
        float thick = 1f;

        public DMClothRoll(VisualElement cloth)
        {
            this.cloth = cloth;
            pickingMode = PickingMode.Ignore;
            this.StretchToParentSize();
            generateVisualContent += Draw;
        }

        /// <param name="nextPart">How much of the cloth is out of the roll, 0..1.</param>
        /// <param name="nextThick">How thick the roll still is, 1 at first.</param>
        public void Turn(float nextPart, float nextThick)
        {
            part = nextPart;
            thick = nextThick;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            IResolvedStyle look = cloth.resolvedStyle;
            Texture2D picture = look.backgroundImage.texture;
            Vector2 size = layout.size;
            float whole = cloth.layout.height;
            if (picture == null || !(whole > 0f && size.x > 0f && size.y > 0f))
            {
                return;
            }
            float end = parent.resolvedStyle.unitySliceLeft * parent.resolvedStyle.unitySliceScale * EndOfSlice;
            float radius = size.y * 0.5f;
            MeshWriteData mesh = context.Allocate((Around + 1) * 2, Around * 6, picture);
            Rect region = mesh.uvRegion;
            for (int i = 0; i <= Around; i++)
            {
                // From the top of the roll to its underside. The cloth leaves it behind, so the front runs down.
                float angle = Mathf.PI * ((float)i / Around - 0.5f);
                float along = Mathf.Min(1f, part + radius * thick * (Mathf.PI - angle) / whole);
                float inPicture = DMClothDrawing.InPicture(along, whole, picture.height, look.unitySliceTop, look.unitySliceBottom, look.unitySliceScale);
                float light = Mathf.Lerp(Darkest, 1f, Mathf.Clamp01(Mathf.Cos(angle + LightFrom)));
                for (int side = 0; side < 2; side++)
                {
                    mesh.SetNextVertex(new Vertex
                    {
                        position = new Vector3(side == 0 ? end : size.x - end, radius * (1f + Flush * Mathf.Sin(angle)), Vertex.nearZ),
                        tint = new Color(light, light, light, 1f),
                        uv = new Vector2(region.x + side * region.width, region.y + (1f - inPicture) * region.height)
                    });
                }
            }
            for (int i = 0; i < Around; i++)
            {
                int corner = i * 2;
                foreach (int next in new[] { corner, corner + 1, corner + 3, corner + 3, corner + 2, corner })
                {
                    mesh.SetNextIndex((ushort)next);
                }
            }
        }
    }
}
