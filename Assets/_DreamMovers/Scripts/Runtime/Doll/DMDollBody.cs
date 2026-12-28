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
        bool onlyShadow;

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

        public void Pose(in DMDollPose pose)
        {
            head.transform.localRotation = Quaternion.Euler(pose.headPitch, pose.headTurn, 0f);
            root.localRotation = Quaternion.Euler(pose.bow, pose.turn, pose.lean);
            root.localPosition = Vector3.up * pose.lift;
        }

        /// <summary>How big it is, from its feet up; 1 is as it should be.</summary>
        public void Grow(float size) => root.localScale = Vector3.one * size;

        /// <summary>For whoever looks out of this doll's eyes on this machine: the body would be in the way. Its shadow stays.</summary>
        public void OnlyShadow(bool only)
        {
            if (onlyShadow == only)
            {
                return;
            }
            onlyShadow = only;
            Cast(torso);
            Cast(head);
            lookParts.ForEach(Cast);
        }

        void Cast(Renderer part) => part.shadowCastingMode = onlyShadow ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;

        /// <summary>The next <see cref="Wear"/> dresses it again, whatever it wears.</summary>
        public void Undress() => dressedAs = null;

        /// <summary>Puts the look on, unless it wears that already.</summary>
        public void Wear(DMLook look)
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
                lookParts.ForEach(Cast);
            }
        }
    }
}
