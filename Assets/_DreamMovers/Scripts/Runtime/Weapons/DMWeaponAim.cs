using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Where a monster can be hit: upright lines through its body ("cores"), each as thick as its radius. One for a monster
    /// that stands, three for one as long as the horse.
    /// </summary>
    public static class DMWeaponAim
    {
        public static bool CanBeHit(DMMonster monster) => monster != null && monster.IsSpawned && monster.Health != null && !monster.Health.IsDefeated;

        public static int CoreCount(DMMonster monster) => monster.HalfLength > 0f ? 3 : 1;

        static void Core(DMMonster monster, int index, out Vector3 bottom, out float height)
        {
            float along = index == 0 ? 0f : index == 1 ? monster.HalfLength : -monster.HalfLength;
            bottom = monster.transform.position + monster.transform.forward * along;
            height = monster.Height;
        }

        /// <summary>The point of the core at the height of this one, or its nearer end.</summary>
        public static Vector3 NearestInCore(DMMonster monster, int index, Vector3 to)
        {
            Core(monster, index, out Vector3 bottom, out float height);
            float margin = Mathf.Min(monster.Radius, height * 0.5f);
            return new Vector3(bottom.x, Mathf.Clamp(to.y, bottom.y + margin, bottom.y + height - margin), bottom.z);
        }

        /// <summary>How far a straight shot passes from the core, and how far along the shot that is.</summary>
        public static float MissDistance(DMMonster monster, int index, Vector3 from, Vector3 aim, float length, out float along)
        {
            Core(monster, index, out Vector3 bottom, out _);
            var flatAim = new Vector2(aim.x, aim.z);
            var flatTo = new Vector2(bottom.x - from.x, bottom.z - from.z);
            along = Mathf.Clamp(Vector2.Dot(flatTo, flatAim) / Mathf.Max(flatAim.sqrMagnitude, 0.0001f), 0f, length);
            Vector3 point = from + aim * along;
            return Vector3.Distance(point, NearestInCore(monster, index, point));
        }
    }
}
