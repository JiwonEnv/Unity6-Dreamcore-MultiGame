using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The waiting room's wardrobe: a player who walks up to it and presses the interact key changes clothes
    /// (color set and hat) on the outfit screen. Purely local; the change itself goes to the server
    /// (<see cref="DMCharacterSelect.ChangeOutfit"/>). Not the dream's hiding wardrobes (<see cref="DMHidingSpot"/>).
    /// </summary>
    public class DMOutfitWardrobe : MonoBehaviour
    {
        /// <summary>From the doll to the wardrobe's front, on the floor (m).</summary>
        public const float Reach = 1.6f;
        /// <summary>The doll has to roughly face it (degrees either side).</summary>
        const float FacingAngle = 60f;

        static readonly List<DMOutfitWardrobe> All = new List<DMOutfitWardrobe>();

        [Tooltip("Where a player stands to use it (in front of the doors). Defaults to this transform.")]
        [SerializeField] Transform front;

        [SerializeField] Color wood = new Color(0.45f, 0.28f, 0.18f);
        [SerializeField] Color brass = new Color(0.85f, 0.7f, 0.3f);

        Vector3 Front => front != null ? front.position : transform.position;

        void Awake()
        {
            // Graybox: told apart from the walls by color (knobs in brass).
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
            {
                bool knob = part.name.StartsWith("Knob");
                DMShapes.Tint(part, knob ? brass : wood, knob ? 0.3f : 0.7f, knob ? 0.8f : 0f);
            }
        }

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        /// <summary>The wardrobe this doll stands at and faces, if any.</summary>
        public static DMOutfitWardrobe InReach(DMDoll doll)
        {
            if (doll == null)
            {
                return null;
            }
            Vector3 at = doll.transform.position;
            Vector3 facing = doll.transform.forward;
            facing.y = 0f;
            foreach (DMOutfitWardrobe wardrobe in All)
            {
                Vector3 to = wardrobe.transform.position - at;
                to.y = 0f;
                Vector3 toFront = wardrobe.Front - at;
                // The workshop has one upstairs, right above the merchant's window.
                if (Mathf.Abs(toFront.y) > 1.5f)
                {
                    continue;
                }
                toFront.y = 0f;
                if (toFront.magnitude <= Reach && Vector3.Angle(facing, to) <= FacingAngle)
                {
                    return wardrobe;
                }
            }
            return null;
        }
    }
}
