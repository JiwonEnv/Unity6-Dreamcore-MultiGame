using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DreamMovers
{
    /// <summary>The doll's placeholder body and the clothes on it. Its own player sees only the shadow.</summary>
    public class DMDollBody
    {
        readonly Transform root;
        readonly MeshRenderer torso;
        readonly MeshRenderer head;
        /// <summary>The ears, collar and hat this doll wears.</summary>
        readonly List<Renderer> lookParts = new List<Renderer>();
        /// <summary>What was last put on, none yet at first.</summary>
        DMLook? dressedAs;

        public DMDollBody(Transform doll)
        {
            root = new GameObject("Body").transform;
            root.SetParent(doll, false);
            torso = DMShapes.AddPart(root, "Torso", DMShape.Cylinder, Vector3.zero, Vector3.one, Color.white);
            head = DMShapes.AddPart(root, "Head", DMShape.Sphere, Vector3.zero, Vector3.one, Color.white);
            Fit(false);
        }

        public void Show(bool visible) => root.gameObject.SetActive(visible);

        /// <summary>Fits the body to the standing or crouched capsule (UE offsets, from the feet).</summary>
        public void Fit(bool crouched)
        {
            torso.transform.localPosition = new Vector3(0f, crouched ? 0.2f : 0.4f, 0f);
            torso.transform.localScale = DMShapes.ScaleFor(DMShape.Cylinder, new Vector3(0.5f, crouched ? 0.4f : 0.8f, 0.5f));
            head.transform.localPosition = new Vector3(0f, crouched ? 0.45f : 1f, 0f);
            head.transform.localScale = Vector3.one * (crouched ? 0.4f : 0.45f);
        }

        /// <summary>Tips the head (degrees, down is positive), leans the body to a side (degrees) and lifts it (m).</summary>
        public void Pose(float headPitch, float rock, float lift)
        {
            head.transform.localRotation = Quaternion.Euler(headPitch, 0f, 0f);
            root.localRotation = Quaternion.Euler(0f, 0f, rock);
            root.localPosition = Vector3.up * lift;
        }

        /// <summary>Only other players see the body; its shadow stays.</summary>
        public void OnlyShadow()
        {
            torso.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            head.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        /// <summary>The next <see cref="Wear"/> dresses it again, whatever it wears.</summary>
        public void Undress() => dressedAs = null;

        /// <summary>Puts the look on, unless it wears that already.</summary>
        public void Wear(DMLook look, bool onlyShadow)
        {
            if (dressedAs.HasValue && dressedAs.Value.Equals(look))
            {
                return;
            }
            dressedAs = look;
            DMWardrobeData.Current.Dress(look, torso, head, lookParts);
            if (onlyShadow)
            {
                // The dressing room shows its player a figure of its own.
                foreach (Renderer part in lookParts)
                {
                    part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                }
            }
        }
    }
}
