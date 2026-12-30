using ProcLevelGen;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Which room of the dream a point is in. Every machine knows by itself: it built the same map.</summary>
    public static class DMPlaces
    {
        static DMRoomNames Names => DMGameState.Instance != null ? DMGameState.Instance.Settings.roomNames : null;

        /// <summary>The room's name in this player's language; null in a corridor, outside, or without a generated map.</summary>
        public static string NameAt(Vector3 point) => Names != null ? Names.Of(RoomAt(point)) : null;

        /// <summary>What is special about that room, or null.</summary>
        public static string NoteAt(Vector3 point) => Names != null ? Names.NoteOf(RoomAt(point)) : null;

        /// <summary>How much further bumping into things carries there (1: as anywhere).</summary>
        public static float BumpNoiseAt(Vector3 point) => Names != null ? Names.BumpNoiseOf(RoomAt(point)) : 1f;

        /// <summary>The middle of the floor of the first room the generator calls this.</summary>
        public static bool TryFindRoom(PLGGenerator map, string room, out Pose middle) => TryFindRoom(map, room, out middle, out _);

        /// <param name="size">Along the room's own x and z (m).</param>
        public static bool TryFindRoom(PLGGenerator map, string room, out Pose middle, out Vector3 size)
        {
            for (int i = 0; i < map.Layout.Modules.Count; i++)
            {
                if (!map.Layout.Modules[i].Removed && KeyOf(map, map.Layout.Modules[i]) == room)
                {
                    middle = map.GetModulePose(i);
                    size = Size(map.Modules[map.Layout.Modules[i].Def].Size);
                    return true;
                }
            }
            middle = default;
            size = default;
            return false;
        }

        /// <summary>What the generator calls the room at this point, or null outside.</summary>
        static string RoomAt(Vector3 point)
        {
            PLGGenerator map = DMLevelSync.Map;
            return map != null ? KeyOf(map, IndexAt(map, point)) : null;
        }

        /// <summary>The number in the layout of the room at this point, or -1 outside.</summary>
        public static int IndexAt(PLGGenerator map, Vector3 point)
        {
            for (int i = 0; i < map.Layout.Modules.Count; i++)
            {
                PLGPlacedModule placed = map.Layout.Modules[i];
                if (!placed.Removed && IsIn(map.GetModulePose(i), Size(map.Modules[placed.Def].Size), point))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>What the generator calls this room (its number in the layout).</summary>
        public static string KeyOf(PLGGenerator map, int module) =>
            module >= 0 && module < map.Layout.Modules.Count ? KeyOf(map, map.Layout.Modules[module]) : null;

        static string KeyOf(PLGGenerator map, PLGPlacedModule placed)
        {
            bool themed = placed.Theme >= 0 && placed.Theme < map.Themes.Count;
            return themed ? map.Themes[placed.Theme].Name : map.Modules[placed.Def].Name;
        }

        /// <summary>Seen from above.</summary>
        /// <param name="size">Along the room's own x and z (m).</param>
        public static bool IsIn(Pose room, Vector3 size, Vector3 point)
        {
            Vector3 local = Quaternion.Inverse(room.rotation) * (point - room.position);
            Vector3 half = size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.z) <= half.z;
        }

        /// <summary>Of the room with this number in the layout: along its own x and z (m).</summary>
        public static Vector3 SizeOf(PLGGenerator map, int module) => Size(map.Modules[map.Layout.Modules[module].Def].Size);

        static Vector3 Size(Vector2 planSize)
        {
            Vector3 size = PLGSpace.ToUnity(planSize);
            return new Vector3(Mathf.Abs(size.x), 0f, Mathf.Abs(size.z));
        }
    }
}
