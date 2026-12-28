using System.Collections;
using System.IO;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// -dmuishot=FOLDER (dev builds and the editor only): walks through every out-game screen, saves a screenshot of
    /// each (title, menu, create and join room, settings tabs, credits, a pop-up, then hosts and shows
    /// the waiting room, the wardrobe, loading, the workshop's screens, a dream with a tool in the hand, the pause menu and
    /// the result) and quits. For checking the layouts and the Korean font without clicking through by hand:
    /// <see cref="DMLayoutCheck"/> looks for texts that are cut off or lie over each other in each.
    /// With -dmuisize=200 and -dmtextsize=150 the same at that size, with -dmpad as somebody with a gamepad sees it.
    /// The parts: <see cref="DMUIShotMenu"/>, <see cref="DMUIShotWorkshop"/>, <see cref="DMUIShotDream"/>, <see cref="DMUIShotResults"/>.
    /// </summary>
    public class DMUIShots : MonoBehaviour
    {
        public string Folder { get; private set; }
        int problems;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfAsked()
        {
            if (DMArgs.TryGet("dmuishot=", out string path))
            {
                // The walk-through picks clothes, which are saved: keep that in the shot folder,
                // not in the player's own settings.
                Directory.CreateDirectory(path);
                DMSettings.PathOverride = Path.Combine(path, "settings_uishots.json");
                DMSettings.Reload();
                // Nothing lies in a dream or the carriage by chance.
                DMCosmeticExchange.Luck = 0f;
                var shots = new GameObject("DM UI Shots").AddComponent<DMUIShots>();
                shots.Folder = path;
                DontDestroyOnLoad(shots.gameObject);
            }
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Folder);
            yield return new WaitUntil(() => DMOutGameUI.Instance != null);
            DMOutGameUI ui = DMOutGameUI.Instance;
            var menu = new DMUIShotMenu(this);
            var results = new DMUIShotResults(this);
            yield return menu.Menu(ui);

            // Alone by default. With -dmsteam a real room for friends is opened, seen by them on Steam (for the invite button).
            if (DMArgs.Has("dmsteam") && DMSteam.TryStart())
            {
                ui.Show(DMOutGameScreen.CreateRoom);
                ui.CreateRoom();
            }
            else
            {
                ui.PlaySolo(true);
            }
            yield return new WaitUntil(() => DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("09_waiting_room");
            yield return menu.WaitingRoom();
            yield return new WaitForSecondsRealtime(0.5f);
            DMDoll.Local.ServerInteract();
            yield return new WaitUntil(() => DMOutGameUI.Instance != null && DMOutGameUI.Instance.LoadingVisible);
            // At once, not two frames later like the others: alone the loading is over by then.
            ScreenCapture.CaptureScreenshot(Path.Combine(Folder, "10_loading.png"));
            yield return null;
            yield return UntilInWorkshop();
            yield return Capture("10b_workshop");
            var workshop = new DMUIShotWorkshop(this);
            yield return workshop.Toys();
            yield return workshop.Quilt();
            yield return workshop.Repairs();
            yield return workshop.Stations();
            yield return new DMUIShotDream(this).Dream();
            yield return results.Pause();
            yield return results.Results();
            // The dream ends by itself after the result: not in the middle of a picture.
            yield return UntilInWorkshop();
            yield return menu.OpenList();
            Debug.Log($"[DMLayout] {(problems == 0 ? "ALL FINE" : problems + " PROBLEM(S)")}");
            Application.Quit(problems == 0 ? 0 : 1);
        }

        static IEnumerator UntilInWorkshop()
        {
            yield return new WaitUntil(() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null && !DMOutGameUI.Instance.LoadingVisible);
        }

        public void Report(int found) => problems += found;

        public IEnumerator Capture(string name)
        {
            // What comes in has to be there (UI_Motion.uss), and two frames: one to lay out, one to draw.
            yield return new WaitForSecondsRealtime(0.5f);
            yield return null;
            yield return new WaitForEndOfFrame();
            yield return null;
            problems += DMLayoutCheck.Look(name);
            ScreenCapture.CaptureScreenshot(Path.Combine(Folder, name + ".png"));
            yield return new WaitForSecondsRealtime(0.3f);
        }
    }
}
