using ProcLevelGen;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Which room of the dream a point is in. Every machine knows by itself: it built the same map.</summary>
    public static class DMPlaces
    {
        /// <summary>The room's name in this player's language; null in a corridor, outside, or without a generated map.</summary>
        public static string NameAt(Vector3 point)
        {
            DMRoomNames names = DMGameState.Instance != null ? DMGameState.Instance.Settings.roomNames : null;
            PLGGenerator map = DMLevelSync.Map;
            if (names == null || map == null)
            {
                return null;
            }
            for (int i = 0; i < map.Layout.Modules.Count; i++)
            {
                PLGPlacedModule placed = map.Layout.Modules[i];
                if (!placed.Removed && IsIn(map.GetModulePose(i), map.Modules[placed.Def].Size, point))
                {
                    bool themed = placed.Theme >= 0 && placed.Theme < map.Themes.Count;
                    return names.Of(themed ? map.Themes[placed.Theme].Name : map.Modules[placed.Def].Name);
                }
            }
            return null;
        }

        /// <summary>Seen from above.</summary>
        static bool IsIn(Pose room, Vector2 planSize, Vector3 point)
        {
            Vector3 local = Quaternion.Inverse(room.rotation) * (point - room.position);
            Vector3 half = PLGSpace.ToUnity(planSize) * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.z) <= half.z;
        }
    }
}
