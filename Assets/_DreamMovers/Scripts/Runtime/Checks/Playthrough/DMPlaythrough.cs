using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// -dmplaythrough=FOLDER (dev builds and the editor only): plays a whole solo run by itself, from the main menu
    /// through the waiting room and the workshop into dreams and back, and quits (exit code 1 when something did not
    /// happen). First round: everything on the list, with the buttons, and out. Second round: equipment taken along,
    /// then caught; after it the dealer and a facility. Third round: old things that wear out, caught without a coin, and
    /// still go on. A screenshot of every step goes to FOLDER.
    /// The doll jumps instead of walking; everything after that (grab, letting go, counting) is the real game.
    /// The parts: <see cref="DMPlaythroughWorkshop"/>, <see cref="DMPlaythroughRound"/>, <see cref="DMPlaythroughFight"/>, <see cref="DMPlaythroughGear"/>.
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
            // Keep the clothes it picks out of the player's own settings.
            DMSettings.PathOverride = Path.Combine(path, "settings_playthrough.json");
            DMSettings.Reload();
            // Nothing lies in a dream or the carriage by chance.
            DMCosmeticExchange.Luck = 0f;
            var player = new GameObject("DM Playthrough").AddComponent<DMPlaythrough>();
            player.folder = path;
            DontDestroyOnLoad(player.gameObject);
        }

        public void Check(bool passed, string name, string detail = "")
        {
            Debug.Log($"[DMPlay] {(passed ? "PASS" : "FAIL")} {name}{(string.IsNullOrEmpty(detail) ? "" : ": " + detail)}");
            failures += passed ? 0 : 1;
        }

        public IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            DMLayoutCheck.Look(name);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{++shot:00}_{name}.png"));
            yield return new WaitForSecondsRealtime(0.3f);
        }

        IEnumerator Start()
        {
            yield return DMPlaythroughPart.WaitFor(() => DMOutGameUI.Instance != null, 30f);
            DMOutGameUI.Instance.Show(DMOutGameScreen.Menu);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("main_menu");
            DMOutGameUI.Instance.PlaySolo();

            var workshop = new DMPlaythroughWorkshop(this);
            var gear = new DMPlaythroughGear(this);
            var round = new DMPlaythroughRound(this);
            yield return workshop.EnterWorkshop();
            if (failures == 0)
            {
                yield return workshop.LookAround();
                // Known well enough for the quest with a monster to drive off.
                DMWorkshop.Instance.DebugBook.Save.reputation = 20;
                yield return round.EnterDream("DMQuest_ShallowSleep", DMObjectiveKind.Defeat, DMObjectiveKind.Purify, DMObjectiveKind.Carry);
            }
            if (failures == 0)
            {
                yield return round.WinRound();
                yield return workshop.BackToWorkshop("after_success");
                Check(DMWorkshop.Instance.Items.Count > 0, "loot_is_in_the_store", $"{DMWorkshop.Instance.Items.Count} items");
                yield return workshop.NewPatch();
                yield return workshop.CaptureStore();
            }
            if (failures == 0)
            {
                yield return workshop.TakeAlong();
                yield return round.EnterDream("DMQuest_StainedManor");
                yield return Capture("stained_manor");
                yield return gear.UseEquipment();
                yield return round.LoseRound("result_failure");
                Check(DMPlaythroughPart.Stock(DMPlaythroughPart.Gear<DMCartEffect>()) == 1 && DMPlaythroughPart.Stock(DMPlaythroughPart.Gear<DMLampEffect>()) == 1, "failure_leaves_the_equipment");
                yield return workshop.BackToWorkshop("after_failure");
            }
            if (failures == 0)
            {
                yield return workshop.SellAndRepair();
                DMWorkshop.Instance.DebugBook.Save.money = 0;
                DMPlaythroughGear.TakeOldThings();
                int mops = DMPlaythroughPart.Stock(DMPlaythroughGear.Old("OldMop"));
                yield return round.EnterDream("DMQuest_QuietManor");
                yield return gear.UseOldMop();
                yield return round.LoseRound("result_without_a_coin");
                Check(DMPlaythroughPart.Stock(DMPlaythroughGear.Old("OldSlingshot")) == 0 && DMPlaythroughPart.Stock(DMPlaythroughGear.Old("OldMop")) == mops - 1, "failure_costs_the_tools");
                yield return workshop.BackToWorkshop("without_a_coin");
                Check(DMWorkshop.Instance.Status.Started && DMWorkshop.Instance.Money == 0, "the_run_goes_on");
            }
            Debug.Log($"[DMPlay] {(failures == 0 ? "ALL PASS" : failures + " FAILED")}");
            Application.Quit(failures == 0 ? 0 : 1);
        }
    }
}
