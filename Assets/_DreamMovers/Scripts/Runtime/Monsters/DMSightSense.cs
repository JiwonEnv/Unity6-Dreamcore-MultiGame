using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Eyes for anything: put it on an object and give it settings. It only answers "how well do I see this doll from here,
    /// looking that way"; remembering and deciding is done elsewhere (<see cref="DMPerception"/>, the brain). Eight parts of
    /// the body are looked for, each on its own ray, so a doll half behind a pillar is half as easy to make out. Walls,
    /// furniture and carried antiques block it; a doll in a wardrobe, in a safe zone or down is never seen. Monsters get
    /// theirs from their profile.
    /// </summary>
    [DisallowMultipleComponent]
    public class DMSightSense : MonoBehaviour
    {
        /// <summary>One look at one doll.</summary>
        public struct Glimpse
        {
            /// <summary>How fast it is noticed, 0 when it is not; 1 is an ordinary look at 3 m or so.</summary>
            public float Rate;
            /// <summary>Any part in view, even too little to notice (enough to keep after someone already chased).</summary>
            public bool AnyPart;
            /// <summary>0..1, how much of the body is in view.</summary>
            public float Visible;
            /// <summary>Along the floor (m).</summary>
            public float Distance;
        }

        [SerializeField] DMSightSettings settings;
        [Tooltip("눈 자리. 머리 뼈나 소켓을 넣으면 눈이 머리를 따라간다. 비우면 설정의 눈높이를 쓴다.")]
        [SerializeField] Transform eye;

        /// <summary>Rays cast since the game started (profiling and tests).</summary>
        public static long RaysCast { get; private set; }

        public DMSightSettings Settings { get => settings; set => settings = value; }
        public Transform Eye { get => eye; set => eye = value; }

        /// <summary>How far it sees now: less in a dream with fog.</summary>
        float Range => settings.range * DMWeather.Sight;
        /// <summary>As far as this looks to it: in fog everything seems further off.</summary>
        static float Seems(float distance) => distance / DMWeather.Sight;

        public Vector3 EyePosition(Vector3 look) => eye != null ? eye.position
            : transform.position + Vector3.up * settings.eyeHeight + look * settings.eyeForward;

        /// <summary>How fast it notices the doll, 0 unseen. look: flat.</summary>
        public float RateOf(DMDoll doll, Vector3 look, out float distance)
        {
            Glimpse glimpse = LookAt(doll, look);
            distance = glimpse.Distance;
            return glimpse.Rate;
        }

        public Glimpse LookAt(DMDoll doll, Vector3 look) => LookAt(doll, look, false, out _);

        /// <summary>explain: build the reason text (traces and tests only; it allocates).</summary>
        public Glimpse LookAt(DMDoll doll, Vector3 look, bool explain, out string why)
        {
            var glimpse = new Glimpse();
            why = null;
            if (doll == null || doll.IsDowned || doll.IsHiding || doll.IsSpared || DMSafeZone.Contains(doll.Center))
            {
                why = explain ? "no doll, down, in a wardrobe, spared or in a safe zone" : null;
                return glimpse;
            }
            Vector3 flat = doll.transform.position - transform.position;
            flat.y = 0f;
            glimpse.Distance = flat.magnitude;
            // Cheap first: a doll well beyond its sight needs no body parts or rays.
            if (glimpse.Distance > Range + 0.5f)
            {
                why = explain ? $"out of range {glimpse.Distance:0.0}" : null;
                return glimpse;
            }
            Vector3 from = EyePosition(look);
            float bestEdge = 0f;
            string blocker = null;
            int inView = 0;
            foreach (DMBodyPoint part in doll.BodyParts())
            {
                if (!part.InOpen || !IsInShape(part.Position, from, look, out float edge))
                {
                    continue;
                }
                inView++;
                RaysCast++;
                bool blocked = DMPhysics.Linecast(from, part.Position, transform, doll.transform, out RaycastHit hit);
                if (DMPerception.ShowSenses)
                {
                    Debug.DrawLine(from, blocked ? hit.point : part.Position, blocked ? Color.gray : Color.green, 0.1f);
                }
                if (blocked)
                {
                    blocker = explain ? hit.collider.name : null;
                    continue;
                }
                glimpse.Visible += part.Weight;
                bestEdge = Mathf.Max(bestEdge, settings.edgeRate.Evaluate(edge));
            }
            // The parts add up to 1 only nearly.
            glimpse.Visible = Mathf.Clamp01(glimpse.Visible);
            glimpse.AnyPart = glimpse.Visible > 0f;
            if (glimpse.AnyPart && (!settings.partialBody || glimpse.Visible >= settings.minVisible))
            {
                glimpse.Rate = settings.Rate(Seems(glimpse.Distance), bestEdge, glimpse.Visible);
            }
            if (explain)
            {
                why = glimpse.AnyPart
                    ? $"visible {glimpse.Visible:P0}, rate {glimpse.Rate:0.00} at {glimpse.Distance:0.0} m"
                    : blocker != null ? $"blocked by {blocker} ({inView} parts in view)" : "outside its view or under cover";
            }
            return glimpse;
        }

        /// <summary>A thing lying there is in its view and nothing stands in between.</summary>
        public bool SeesThing(Vector3 at, Transform thing, float within, Vector3 look)
        {
            Vector3 flat = at - transform.position;
            flat.y = 0f;
            if (flat.magnitude > within)
            {
                return false;
            }
            Vector3 from = EyePosition(look);
            if (!IsInShape(at, from, look, out _))
            {
                return false;
            }
            RaysCast++;
            return !DMPhysics.Linecast(from, at, transform, thing, out _);
        }

        /// <summary>
        /// How fast it would notice an ordinary doll at this place, 0 when that is out of its view or behind the house. Dolls
        /// and things in the way do not count: they must not tell where someone is.
        /// </summary>
        public float RateAt(Vector3 at, Vector3 look)
        {
            Vector3 from = EyePosition(look);
            if (!IsInShape(at, from, look, out float edge))
            {
                return 0f;
            }
            RaysCast++;
            if (DMPhysics.StaticLinecast(from, at, transform))
            {
                return 0f;
            }
            Vector3 flat = at - transform.position;
            flat.y = 0f;
            return settings.Rate(Seems(flat.magnitude), settings.edgeRate.Evaluate(edge), 1f);
        }

        /// <summary>edge: 0 straight ahead, 1 at the very edge of the shape at that distance.</summary>
        bool IsInShape(Vector3 point, Vector3 from, Vector3 look, out float edge)
        {
            edge = 0f;
            Vector3 fromFeet = point - transform.position;
            fromFeet.y = 0f;
            float distance = fromFeet.magnitude;
            if (distance > Range)
            {
                return false;
            }
            if (distance > settings.closeRange)
            {
                Vector3 fromEye = point - from;
                float pitch = Mathf.Atan2(fromEye.y, new Vector2(fromEye.x, fromEye.z).magnitude) * Mathf.Rad2Deg;
                if (pitch < -settings.lookDown || pitch > settings.lookUp)
                {
                    return false;
                }
            }
            if (distance < 0.05f)
            {
                return true;
            }
            return settings.IsWithin(Seems(distance), Vector3.Angle(fromFeet, look), out edge);
        }

        /// <summary>Outline of the shape on the floor, from where it looks.</summary>
        void Outline(Vector3 look, System.Action<Vector3, Vector3> line)
        {
            Vector3 center = transform.position + Vector3.up * 0.05f;
            const int Steps = 24;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 previous = center;
                for (int i = 1; i <= Steps; i++)
                {
                    float distance = Range * i / Steps;
                    Vector3 edge = center + Quaternion.Euler(0f, side * settings.halfAngle.Evaluate(Seems(distance)), 0f) * look * distance;
                    line(previous, edge);
                    previous = edge;
                }
                line(previous, center + look * Range);
            }
        }

        /// <summary>-dmshowsenses: the shape, and the meter as a bar over its head, for this long.</summary>
        public void Draw(Vector3 look, float meter, float seconds)
        {
            Color color = Color.Lerp(Color.yellow, Color.red, meter);
            Outline(look, (a, b) => Debug.DrawLine(a, b, color, seconds));
            Vector3 foot = EyePosition(look) + Vector3.up * 0.6f;
            Debug.DrawLine(foot, foot + Vector3.up, Color.gray, seconds);
            Debug.DrawLine(foot, foot + Vector3.up * meter, color, seconds);
        }

        void OnDrawGizmosSelected()
        {
            if (settings == null)
            {
                return;
            }
            var monster = GetComponent<DMMonster>();
            Gizmos.color = new Color(1f, 0.85f, 0.2f);
            Outline(monster != null ? monster.LookDirection : transform.forward, Gizmos.DrawLine);
        }
    }
}
