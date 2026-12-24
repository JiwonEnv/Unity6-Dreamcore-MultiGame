using UnityEngine;

namespace DreamMovers
{
    /// <summary>The rubber band of a slingshot and what lies in it: two strips from the fork's ends to the middle, drawn back.</summary>
    public class DMSlingBand
    {
        readonly DMRangedWeaponData data;
        readonly Transform[] strips = new Transform[2];
        readonly Transform loaded;

        public DMSlingBand(Transform look, DMRangedWeaponData data)
        {
            this.data = data;
            for (int i = 0; i < strips.Length; i++)
            {
                strips[i] = DMShapes.AddPart(look, "Band", DMShape.Cube, Vector3.zero, Vector3.one, data.bandColor).transform;
            }
            loaded = DMShapes.AddPart(look, "Loaded", DMShape.Cylinder, Vector3.zero, new Vector3(data.shotSize.x, data.shotSize.y, data.shotSize.x), data.shotColor, 0.4f, 0f, new Vector3(90f, 0f, 0f)).transform;
        }

        /// <param name="draw">0 loose, 1 drawn all the way.</param>
        /// <param name="isLoaded">Whether something lies in it.</param>
        public void Pose(float draw, bool isLoaded)
        {
            Vector3 middle = data.pouch + Vector3.back * (data.drawBack * draw);
            for (int i = 0; i < strips.Length; i++)
            {
                Vector3 end = data.bandEnd;
                end.x *= i == 0 ? 1f : -1f;
                Vector3 along = middle - end;
                strips[i].localPosition = end + along * 0.5f;
                strips[i].localRotation = Quaternion.LookRotation(along);
                // Thinner the further it is drawn.
                strips[i].localScale = new Vector3(Mathf.Lerp(0.012f, 0.007f, draw), 0.018f, along.magnitude);
            }
            loaded.localPosition = middle;
            if (loaded.gameObject.activeSelf != isLoaded)
            {
                loaded.gameObject.SetActive(isLoaded);
            }
        }
    }
}
