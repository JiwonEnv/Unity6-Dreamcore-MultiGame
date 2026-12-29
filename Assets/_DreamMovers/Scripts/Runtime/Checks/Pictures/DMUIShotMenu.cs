using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>Pictures of the screens outside the dream: title, menu, settings, wardrobe.</summary>
    public class DMUIShotMenu : DMUIShotPart
    {
        public DMUIShotMenu(DMUIShots uishots) : base(uishots)
        {
        }

        /// <summary>Everything before a room is open.</summary>
        public IEnumerator Menu(DMOutGameUI ui)
        {
            yield return Shot(ui, DMOutGameScreen.Title, "01_title");
            // All the way down and still: rolled up there is no layout to look at.
            ui.Show(DMOutGameScreen.Menu);
            ui.Banner?.Finish();
            // The doll has come over from its place on the title.
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot(ui, DMOutGameScreen.Menu, "02_menu");
            yield return MenuLine(ui, "join-room", "02b_menu_third");
            yield return MenuLine(ui, "settings", "02c_menu_settings");
            yield return MenuLine(ui, "solo", null);
            yield return Shot(ui, DMOutGameScreen.CreateRoom, "03_create_room");
            yield return Shot(ui, DMOutGameScreen.JoinRoom, "04_join_room");
            yield return Workshops(ui);
            ui.SettingsView.Open();
            foreach (string tab in DMSettingsScreen.Tabs)
            {
                ui.SettingsView.ShowTab(tab);
                yield return Shot(ui, DMOutGameScreen.Settings, $"05_settings_{tab}");
            }
            // A voice in the microphone test.
            DMMicrophones.Pretend = new[] { "마이크 (USB Audio Device)", "헤드셋 마이크 (Wireless Gaming Headset Chat)", "마이크 배열 (Realtek(R) Audio)" };
            DMSettings.Current.microphone = DMMicrophones.Pretend[1];
            // Seen, not heard.
            DMSettings.Current.masterVolume = 0f;
            DMSettings.Current.Apply();
            ui.SettingsView.ShowTab("voice");
            ui.SettingsView.Mic.Start(DMVoiceBackends.Pretend(() => Time.realtimeSinceStartupAsDouble));
            yield return Shot(ui, DMOutGameScreen.Settings, "05c_microphone");
            DMSettings.Current.microphone = string.Empty;
            DMSettings.Current.masterVolume = 1f;
            DMMicrophones.Pretend = null;
            // The row with a picture of its own beside it, at another brightness.
            DMSettings.Current.brightness = 1.3f;
            ui.SettingsView.Open();
            ui.SettingsView.ShowTab(DMSettingsScreen.Tabs[0]);
            ui.GetComponent<UIDocument>().rootVisualElement.Q<SliderInt>("brightness")?.Focus();
            yield return Shot(ui, DMOutGameScreen.Settings, "05b_brightness");
            DMSettings.Current.brightness = 1f;
            DMSettings.Current.Apply();
            ui.SettingsView.Close();
            ui.Show(DMOutGameScreen.Menu);
            ui.ShowPopup(DMText.Of("종료"), DMText.Of("게임을 끌까요?"), DMText.Of("끄기"), null, DMText.Of("취소"), null);
            yield return Capture("07_popup");
            ui.ClosePopup(false);
            var pad = new DMPadCheck { Picture = Capture("07b_settings_chosen") };
            yield return pad.Run(ui);
            Report(pad.Problems);
            var mouse = new DMMouseCheck();
            yield return mouse.Run(ui);
            Report(mouse.Problems);
        }

        /// <summary>The wardrobe with everything in it.</summary>
        public IEnumerator WaitingRoom()
        {
            // The wardrobe: every costume, each in another color.
            DMOutfitWardrobe wardrobe = Object.FindAnyObjectByType<DMOutfitWardrobe>();
            if (wardrobe != null)
            {
                Vector3 stand = wardrobe.transform.position + wardrobe.transform.forward * 1.2f;
                DMDoll.Local.OwnerTeleport(new Vector3(stand.x, DMDoll.Local.transform.position.y, stand.z), wardrobe.transform.eulerAngles.y + 180f);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Capture("09b_wardrobe_prompt");
            }
            DMOutGameUI.Instance.OpenOutfit();
            for (int i = 0; i < DMWardrobeData.Current.costumes.Count; i++)
            {
                DMMyLook.Wear(new DMLook(i, i, i % DMWardrobeData.Current.hats.Count));
                yield return new WaitForSecondsRealtime(1f);
                yield return Capture($"09c_wardrobe_{i}");
            }
            yield return DressingRoomCosmetics(DMOutGameUI.Instance.OutfitView);
            DMOutGameUI.Instance.CloseOutfit();
        }

        /// <summary>An open drop-down list with Korean choices.</summary>
        public IEnumerator OpenList()
        {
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
            yield return Capture("13_dropdown");
        }

        /// <summary>The wardrobe's second page: half of them owned, one in each slot worn. Nothing is left on.</summary>
        IEnumerator DressingRoomCosmetics(DMOutfitView outfit)
        {
            List<DMCosmetic> all = DMCosmeticDatabase.Current.cosmetics;
            for (int i = 0; i < all.Count; i += 2)
            {
                DMCollection.Save.owned.Add(all[i].name);
            }
            outfit.Show(DMOutfitPage.Cosmetics);
            foreach (DMCosmetic cosmetic in all.Where(DMCollection.Has))
            {
                outfit.Collection.Press(cosmetic);
            }
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("09d_cosmetics");
            outfit.Collection.ShowTab(DMCosmeticDatabase.Current.slots.Count);
            yield return Capture("09e_challenges");
            DMCollection.TakeAllOff();
            DMCollection.Save.owned.Clear();
        }

        /// <summary>One workshop with large numbers, one just begun, one empty; put back as it was.</summary>
        IEnumerator Workshops(DMOutGameUI ui)
        {
            string path = DMWorkshopSlots.PathOf(1);
            string first = DMWorkshopSlots.PathOf(0);
            string kept = File.Exists(first) ? File.ReadAllText(first) : null;
            DMSafeFile.Write(first, new DMWorkshopSave { started = true, money = 128450, reputation = 27, roundsPlayed = 143 }, "check");
            DMSafeFile.Write(path, new DMWorkshopSave { started = true, money = 300, roundsPlayed = 1 }, "check");
            ui.Show(DMOutGameScreen.Menu);
            ui.AskWorkshop(() => { });
            yield return Capture("04b_workshops");
            ui.CloseWorkshops();
            File.Delete(path);
            File.Delete(first);
            if (kept != null)
            {
                File.WriteAllText(first, kept);
            }
        }

        /// <summary>The main menu with the label on another line.</summary>
        IEnumerator MenuLine(DMOutGameUI ui, string button, string name)
        {
            var line = ui.GetComponent<UIDocument>().rootVisualElement.Q<Button>(button);
            line.Focus();
            if (name != null)
            {
                yield return Capture(name);
            }
            line.Blur();
        }

        IEnumerator Shot(DMOutGameUI ui, DMOutGameScreen screen, string name)
        {
            ui.Show(screen);
            yield return Capture(name);
        }
    }
}
