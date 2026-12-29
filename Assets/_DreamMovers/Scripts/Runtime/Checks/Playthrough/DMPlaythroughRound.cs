using System.Collections;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Into a dream; everything on the list and out; or caught.</summary>
    public class DMPlaythroughRound : DMPlaythroughPart
    {
        public DMPlaythroughRound(DMPlaythrough playthrough) : base(playthrough)
        {
        }

        /// <summary>Hangs this quest on the board first, so every run plays the same ones.</summary>
        /// <param name="kinds">A list with these tasks in it.</param>
        public IEnumerator EnterDream(string quest, params DMObjectiveKind[] kinds)
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            workshop.DebugBook.Save.offers[0].quest = quest;
            if (kinds.Length > 0)
            {
                workshop.DebugBook.Save.offers[0].seed = DMTaskSeed.With(workshop.Rules.questBoard.Quests.First(q => q.name == quest), kinds);
            }
            workshop.DebugCommit();
            yield return null;
            Check(DMQuestChoice.Instance.Choose(0) && !DMRoomFlow.IsChangingScene, "choose_" + quest);
            DMDreamGate gate = Object.FindAnyObjectByType<DMDreamGate>();
            yield return StandAt(gate.Interactable);
            yield return Capture("gate_" + quest);
            gate.Interactable.Use();
            Check(DMRoomFlow.IsChangingScene, "depart_" + quest);
            yield return WaitFor(() => InState(DMRoundState.Playing) && DMDoll.Local != null, 60f);
            Check(InState(DMRoundState.Playing) && DMDoll.Local != null, "dream_starts");
            yield return new WaitForSecondsRealtime(1f);
        }

        public IEnumerator WinRound()
        {
            DMDoll doll = DMDoll.Local;
            var fight = new DMPlaythroughFight(run);
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            yield return Capture("dream_start");

            // Break the cheapest light one from high up.
            DMValuable fragile = DMValuable.All.Where(v => v.MassKg <= 1f && v.ShowsPrice && !v.IsSturdy && !v.IsScared).OrderBy(v => v.CurrentValue).First();
            yield return TakeInHall(fragile, 0.5f);
            Check(doll.Grab.HeldValuable == fragile, "grab");
            yield return Capture("held_antique");
            Quaternion before = fragile.Body.rotation;
            for (int i = 0; i < 20; i++)
            {
                doll.ScriptedInput = new DMDollInput { Rotate = true, Look = new Vector2(1.5f, 0.5f) };
                yield return null;
            }
            doll.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(0.5f);
            Check(Quaternion.Angle(before, fragile.Body.rotation) > 20f, "turn_held_antique", $"{Quaternion.Angle(before, fragile.Body.rotation):0} degrees");
            yield return Capture("turned_antique");
            doll.Grab.ServerDropHeld();
            int broken = State.BrokenValue;
            for (int i = 0; i < 4 && fragile != null && fragile.IsSpawned; i++)
            {
                Vector3 up = fragile.Body.position;
                fragile.Body.position = new Vector3(up.x, DMGameMode.Instance.Generator.transform.position.y + 1.2f, up.z);
                fragile.Body.linearVelocity = Vector3.down * 9f;
                yield return new WaitForSeconds(0.5f);
            }
            Check(State.BrokenValue > broken, "break_antique", $"broken value {State.BrokenValue}");
            yield return Capture("shards");

            // The stains without mopping (the cleaning tests do that), the antiques by hand.
            DMStainField stains = DMStainField.Instance;
            for (int i = 0; stains != null && i < stains.Count; i++)
            {
                stains.ServerScrub(i, float.MaxValue, DMCleaningToolKind.Mop);
            }
            yield return fight.DriveOff();
            yield return fight.Purify();
            // Deliver until the list is done; one antique at least, for the store.
            Transform start = DMGameMode.Instance.Generator.transform;
            for (int i = 0; i < 12 && (!State.EscapeOpen || State.CollectedValue == 0); i++)
            {
                DMValuable item = DMValuable.All.FirstOrDefault(v => State.Wants(v) && v.CanExtract && !v.IsExtracted && !v.IsPocketed);
                if (item == null && State.CollectedValue == 0)
                {
                    item = DMValuable.All.Where(v => v.CanExtract && !v.IsPocketed && v.MassKg <= 5f).OrderByDescending(v => v.CurrentValue).First();
                }
                if (item == null)
                {
                    break;
                }
                yield return TakeInHall(item, 0.6f);
                Check(doll.Grab.HeldValuable == item, "carry", item.DisplayName);
                // Turn around with it, then let go over the delivery spot.
                for (float turned = 0f; turned < 180f; turned += 180f * Time.deltaTime)
                {
                    doll.OwnerTeleport(doll.transform.position, start.eulerAngles.y + turned);
                    yield return null;
                }
                yield return new WaitForSeconds(0.7f);
                int collected = State.CollectedValue;
                doll.ScriptedInput = new DMDollInput { GrabReleased = true };
                yield return null;
                doll.ScriptedInput = new DMDollInput();
                yield return WaitFor(() => State.CollectedValue > collected, 2f);
                Check(State.CollectedValue > collected, "deliver", $"collected {State.CollectedValue}");
                yield return new WaitForSeconds(1f);
            }
            Check(State.EscapeOpen, "escape_opens", $"collected {State.CollectedValue}");
            // Out of the box, so the count shows 0/1 first.
            doll.OwnerTeleport(start.TransformPoint(new Vector3(0f, 0.05f, 2.5f)), start.eulerAngles.y + 180f);
            doll.OwnerSetPitch(10f);
            yield return new WaitForSeconds(2f);
            yield return Capture("escape_open");
            yield return WaitFor(() => !DMPrompts.IsMessageUp && DMRescueMarks.Instance.ShownCount == 1, 4f);
            Check(DMRescueMarks.Instance.ShownCount == 1, "the_way_out_is_marked");
            yield return Capture("way_out_mark");
            Check(InState(DMRoundState.Playing), "round_waits_for_the_doll");
            // The old mop that lies in every dream: at the way out it comes along.
            DMTakeHome found = DMTakeHome.All.FirstOrDefault(tool => tool.Item == Goods[DMPlaythroughGear.Old("OldMop")]);
            Check(found != null, "an_old_mop_lies_in_the_dream");
            if (found != null)
            {
                found.Tool.Body.position = DMEscapePoint.Instance.transform.position;
                found.transform.position = found.Tool.Body.position;
                yield return new WaitForSeconds(0.5f);
            }
            int mops = Stock(DMPlaythroughGear.Old("OldMop"));
            doll.OwnerTeleport(start.TransformPoint(new Vector3(0f, 0.05f, -2f)), start.eulerAngles.y + 180f);
            yield return WaitFor(() => !InState(DMRoundState.Playing), 5f);
            Check(InState(DMRoundState.Success), "escape_wins", $"state {State.RoundState}");
            Check(Stock(DMPlaythroughGear.Old("OldMop")) == mops + 1, "the_mop_comes_home");
            // Until every line has come in.
            yield return new WaitForSecondsRealtime(3f);
            Check(DMAntiqueBook.FreshCount > 0, "antiques_in_the_book", $"{DMAntiqueBook.FreshCount} new kinds");
            yield return Capture("result_success");
        }

        public IEnumerator LoseRound(string shotName)
        {
            Check(!State.EscapeOpen && State.CollectedValue == 0, "round_starts_fresh");
            yield return new WaitForSeconds(1f);
            // Alone: up again by oneself once, and the second time it is over.
            Vector3 at = DMDoll.Local.transform.position;
            DMDoll.Local.Down();
            yield return new WaitForSeconds(1f);
            yield return Capture(shotName + "_gets_up");
            yield return WaitFor(() => DMDoll.Local != null, 10f);
            Check(DMDoll.Local != null && InState(DMRoundState.Playing) && Vector3.Distance(DMDoll.Local.transform.position, at) < 3.5f, "gets_up_alone");
            if (DMDoll.Local == null)
            {
                yield break;
            }
            yield return new WaitForSeconds(0.5f);
            DMDoll.Local.Down();
            yield return WaitFor(() => !InState(DMRoundState.Playing), 10f);
            Check(InState(DMRoundState.Failed), "everyone_caught_fails", $"state {State.RoundState}");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture(shotName);
        }
    }
}
