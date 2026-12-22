using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// -dmuishot=FOLDER (dev builds and the editor only): walks through every out-game screen, saves a screenshot of
    /// each (title, menu, create and join room, settings tabs, credits, a pop-up, then hosts and shows the character
    /// select, the waiting room, the wardrobe, loading and the pause menu) and quits. For checking the layouts and the Korean font without clicking through by hand.
    /// </summary>
    public class DMUIShots : MonoBehaviour
    {
        string folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfAsked()
        {
            if (DMArgs.TryGet("dmuishot=", out string path))
            {
                // The walk-through picks a character and clothes, which are saved: keep that in the shot folder,
                // not in the player's own settings.
                Directory.CreateDirectory(path);
                DMSettings.PathOverride = Path.Combine(path, "settings_uishots.json");
                DMSettings.Reload();
                var shots = new GameObject("DM UI Shots").AddComponent<DMUIShots>();
                shots.folder = path;
                DontDestroyOnLoad(shots.gameObject);
            }
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(folder);
            yield return new WaitUntil(() => DMOutGameUI.Instance != null);
            DMOutGameUI ui = DMOutGameUI.Instance;
            yield return Shot(ui, DMOutGameScreen.Title, "01_title");
            yield return Shot(ui, DMOutGameScreen.Menu, "02_menu");
            yield return Shot(ui, DMOutGameScreen.CreateRoom, "03_create_room");
            yield return Shot(ui, DMOutGameScreen.JoinRoom, "04_join_room");
            ui.SettingsView.Open();
            foreach (string tab in new[] { "graphics", "audio", "controls", "voice", "accessibility", "language" })
            {
                ui.SettingsView.ShowTab(tab);
                yield return Shot(ui, DMOutGameScreen.Settings, $"05_settings_{tab}");
            }
            ui.SettingsView.Close();
            yield return Shot(ui, DMOutGameScreen.Credits, "06_credits");
            ui.Show(DMOutGameScreen.Menu);
            ui.ShowPopup("종료", "게임을 끌까요?", "끄기", null, "취소", null);
            yield return Capture("07_popup");
            ui.ClosePopup(false);

            // A room with friends needs Steam; without it the shots go on alone (no invite button then).
            if (DMSteam.TryStart())
            {
                ui.Show(DMOutGameScreen.CreateRoom);
                ui.CreateRoom();
            }
            else
            {
                ui.PlaySolo();
            }
            yield return new WaitUntil(() => DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current == DMOutGameScreen.CharacterSelect);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("08_character_select");
            DMCharacterSelect.Step(1);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Capture("08b_character_select_next");
            DMCharacterSelect.Confirm();
            yield return new WaitUntil(() => DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("09_waiting_room");
            // The wardrobe: clothes only, seen on the own doll.
            DMOutfitWardrobe wardrobe = FindAnyObjectByType<DMOutfitWardrobe>();
            if (wardrobe != null)
            {
                Vector3 stand = wardrobe.transform.position + wardrobe.transform.forward * 1.2f;
                DMDoll.Local.OwnerTeleport(new Vector3(stand.x, DMDoll.Local.transform.position.y, stand.z), wardrobe.transform.eulerAngles.y + 180f);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Capture("09b_wardrobe_prompt");
            }
            DMOutGameUI.Instance.OpenOutfit();
            DMCharacterSelect.StepOutfit(1);
            DMCharacterSelect.StepHat(1);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("09c_outfit");
            DMOutGameUI.Instance.CloseOutfit();
            yield return new WaitForSecondsRealtime(0.5f);
            DMDoll.Local.ServerInteract();
            yield return new WaitUntil(() => DMOutGameUI.Instance != null && DMOutGameUI.Instance.LoadingVisible);
            yield return Capture("10_loading");
            yield return new WaitUntil(() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null && !DMOutGameUI.Instance.LoadingVisible);
            yield return Capture("10b_workshop");
            DMWorkshop.Instance.Depart(0);
            yield return new WaitUntil(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing);
            yield return new WaitForSecondsRealtime(1f);
            DMOutGameUI.Instance.OpenPause();
            yield return Capture("11_pause");
            // An open drop-down list with Korean choices (it opens above the screen's own root): checks it gets the Korean font too.
            DMOutGameUI.Instance.SettingsView.Open();
            DMOutGameUI.Instance.Show(DMOutGameScreen.Settings);
            DMOutGameUI.Instance.SettingsView.ShowTab("graphics");
            yield return null;
            DropdownField dropdown = DMOutGameUI.Instance.GetComponent<UIDocument>().rootVisualElement.Q<DropdownField>("window-mode");
            if (dropdown != null)
            {
                using (var submit = NavigationSubmitEvent.GetPooled())
                {
                    submit.target = dropdown;
                    dropdown.SendEvent(submit);
                }
            }
            yield return Capture("12_dropdown");
            Application.Quit(0);
        }

        IEnumerator Shot(DMOutGameUI ui, DMOutGameScreen screen, string name)
        {
            ui.Show(screen);
            yield return Capture(name);
        }

        IEnumerator Capture(string name)
        {
            // Two frames: one to lay out, one to draw.
            yield return null;
            yield return new WaitForEndOfFrame();
            yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return new WaitForSecondsRealtime(0.3f);
        }
    }
}
