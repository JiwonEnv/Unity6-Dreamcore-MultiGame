using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Where a monster can be hit: upright lines through its body ("cores"), each as thick as its radius. One for a monster
    /// that stands, three for one as long as the horse, whose collider only covers its middle.
    /// </summary>
    public static class DMWeaponAim
    {
        public static bool CanBeHit(DMMonster monster) => monster != null && monster.IsSpawned && monster.Health != null && !monster.Health.IsDefeated;

        static int CoreCount(DMMonster monster) => monster.HalfLength > 0f ? 3 : 1;

        /// <summary>The line inside the body that everything within its radius touches.</summary>
        static void Core(DMMonster monster, int index, out Vector3 bottom, out Vector3 top)
        {
            float along = index == 0 ? 0f : index == 1 ? monster.HalfLength : -monster.HalfLength;
            float margin = Mathf.Min(monster.Radius, monster.Height * 0.5f);
            Vector3 feet = monster.transform.position + monster.transform.forward * along;
            bottom = feet + Vector3.up * margin;
            top = feet + Vector3.up * (monster.Height - margin);
        }

        /// <summary>
        /// Something this thick moved (or lies) from a to b: did it touch the monster? Point is on the body, axis the nearest
        /// point of the line inside it, along how far toward b that was (0..1).
        /// </summary>
        public static bool Touches(DMMonster monster, Vector3 a, Vector3 b, float thickness, out Vector3 point, out Vector3 axis, out float along)
        {
            point = axis = default;
            along = 1f;
            float nearest = float.MaxValue;
            for (int i = 0; i < CoreCount(monster); i++)
            {
                Core(monster, i, out Vector3 bottom, out Vector3 top);
                Nearest(a, b, bottom, top, out float part, out Vector3 onPath, out Vector3 inBody);
                float distance = Vector3.Distance(onPath, inBody);
                if (distance <= monster.Radius + thickness && distance < nearest)
                {
                    nearest = distance;
                    along = part;
                    axis = inBody;
                    point = inBody + (onPath - inBody).normalized * Mathf.Min(distance, monster.Radius);
                }
            }
            return nearest < float.MaxValue;
        }

        /// <summary>The nearest points of two lines from a to b and from c to d.</summary>
        static void Nearest(Vector3 a, Vector3 b, Vector3 c, Vector3 d, out float s, out Vector3 onFirst, out Vector3 onSecond)
        {
            const float Tiny = 1e-6f;
            Vector3 u = b - a;
            Vector3 v = d - c;
            Vector3 w = a - c;
            float uu = Mathf.Max(u.sqrMagnitude, Tiny);
            float vv = Mathf.Max(v.sqrMagnitude, Tiny);
            float uv = Vector3.Dot(u, v);
            float uw = Vector3.Dot(u, w);
            float vw = Vector3.Dot(v, w);
            float across = uu * vv - uv * uv;
            s = across > Tiny ? Mathf.Clamp01((uv * vw - uw * vv) / across) : 0f;
            float t = Mathf.Clamp01((uv * s + vw) / vv);
            s = Mathf.Clamp01((uv * t - uw) / uu);
            onFirst = a + u * s;
            onSecond = c + v * t;
        }
    }
}
