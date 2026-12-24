using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Where on a doll monsters look and grab: the parts of its body that are out in the open.</summary>
    public class DMDollSilhouette
    {
        // Head, chest, four around the hips, two feet. x: right, y: share of the height, z: forward (both in radii).
        static readonly Vector3[] PartOffsets =
        {
            new Vector3(0f, 0.82f, 0f), new Vector3(0f, 0.62f, 0f),
            new Vector3(0f, 0.45f, 0.75f), new Vector3(0.75f, 0.45f, 0f), new Vector3(0f, 0.45f, -0.75f), new Vector3(-0.75f, 0.45f, 0f),
            new Vector3(0.45f, 0.12f, 0f), new Vector3(-0.45f, 0.12f, 0f),
        };
        static readonly float[] StandingWeights = { 0.2f, 0.24f, 0.1f, 0.1f, 0.1f, 0.1f, 0.08f, 0.08f };
        /// <summary>Crouched, the chest is what counts and a head peeking out over something hardly does: peeking is fair.</summary>
        static readonly float[] CrouchedWeights = { 0.06f, 0.34f, 0.11f, 0.11f, 0.11f, 0.11f, 0.08f, 0.08f };

        readonly DMBodyPoint[] parts = new DMBodyPoint[PartOffsets.Length];
        int partsFrame = -1;
        Vector3 partsAt;
        float partsYaw;
        bool partsCrouched;

        readonly DMDoll doll;

        public DMDollSilhouette(DMDoll doll) => this.doll = doll;

        /// <summary>
        /// Eight parts of the body for eyes to look for, worked out once a frame however many monsters look. A part with
        /// something static right above it is under cover: a doll fully under a desk shows nothing, even from far away
        /// where a line would pass below the tablecloth, and one sticking out shows what sticks out.
        /// </summary>
        public DMBodyPoint[] Parts()
        {
            Vector3 position = doll.transform.position;
            float yaw = doll.transform.eulerAngles.y;
            if (partsFrame == Time.frameCount && partsAt == position && partsYaw == yaw && partsCrouched == doll.IsCrouched)
            {
                return parts;
            }
            partsFrame = Time.frameCount;
            partsAt = position;
            partsYaw = yaw;
            partsCrouched = doll.IsCrouched;
            Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
            float[] weights = partsCrouched ? CrouchedWeights : StandingWeights;
            for (int i = 0; i < PartOffsets.Length; ++i)
            {
                Vector3 offset = PartOffsets[i];
                Vector3 point = position + facing * new Vector3(offset.x * DMDoll.Radius, offset.y * doll.Height, offset.z * DMDoll.Radius);
                // From at least the middle up: a desk above the head is above the feet too.
                Vector3 above = point;
                above.y = Mathf.Max(point.y, position.y + doll.Height * 0.5f) + 0.6f;
                parts[i] = new DMBodyPoint(point, weights[i], !DMPhysics.StaticLinecast(point, above, doll.transform));
            }
            return parts;
        }

        /// <summary>
        /// Points a monster can grab: the eyes, plus every point around the body (at its middle) that has
        /// nothing static within 60 cm above it. A doll fully under a desk gives only its eyes; one sticking out past
        /// the edge also gives the part that sticks out.
        /// </summary>
        public void GetExposedPoints(List<Vector3> points, bool includeEyes = true)
        {
            points.Clear();
            // The eyes count only when nothing is above them, like the body points: a crouched doll fully under a desk
            // has its eyes below the tablecloth, which a candle far away would otherwise see under the hem.
            Vector3 eye = doll.EyePosition;
            if (includeEyes && !DMPhysics.StaticLinecast(eye, eye + Vector3.up * 0.6f, doll.transform))
            {
                points.Add(eye);
            }
            Vector3 center = doll.Center;
            // Three quarters of the radius: a doll whose side pokes out a few centimeters still counts as under cover.
            float radius = DMDoll.Radius * 0.75f;
            for (int step = 0; step < 8; ++step)
            {
                Vector3 point = center + Quaternion.Euler(0f, step * 45f, 0f) * Vector3.forward * radius;
                if (!DMPhysics.StaticLinecast(point, point + Vector3.up * 0.6f, doll.transform))
                {
                    points.Add(point);
                }
            }
        }
    }
}
