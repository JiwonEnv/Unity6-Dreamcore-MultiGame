using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Eyes for anything: put it on an object and give it settings. It only answers "how well do I see this doll from here,
    /// looking that way"; remembering and deciding is done elsewhere (<see cref="DMPerception"/>, the brain). Walls,
    /// furniture and carried antiques block it; a doll in a wardrobe, in a safe zone or down is never seen. Monsters get
    /// theirs from their profile.
    /// </summary>
    [DisallowMultipleComponent]
    public class DMSightSense : MonoBehaviour
    {
        [SerializeField] DMSightSettings settings;

        readonly List<Vector3> points = new List<Vector3>();

        public DMSightSettings Settings { get => settings; set => settings = value; }

        public Vector3 EyePosition(Vector3 look) => transform.position + Vector3.up * settings.eyeHeight + look * settings.eyeForward;

        /// <summary>How fast it notices the doll: the rate of the strongest layer an exposed point of it is in, 0 unseen. look: flat.</summary>
        public float RateOf(DMDoll doll, Vector3 look, out float distance) => RateOf(doll, look, out distance, out _, false);

        /// <summary>explain: build the reason text (traces and tests only; it allocates).</summary>
        public float RateOf(DMDoll doll, Vector3 look, out float distance, out string why, bool explain)
        {
            distance = 0f;
            why = null;
            if (doll == null || doll.IsDowned || doll.IsHiding || DMSafeZone.Contains(doll.Center))
            {
                why = explain ? "no doll, down, in a wardrobe or in a safe zone" : null;
                return 0f;
            }
            Vector3 eye = EyePosition(look);
            float reach = settings.Reach;
            // Cheap first: a doll well beyond its sight needs no body points or rays.
            if ((doll.Center - eye).sqrMagnitude > (reach + 1f) * (reach + 1f))
            {
                why = explain ? $"out of range {(doll.Center - eye).magnitude:0.0}" : null;
                return 0f;
            }
            // The eyes, and any part of the body that is not under something (a doll half under a desk shows the other half).
            doll.GetExposedPoints(points);
            string last = string.Empty;
            DMSightSettings.Layer how = null;
            float best = 0f;
            foreach (Vector3 point in points)
            {
                float rate = RateAt(point, eye, look, doll.IsCrouched, out DMSightSettings.Layer layer);
                if (rate <= best)
                {
                    if (explain && rate == 0f)
                    {
                        last = $"outside its view ({point - eye} from its eyes)";
                    }
                    continue;
                }
                if (DMPhysics.Linecast(eye, point, transform, out RaycastHit hit) && !hit.collider.transform.IsChildOf(doll.transform))
                {
                    if (explain)
                    {
                        last = $"blocked by {hit.collider.name} at {hit.point}";
                    }
                    continue;
                }
                best = rate;
                distance = Vector3.Distance(eye, point);
                how = layer;
                if (best >= 1f)
                {
                    break;
                }
            }
            if (explain)
            {
                why = best > 0f
                    ? $"visible ({how.name}, rate {best:0.00}): eyes {eye}, {distance:0.0} m ({points.Count} points exposed)"
                    : points.Count == 0 ? "fully under cover (no exposed point)" : $"{last} ({points.Count} points exposed)";
            }
            return best;
        }

        /// <summary>The strongest layer this point is in; whether something stands in between is not looked at.</summary>
        float RateAt(Vector3 point, Vector3 eye, Vector3 look, bool crouched, out DMSightSettings.Layer strongest)
        {
            strongest = null;
            float best = 0f;
            Vector3 fromEye = point - eye;
            float distance = fromEye.magnitude;
            Vector3 flat = new Vector3(fromEye.x, 0f, fromEye.z);
            float pitch = Mathf.Atan2(fromEye.y, flat.magnitude) * Mathf.Rad2Deg;
            bool inPitch = pitch >= -settings.lookDown && pitch <= settings.lookUp;
            Vector3 fromFeet = point - transform.position;
            fromFeet.y = 0f;
            foreach (DMSightSettings.Layer layer in settings.layers)
            {
                float rate = crouched ? layer.crouchedRate : layer.rate;
                bool inside = layer.fromFeet
                    ? fromFeet.magnitude <= layer.range && IsWithin(fromFeet, look, layer.halfAngle)
                    : inPitch && distance <= layer.range && IsWithin(flat, look, layer.halfAngle);
                if (inside && rate > best)
                {
                    best = rate;
                    strongest = layer;
                }
            }
            return best;
        }

        /// <summary>Right above or below counts as straight ahead.</summary>
        static bool IsWithin(Vector3 flat, Vector3 look, float halfAngle) => flat.sqrMagnitude < 0.0001f || Vector3.Angle(flat, look) <= halfAngle;

        /// <summary>Selected in the editor: every layer as a fan on the floor, from where it looks.</summary>
        void OnDrawGizmosSelected()
        {
            if (settings == null)
            {
                return;
            }
            var monster = GetComponent<DMMonster>();
            Vector3 look = monster != null ? monster.LookDirection : transform.forward;
            Vector3 center = transform.position + Vector3.up * 0.05f;
            foreach (DMSightSettings.Layer layer in settings.layers)
            {
                Gizmos.color = Color.Lerp(new Color(0.3f, 0.6f, 1f), new Color(1f, 0.85f, 0.2f), layer.rate);
                Vector3 previous = center;
                const int Steps = 24;
                for (int i = 0; i <= Steps; i++)
                {
                    Vector3 edge = center + Quaternion.Euler(0f, Mathf.Lerp(-layer.halfAngle, layer.halfAngle, i / (float)Steps), 0f) * look * layer.range;
                    Gizmos.DrawLine(previous, edge);
                    previous = edge;
                }
                Gizmos.DrawLine(previous, center);
            }
        }
    }
}
