using UnityEngine;

namespace DreamMovers
{
    /// <summary>The piece of the world a map screen shows now, and the way between the two. On the screen 0,0 is the middle and the edges are at half.</summary>
    public readonly struct DMMapWindow
    {
        readonly Vector2 center;
        readonly float meters;
        readonly Vector2 right;
        readonly Vector2 up;

        /// <summary>From above, so that this is how wide (m) it is.</summary>
        public float Meters => meters;
        /// <summary>How far (degrees) it is turned: this way is up.</summary>
        public float Turn { get; }

        DMMapWindow(Vector2 center, float meters, float turn)
        {
            this.center = center;
            this.meters = meters;
            Turn = turn;
            float angle = turn * Mathf.Deg2Rad;
            up = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            right = new Vector2(up.y, -up.x);
        }

        /// <param name="yaw">Which way whoever reads it looks (degrees).</param>
        public static DMMapWindow Of(Rect area, DMMapSettings settings, Vector3 me, float yaw)
        {
            float all = Mathf.Max(area.width, area.height);
            float turn = settings.turnsWithMe ? yaw : 0f;
            if (settings.viewMeters <= 0f || settings.viewMeters >= all)
            {
                return new DMMapWindow(area.center, all, turn);
            }
            var at = new Vector2(me.x, me.z);
            if (!settings.turnsWithMe)
            {
                // Never past the edge of the map: there is nothing to see.
                Vector2 slack = Vector2.Max(Vector2.zero, area.size - Vector2.one * settings.viewMeters) * 0.5f;
                at = Vector2.Max(area.center - slack, Vector2.Min(area.center + slack, at));
            }
            return new DMMapWindow(at, settings.viewMeters, turn);
        }

        public Vector2 ToScreen(Vector3 world)
        {
            Vector2 off = (new Vector2(world.x, world.z) - center) / meters;
            return new Vector2(Vector2.Dot(off, right), Vector2.Dot(off, up));
        }

        /// <summary>Of the world, x and z.</summary>
        public Vector2 ToWorld(Vector2 screen) => center + (right * screen.x + up * screen.y) * meters;

        public static bool IsOn(Vector2 screen, float inside = 0f) => Mathf.Max(Mathf.Abs(screen.x), Mathf.Abs(screen.y)) <= 0.5f - inside;
    }
}
