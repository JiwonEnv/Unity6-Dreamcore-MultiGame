using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers.Sandbox
{
    /// <summary>A room seen from above with boxes in it, to walk in without a scene.</summary>
    public class MimicRoom
    {
        readonly List<Rect> boxes = new List<Rect>();
        readonly Rect walls;

        public MimicRoom(float size, int furniture, System.Random random)
        {
            walls = new Rect(0f, 0f, size, size);
            for (int i = 0; i < furniture; i++)
            {
                var box = new Vector2(0.6f + (float)random.NextDouble() * 1.8f, 0.6f + (float)random.NextDouble() * 1.8f);
                boxes.Add(new Rect((float)random.NextDouble() * (size - box.x), (float)random.NextDouble() * (size - box.y), box.x, box.y));
            }
        }

        public Vector2 FreePlace(System.Random random)
        {
            Vector2 at;
            do
            {
                at = new Vector2((float)random.NextDouble() * walls.width, (float)random.NextDouble() * walls.height);
            }
            while (!IsFree(at, 0.4f));
            return at;
        }

        public bool IsFree(Vector2 at, float radius)
        {
            if (at.x < radius || at.y < radius || at.x > walls.width - radius || at.y > walls.height - radius)
            {
                return false;
            }
            foreach (Rect box in boxes)
            {
                if (at.x > box.xMin - radius && at.x < box.xMax + radius && at.y > box.yMin - radius && at.y < box.yMax + radius)
                {
                    return false;
                }
            }
            return true;
        }

        public static Vector2 Direction(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));

        public float Distance(Vector2 from, float yaw)
        {
            Vector2 along = Direction(yaw);
            float nearest = Math.Min(Along(from.x, along.x, walls.width), Along(from.y, along.y, walls.height));
            foreach (Rect box in boxes)
            {
                float enter = 0f;
                float leave = nearest;
                if (Clip(from.x, along.x, box.xMin, box.xMax, ref enter, ref leave) && Clip(from.y, along.y, box.yMin, box.yMax, ref enter, ref leave))
                {
                    nearest = enter;
                }
            }
            return nearest;
        }

        static float Along(float at, float speed, float size) => speed > 1e-5f ? (size - at) / speed : speed < -1e-5f ? -at / speed : float.MaxValue;

        static bool Clip(float at, float speed, float low, float high, ref float enter, ref float leave)
        {
            if (Mathf.Abs(speed) < 1e-5f)
            {
                return at > low && at < high;
            }
            float a = (low - at) / speed;
            float b = (high - at) / speed;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            leave = Mathf.Min(leave, Mathf.Max(a, b));
            return enter < leave;
        }
    }
}
