using System.Collections.Generic;
using ProcLevelGen;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The house the generator builds anew for every dream. The only one that knows how the generator calls things.</summary>
    [RequireComponent(typeof(PLGGenerator), typeof(DMLevelSync))]
    public class DMGroundFromGenerator : DMDreamGround
    {
        /// <summary>The butler starts in the chapel (GDD 6.3), or the deepest room if this layout has none.</summary>
        const string ButlerRoom = "Chapel";

        PLGGenerator generator;

        public PLGGenerator Generator => generator != null ? generator : generator = GetComponent<PLGGenerator>();

        public override int Seed => Generator.Seed;
        public override bool IsStanding => Generator.IsGenerated;
        public override PLGRandomStream ContentDice() => Generator.MakeContentStream();
        public override bool IsNavigationReady(out string why) => Generator.IsNavigationReady(out why);

        /// <summary>Not before the generator is built on this machine.</summary>
        public override string RoomAt(Vector3 point) => IsStanding ? DMPlaces.KeyOf(Generator, DMPlaces.IndexAt(Generator, point)) : null;

        public override void Build(int? seed)
        {
            Generator.IsAuthority = true;
            if (seed.HasValue)
            {
                Generator.FixSeed(seed.Value);
            }
            Generator.Generated -= OnGenerated;
            Generator.Generated += OnGenerated;
            // Its Start runs now: it picks the seed (or -plgseed) and builds.
            Generator.enabled = true;
        }

        void OnDestroy()
        {
            if (generator != null)
            {
                generator.Generated -= OnGenerated;
            }
        }

        void OnGenerated(PLGGenerator built, bool succeeded)
        {
            if (!DMRoomFlow.IsRoomOpen)
            {
                return;
            }
            GetComponent<DMLevelSync>().MarkServerBuilt(succeeded);
            Stands(succeeded);
        }

        public override List<DMSpot> SpotsFor(DMSpotKind kind)
        {
            // The generator's own words for them are the names of ours.
            List<PLGSpawnSlot> slots = Generator.GetSpawnSlots(kind.ToString());
            return slots.ConvertAll(slot => new DMSpot { Pose = slot.Pose, Room = DMPlaces.KeyOf(Generator, slot.Module) });
        }

        /// <summary>A loop through every general room and the hub, and the attic if it is told to, from the chapel on.</summary>
        public override List<Vector3> ButlerRound(bool toAttic)
        {
            PLGLayout layout = Generator.Layout;
            bool IsChapel(int module) => module != PLG.IndexNone && DMPlaces.KeyOf(Generator, module) == ButlerRoom;

            var rooms = new List<int>();
            int first = PLG.IndexNone;
            for (int i = 0; i < layout.Modules.Count; ++i)
            {
                PLGPlacedModule placed = layout.Modules[i];
                if (placed.Removed)
                {
                    continue;
                }
                PLGRole role = Generator.Modules[placed.Def].Role;
                if (role == PLGRole.Room || role == PLGRole.Hub || (toAttic && role == PLGRole.End))
                {
                    rooms.Add(i);
                }
                if (role == PLGRole.Room)
                {
                    bool deeper = first == PLG.IndexNone || placed.Depth > layout.Modules[first].Depth;
                    if (IsChapel(i) || (!IsChapel(first) && deeper))
                    {
                        first = i;
                    }
                }
            }
            var round = new List<Vector3>();
            for (int k = 0; first != PLG.IndexNone && k < rooms.Count; ++k)
            {
                round.Add(Generator.GetModulePose(rooms[(rooms.IndexOf(first) + k) % rooms.Count]).position);
            }
            return round;
        }
    }
}
