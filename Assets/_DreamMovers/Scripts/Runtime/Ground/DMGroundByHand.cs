using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace DreamMovers
{
    /// <summary>
    /// A place built by hand: rooms, a garden, open country. Its spots are the <see cref="DMSpotMarker"/>s under it, its rooms the
    /// <see cref="DMRoomArea"/>s; the navmesh is baked in the editor. Every machine has it from the scene, only what lies on
    /// it is drawn by lot.
    /// </summary>
    [RequireComponent(typeof(NavMeshSurface))]
    public class DMGroundByHand : DMDreamGround
    {
        /// <summary>A spot counts as reachable with navmesh this near (m).</summary>
        const float NavReach = 1.5f;

        DMRoomArea[] rooms;
        int seed;
        bool standing;
        /// <summary>Client: the build it told the host about.</summary>
        int reported = -1;

        public override int Seed => seed;
        public override bool IsStanding => standing;

        public override void Build(int? wanted)
        {
            seed = wanted ?? Random.Range(1, int.MaxValue);
            standing = true;
            Stands(true);
        }

        public override List<DMSpot> SpotsFor(DMSpotKind kind)
        {
            var spots = new List<DMSpot>();
            foreach (DMSpotMarker marker in GetComponentsInChildren<DMSpotMarker>())
            {
                if (marker.Kind == kind)
                {
                    Vector3 at = marker.transform.position;
                    spots.Add(new DMSpot { Pose = new Pose(at, marker.transform.rotation), Room = RoomAt(at) });
                }
            }
            return spots;
        }

        public override List<Vector3> ButlerRound(bool toAttic) => SpotsFor(DMSpotKind.Patrol).ConvertAll(spot => spot.Pose.position);

        public override string RoomAt(Vector3 point)
        {
            rooms ??= GetComponentsInChildren<DMRoomArea>();
            foreach (DMRoomArea area in rooms)
            {
                if (area.Contains(point))
                {
                    return area.Room;
                }
            }
            return null;
        }

        public override bool IsNavigationReady(out string why)
        {
            foreach (DMSpotKind kind in new[] { DMSpotKind.Guard, DMSpotKind.Patrol })
            {
                foreach (DMSpot spot in SpotsFor(kind))
                {
                    if (!NavMesh.SamplePosition(spot.Pose.position, out _, NavReach, NavMesh.AllAreas))
                    {
                        why = $"no navmesh near the {kind} spot at {spot.Pose.position}; bake it again";
                        return false;
                    }
                }
            }
            why = string.Empty;
            return true;
        }

        void Update()
        {
            DMGameState state = DMGameState.Instance;
            DMConnectionWatch watch = DMConnectionWatch.Instance;
            if (state == null || watch == null || !watch.IsSpawned || watch.IsServer || state.LevelSeed == 0 || state.LevelBuild == reported)
            {
                return;
            }
            // It came with the scene: the host need not wait for this machine.
            reported = state.LevelBuild;
            standing = true;
            watch.ReportMapBuilt(reported);
        }
    }
}
