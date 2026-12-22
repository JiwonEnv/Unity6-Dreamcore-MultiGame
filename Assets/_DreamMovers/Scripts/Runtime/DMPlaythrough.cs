using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// -dmplaythrough=FOLDER (dev builds and the editor only): plays whole solo rounds by itself, from the main menu
    /// through the waiting room into the dream and back, and quits (exit code 1 when something did not happen). First
    /// round: break one antique, turn one, deliver until the task is done, feel the dream stir, leave through the escape
    /// point. Second round: let the dream wake up. A screenshot of every step goes to FOLDER.
    /// The doll jumps instead of walking; everything after that (grab, letting go, counting) is the real game.
    /// </summary>
    public class DMPlaythrough : MonoBehaviour
    {
        string folder;
        int shot;
        int failures;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfAsked()
        {
            if (!DMArgs.TryGet("dmplaythrough=", out string path))
            {
                return;
            }
            Directory.CreateDirectory(path);
            // Its window may be behind others; Netcode only turns this on once a room is open.
            Application.runInBackground = true;
            // Keep the character it confirms out of the player's own settings.
            DMSettings.PathOverride = Path.Combine(path, "settings_playthrough.json");
            DMSettings.Reload();
            var player = new GameObject("DM Playthrough").AddComponent<DMPlaythrough>();
            player.folder = path;
            DontDestroyOnLoad(player.gameObject);
        }

        void Check(bool passed, string name, string detail = "")
        {
            Debug.Log($"[DMPlay] {(passed ? "PASS" : "FAIL")} {name}{(string.IsNullOrEmpty(detail) ? "" : ": " + detail)}");
            failures += passed ? 0 : 1;
        }

        static DMGameState State => DMGameState.Instance;

        static bool InState(DMRoundState state) => State != null && State.RoundState == state;

        static IEnumerator WaitFor(System.Func<bool> done, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }
        }

        IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{++shot:00}_{name}.png"));
            yield return new WaitForSecondsRealtime(0.3f);
        }

        IEnumerator Start()
        {
            yield return WaitFor(() => DMOutGameUI.Instance != null, 30f);
            DMOutGameUI.Instance.Show(DMOutGameScreen.Menu);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("main_menu");
            DMOutGameUI.Instance.PlaySolo();

            yield return EnterDream(true);
            if (failures == 0)
            {
                yield return WinRound();
                yield return BackToWaitingRoom("after_success");
            }
            if (failures == 0)
            {
                yield return EnterDream(false);
                yield return LoseRound();
                yield return BackToWaitingRoom("after_failure");
            }
            Debug.Log($"[DMPlay] {(failures == 0 ? "ALL PASS" : failures + " FAILED")}");
            Application.Quit(failures == 0 ? 0 : 1);
        }

        IEnumerator EnterDream(bool first)
        {
            yield return WaitFor(() =>
            {
                DMCharacterSelect.Confirm();
                return DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null;
            }, 60f);
            Check(DMDoll.Local != null, "waiting_room");
            if (DMDoll.Local == null)
            {
                yield break;
            }
            yield return new WaitForSecondsRealtime(1f);
            if (first)
            {
                yield return Capture("waiting_room");
            }
            DMDoll.Local.ServerInteract();
            yield return WaitFor(() => InState(DMRoundState.Playing) && DMDoll.Local != null, 60f);
            Check(InState(DMRoundState.Playing) && DMDoll.Local != null, "dream_starts");
            yield return new WaitForSecondsRealtime(1f);
        }

        /// <summary>Stands the doll in front of an antique placed in the entrance hall and takes hold of it with the grab button.</summary>
        IEnumerator TakeInHall(DMValuable item, float height)
        {
            DMDoll doll = DMDoll.Local;
            Transform start = DMGameMode.Instance.Generator.transform;
            // On the far side from the delivery spot: anything lying there is banked at once.
            doll.OwnerTeleport(start.TransformPoint(new Vector3(0f, 0.05f, 0.2f)), start.eulerAngles.y);
            Vector3 place = start.TransformPoint(new Vector3(0f, Mathf.Max(item.Size.y * 0.5f + 0.02f, height), 2f));
            item.Body.linearVelocity = Vector3.zero;
            item.Body.angularVelocity = Vector3.zero;
            item.Body.position = place;
            item.Body.rotation = Quaternion.identity;
            item.transform.SetPositionAndRotation(place, Quaternion.identity);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.3f);
            Vector3 to = item.transform.position - doll.EyePosition;
            doll.OwnerSetPitch(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
            yield return null;
            doll.ScriptedInput = new DMDollInput { GrabPressed = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator WinRound()
        {
            DMDoll doll = DMDoll.Local;
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            yield return Capture("dream_start");

            // Break the cheapest light one from high up.
            DMValuable fragile = DMValuable.All.Where(v => v.MassKg <= 1f).OrderBy(v => v.CurrentValue).First();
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

            // Deliver until the task is done.
            Transform start = DMGameMode.Instance.Generator.transform;
            int stirs = 0;
            for (int i = 0; i < 12 && !State.EscapeOpen; i++)
            {
                DMValuable item = DMValuable.All.Where(v => v.CanExtract && v.MassKg <= 10f && !v.IsExtracted).OrderByDescending(v => v.CurrentValue).FirstOrDefault();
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
                if (DMDreamStir.Instance.StirCount > stirs)
                {
                    stirs = DMDreamStir.Instance.StirCount;
                    yield return Capture("dream_stirs");
                }
            }
            Check(State.EscapeOpen, "escape_opens", $"collected {State.CollectedValue}");
            // Out of the box, so the count shows 0/1 first.
            doll.OwnerTeleport(start.TransformPoint(new Vector3(0f, 0.05f, 2.5f)), start.eulerAngles.y + 180f);
            doll.OwnerSetPitch(10f);
            yield return new WaitForSeconds(2f);
            yield return Capture("escape_open");
            Check(InState(DMRoundState.Playing), "round_waits_for_the_doll");
            State.DebugDrainStability(State.RemainingSeconds - State.RoundDuration * 0.24f);
            yield return new WaitForSeconds(1.4f);
            Check(DMDreamStir.Instance.IsStirring, "dream_stirs");
            yield return Capture("stir_at_25_percent");
            yield return new WaitForSeconds(2.5f);
            doll.OwnerTeleport(start.TransformPoint(new Vector3(0f, 0.05f, -2f)), start.eulerAngles.y + 180f);
            yield return WaitFor(() => !InState(DMRoundState.Playing), 5f);
            Check(InState(DMRoundState.Success), "escape_wins", $"state {State.RoundState}");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("result_success");
        }

        IEnumerator LoseRound()
        {
            Check(!State.EscapeOpen && State.CollectedValue == 0, "second_round_starts_fresh");
            State.DebugDrainStability(State.RemainingSeconds - 2f);
            yield return WaitFor(() => !InState(DMRoundState.Playing), 10f);
            Check(InState(DMRoundState.Failed), "time_out_fails", $"state {State.RoundState}");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("result_failure");
        }

        IEnumerator BackToWaitingRoom(string name)
        {
            yield return WaitFor(() => InState(DMRoundState.Waiting) && DMDoll.Local != null, 40f);
            Check(InState(DMRoundState.Waiting) && DMDoll.Local != null, "back_in_waiting_room_" + name);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("waiting_room_" + name);
        }
    }
}
