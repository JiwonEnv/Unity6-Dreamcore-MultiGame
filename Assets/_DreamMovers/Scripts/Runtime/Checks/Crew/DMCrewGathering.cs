using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ProcLevelGen;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Waiting room, workshop, dream; then everyone walks about with the monsters awake.</summary>
    public class DMCrewGathering : DMCrewPart
    {
        public DMCrewGathering(DMCrewTest test) : base(test)
        {
        }

        const float WalkSeconds = 40f;

        /// <summary>Waiting room, workshop, dream: everyone sees everyone in each.</summary>
        public IEnumerator Gather(bool host)
        {
            yield return Expect(() => DMRoomFlow.InWaitingRoom && DMDoll.Local != null && DMDoll.All.Count == Crew && State.Players.Count == Crew, 90f, "everyone_in_waiting_room",
                () => $"{DMDoll.All.Count} dolls, {(State != null ? State.Players.Count : 0)} players");
            int me = (int)Net.LocalClientId;
            DMMyLook.Wear(new DMLook(me % DMWardrobeData.Current.costumes.Count, (me + 1) % DMWardrobeData.Current.colors.Count, me % DMWardrobeData.Current.hats.Count));
            if (!host)
            {
                // Something for the host to look at: up and down with the view, a few steps to and fro.
                DMDoll.Local.ScriptedInput = new DMDollInput();
                Test.StartCoroutine(Fidget());
            }
            if (host)
            {
                yield return Expect(() => DMWaitingRoom.Instance.CanStart, 20f, "host_can_start");
                yield return new WaitForSeconds(2f);
                yield return Shoot("01_waiting_room");
                if (DMArgs.TryGet("dmnetshots=", out string folder))
                {
                    yield return DMFrameRecorder.Record(System.IO.Path.Combine(folder, "friends_move"), 2f);
                }
                yield return LineUp();
                Check(DMRoomFlow.EnterWorkshop(), "host_opens_workshop");
            }
            yield return Expect(() => InOpenWorkshop && DMDoll.All.Count == Crew, 60f, "everyone_in_workshop", () => $"{DMDoll.All.Count} dolls");
            if (!host)
            {
                DMQuestWishes.Instance.ToggleRpc(DMWorkshop.Instance.Offers[(int)Net.LocalClientId % DMWorkshop.Instance.Offers.Count]);
            }
            if (host)
            {
                yield return Expect(() => DMWaitingRoom.Instance.CanStart, 20f, "host_can_depart");
                yield return Expect(() => DMQuestWishes.Instance.Count == Crew - 1, 10f, "sees_what_the_friends_wish", () => $"{DMQuestWishes.Instance.Count} wishes");
                yield return new WaitForSeconds(2f);
                yield return Shoot("02_workshop");
                DMStationScreens.Instance.Panel.Open(new DMQuestBoardPage(DMWorkshop.Instance));
                yield return new WaitForSeconds(0.5f);
                yield return Snap("02b_wishes");
                DMStationScreens.Instance.Panel.Close();
                if (!DMArgs.TryGet("dmcrewquest=", out string quest))
                {
                    quest = "DMQuest_QuietManor";
                }
                // Far enough along for every quest.
                DMWorkshopSave save = DMWorkshop.Instance.DebugBook.Save;
                save.reputation = 100;
                foreach (DMFacilityData facility in DMWorkshop.Instance.Rules.facilities)
                {
                    save.facilities.Add(new DMSavedFacility { key = facility.name, level = 2 });
                }
                save.offers[0].quest = quest;
                DMQuestData chosen = DMWorkshop.Instance.Rules.questBoard.Quests.First(q => q.name == quest);
                if (chosen.objectives.Defeat.Weight > 0)
                {
                    save.offers[0].seed = DMTaskSeed.With(chosen, DMObjectiveKind.Defeat, DMObjectiveKind.Purify);
                }
                DMWorkshop.Instance.DebugCommit();
                yield return null;
                Check(DMQuestChoice.Instance.Choose(0) && !DMDeparture.Instance.IsCounting, "host_chooses", quest);
                yield return new WaitForSeconds(1.5f);
                Object.FindAnyObjectByType<DMDreamGate>().Interactable.Use();
                Check(DMDeparture.Instance.IsCounting && DMRoomFlow.InWorkshop, "host_departs_in_a_moment", quest);
            }
            else
            {
                yield return Expect(() => DMQuestChoice.Instance != null && DMQuestChoice.Instance.Quest != null, 40f, "sees_what_the_host_chose");
            }
            yield return Expect(() => DMDeparture.Instance != null && DMDeparture.Instance.SecondsLeft > 1f, 40f, "told_they_are_leaving");
            yield return Snap("02c_leaving");
            yield return Expect(() => IsPlaying && DMLevelSync.Ready && DMDoll.Local != null && DMDoll.All.Count == Crew, 120f, "everyone_in_dream", () => $"{DMDoll.All.Count} dolls");
            if (!host || Test.Failures > 0)
            {
                yield break;
            }
            DMGameMode.Instance.IgnoreAllDown = true;
            yield return Shoot("03_dream");
            Check(Target == Promised(Crew), "the_list_the_board_showed", $"{Target} antiques for {Crew}: {Tasks()}");
        }

        /// <summary>In the waiting room only.</summary>
        static IEnumerator Fidget()
        {
            while (DMRoomFlow.InWaitingRoom && DMDoll.Local != null)
            {
                float t = Time.time + Net.LocalClientId;
                DMDoll.Local.OwnerSetPitch(Mathf.Sin(t * 2f) * 45f);
                DMDoll.Local.ScriptedInput = new DMDollInput { Move = new Vector2(Mathf.Sign(Mathf.Sin(t * 3f)), 0f) };
                yield return null;
            }
        }

        /// <summary>The wardrobe's page with everyone side by side, small and large.</summary>
        IEnumerator LineUp()
        {
            DMOutGameUI ui = DMOutGameUI.Instance;
            ui.OpenOutfit();
            Check(ui.Current == DMOutGameScreen.Outfit, "wardrobe_opens");
            ui.OutfitView.Show(DMOutfitPage.Lineup);
            foreach (float size in new[] { 1f, 1.6f })
            {
                DMSettings.Current.uiSize = size;
                DMSettings.Current.Apply();
                yield return new WaitForSeconds(0.5f);
                Check(DMLayoutCheck.Look($"line-up at {size}") == 0, $"lineup_fits_at_{size}");
                yield return Snap($"01b_lineup_{size * 100f:0}");
            }
            DMSettings.Current.uiSize = 1f;
            DMSettings.Current.Apply();
            ui.CloseOutfit();
        }

        /// <summary>Everyone walks, runs, jumps and turns for a while, with the monsters after them.</summary>
        public IEnumerator WalkAbout()
        {
            PLGGenerator house = Object.FindAnyObjectByType<PLGGenerator>();
            Debug.Log($"[DMCrew] layout {(house != null ? house.LayoutHash.ToString("x8") : "by hand")}");
            Dictionary<ulong, Vector3> from = DMDoll.All.ToDictionary(d => d.OwnerClientId, d => d.transform.position);
            var farthest = new Dictionary<ulong, float>();
            var random = new System.Random((int)Net.LocalClientId * 7919 + 17);
            using (var stats = new DMFrameStats())
            {
                float until = Time.time + WalkSeconds;
                float turnAt = 0f;
                float turn = 0f;
                bool sprint = false;
                while (Time.time < until)
                {
                    if (Time.time >= turnAt)
                    {
                        turnAt = Time.time + 1f + (float)random.NextDouble() * 1.5f;
                        turn = (float)random.NextDouble() * 240f - 120f;
                        sprint = random.Next(3) == 0;
                    }
                    if (DMDoll.Local != null)
                    {
                        DMDoll.Local.ScriptedInput = new DMDollInput { Move = Vector2.up, Look = new Vector2(turn * Time.deltaTime, 0f), Sprint = sprint, Jump = random.Next(200) == 0 };
                    }
                    foreach (DMDoll doll in DMDoll.All)
                    {
                        if (from.TryGetValue(doll.OwnerClientId, out Vector3 start))
                        {
                            farthest.TryGetValue(doll.OwnerClientId, out float so);
                            farthest[doll.OwnerClientId] = Mathf.Max(so, Vector3.Distance(start, doll.transform.position));
                        }
                    }
                    yield return null;
                    stats.Sample();
                }
                Debug.Log($"[DMCrew] frames: {stats}");
            }
            if (DMDoll.Local != null)
            {
                DMDoll.Local.ScriptedInput = new DMDollInput();
            }
            Check(farthest.Count == Crew && farthest.Values.All(m => m > 1f), "sees_everyone_move", string.Join(", ", farthest.Select(f => $"{f.Key}: {f.Value:0.0} m")));
            Check(IsPlaying, "round_still_runs");
        }
    }
}
