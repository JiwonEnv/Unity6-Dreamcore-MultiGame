using UnityEngine;

namespace DreamMovers
{
    /// <summary>Which slot of a wheel the mouse or a stick has been pushed toward. Slot 0 is at the top, then clockwise.</summary>
    public class DMWheelPick
    {
        /// <summary>Pushed further than this (mouse px) it counts as far: a small push the other way then changes the slot at once.</summary>
        const float Farthest = 90f;
        const float Dead = 25f;

        Vector2 at;

        public void Reset() => at = Vector2.zero;

        /// <param name="moved">Mouse px, up is positive.</param>
        public void Push(Vector2 moved) => at = Vector2.ClampMagnitude(at + moved, Farthest);

        /// <summary>A stick points straight at one. Let go, the last one stays: the thumb on the other button comes off a little later.</summary>
        /// <param name="stick">-1..1, up is positive.</param>
        public void Point(Vector2 stick)
        {
            const float pushed = 0.6f;
            if (stick.magnitude > pushed)
            {
                at = stick.normalized * Farthest;
            }
        }

        /// <summary>The slot of count it points to, or -1 in the middle.</summary>
        public int Slot(int count)
        {
            if (count <= 0 || at.magnitude < Dead)
            {
                return -1;
            }
            float angle = Mathf.Repeat(Mathf.Atan2(at.x, at.y) * Mathf.Rad2Deg, 360f);
            return Mathf.RoundToInt(angle / (360f / count)) % count;
        }
    }
}
