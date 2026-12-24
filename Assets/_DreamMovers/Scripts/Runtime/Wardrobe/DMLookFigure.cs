using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>A doll that only stands and shows clothes (dressing room, main menu): no physics, nobody plays it.</summary>
    public class DMLookFigure
    {
        /// <summary>How far it turns to either side, to show the sides of the clothes and the hat.</summary>
        const float Sway = 60f;

        readonly Transform root;
        readonly MeshRenderer torso;
        readonly MeshRenderer head;
        readonly List<Renderer> parts = new List<Renderer>();
        DMLook? dressedAs;

        public DMLookFigure(Transform spot)
        {
            root = new GameObject("Figure").transform;
            root.SetParent(spot, false);
            // The same body as a doll standing (DMDoll.FitBody).
            torso = DMShapes.AddPart(root, "Torso", DMShape.Cylinder, new Vector3(0f, 0.4f, 0f), new Vector3(0.5f, 0.8f, 0.5f), Color.white);
            head = DMShapes.AddPart(root, "Head", DMShape.Sphere, new Vector3(0f, 1f, 0f), Vector3.one * 0.45f, Color.white);
        }

        public void SetOn(bool on) => root.gameObject.SetActive(on);

        /// <summary>True when it changed clothes.</summary>
        public bool Dress(DMLook look)
        {
            if (dressedAs.HasValue && dressedAs.Value.Equals(look))
            {
                return false;
            }
            dressedAs = look;
            DMWardrobeData.Current.Dress(look, torso, head, parts);
            return true;
        }

        /// <summary>Nobody in particular: a bare shape in one color.</summary>
        public void Shade(Color color)
        {
            if (dressedAs.HasValue)
            {
                dressedAs = null;
                foreach (Renderer part in parts)
                {
                    Object.Destroy(part.gameObject);
                }
                parts.Clear();
            }
            DMShapes.Tint(torso, color, 1f);
            DMShapes.Tint(head, color, 1f);
        }

        /// <summary>Only this, hanging in the air where the doll would wear it, for its picture. What there is to see of it.</summary>
        public Bounds ShowOnly(DMCosmetic cosmetic, DMWardrobeData.ColorSet colors)
        {
            torso.enabled = false;
            head.enabled = false;
            DMWardrobeData.Add(cosmetic.shapes, colors, torso, head, parts);
            Bounds bounds = parts.Count > 0 ? parts[0].bounds : new Bounds(root.position, Vector3.one);
            foreach (Renderer part in parts)
            {
                bounds.Encapsulate(part.bounds);
            }
            return bounds;
        }

        /// <summary>On its side with the face towards the camera, in the middle of its place.</summary>
        public void LieDown()
        {
            root.localRotation = Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(0f, 180f, 0f);
            root.localPosition = new Vector3(0.6f, 0.25f, 0f);
        }

        /// <summary>All the way around, to see the back too; 0 is towards the camera.</summary>
        public void Spin(float yaw) => root.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);

        /// <summary>Facing against the spot's forward (the camera is there), swaying to either side.</summary>
        public void Turn(float yaw)
        {
            root.localRotation = Quaternion.Euler(0f, 180f + Mathf.Sin(yaw * Mathf.Deg2Rad) * Sway, 0f);
        }
    }
}
