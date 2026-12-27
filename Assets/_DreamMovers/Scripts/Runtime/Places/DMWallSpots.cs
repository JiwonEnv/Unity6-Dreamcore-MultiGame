using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Where something can hang on the walls of a room of the finished map: not in doors, not behind furniture.</summary>
    public static class DMWallSpots
    {
        /// <summary>A wall stands this close (m) to the edge of the plan; further away there is a door.</summary>
        const float WallWithin = 0.5f;

        /// <summary>On the wall, facing into the room; evenly along each of the four.</summary>
        /// <param name="room">The middle of its floor.</param>
        /// <param name="size">Along the room's own x and z (m).</param>
        public static List<Pose> Find(Pose room, Vector3 size, int perWall, float height)
        {
            Physics.SyncTransforms();
            var spots = new List<Pose>();
            for (int side = 0; side < 4; side++)
            {
                Quaternion toWall = room.rotation * Quaternion.Euler(0f, side * 90f, 0f);
                bool alongX = side % 2 == 0;
                float half = (alongX ? size.z : size.x) * 0.5f;
                float width = alongX ? size.x : size.z;
                Vector3 way = toWall * Vector3.forward;
                for (int i = 0; i < perWall; i++)
                {
                    float beside = ((i + 0.5f) / perWall - 0.5f) * width;
                    Vector3 from = room.position + Vector3.up * height + toWall * Vector3.right * beside;
                    if (Physics.Raycast(from, way, out RaycastHit wall, half + WallWithin, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && wall.distance >= half - WallWithin && DMPhysics.IsStatic(wall.collider))
                    {
                        spots.Add(new Pose(wall.point, Quaternion.LookRotation(-way)));
                    }
                }
            }
            return spots;
        }
    }
}
