using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// -dmuishot=FOLDER (dev builds and the editor only): walks through every out-game screen, saves a screenshot of
    /// each (title, menu, create and join room, settings tabs, credits, a pop-up, then hosts and shows
    /// the waiting room, the wardrobe, loading, the workshop's screens, a dream with a tool in the hand, the pause menu and
    /// the result) and quits. For checking the layouts and the Korean font without clicking through by hand:
    /// <see cref="DMLayoutCheck"/> looks for texts that are cut off or lie over each other in each.
    /// With -dmuisize=200 and -dmtextsize=150 the same at that size, with -dmpad as somebody with a gamepad sees it.
    /// </summary>
    public class DMUIShots : MonoBehaviour
    {
        string folder;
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
            yield return Workshops(ui);
            ui.SettingsView.Open();
            foreach (string tab in DMSettingsScreen.Tabs)
            {
                ui.SettingsView.ShowTab(tab);
                yield return Shot(ui, DMOutGameScreen.Settings, $"05_settings_{tab}");
            }
            ui.SettingsView.Close();
            yield return Shot(ui, DMOutGameScreen.Credits, "06_credits");
            ui.Show(DMOutGameScreen.Menu);
            ui.ShowPopup(DMText.Of("종료"), DMText.Of("게임을 끌까요?"), DMText.Of("끄기"), null, DMText.Of("취소"), null);
            yield return Capture("07_popup");
            ui.ClosePopup(false);
            var pad = new DMPadCheck { Picture = Capture("07b_settings_chosen") };
            yield return pad.Run(ui);
            problems += pad.Problems;

            // Alone by default. With -dmsteam a real room for friends is opened, seen by them on Steam (for the invite button).
            if (DMArgs.Has("dmsteam") && DMSteam.TryStart())
            {
                ui.Show(DMOutGameScreen.CreateRoom);
                ui.CreateRoom();
            }
            else
            {
                ui.PlaySolo();
            }
            yield return new WaitUntil(() => DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("09_waiting_room");
            // The wardrobe: every costume, each in another color.
            DMOutfitWardrobe wardrobe = FindAnyObjectByType<DMOutfitWardrobe>();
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
            yield return new WaitForSecondsRealtime(0.5f);
            DMDoll.Local.ServerInteract();
            yield return new WaitUntil(() => DMOutGameUI.Instance != null && DMOutGameUI.Instance.LoadingVisible);
            // At once, not two frames later like the others: alone the loading is over by then.
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "10_loading.png"));
            yield return null;
            yield return new WaitUntil(() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null && !DMOutGameUI.Instance.LoadingVisible);
            yield return Capture("10b_workshop");
            yield return Stations();
            yield return Dream();
            DMOutGameUI.Instance.OpenPause();
            yield return Capture("11_pause");
            DMPhotoFiles.Folder = Path.Combine(folder, "photos");
            DMOutGameUI.Instance.Show(DMOutGameScreen.Photo);
            DMViewCamera.Instance.Photo.Scripted = new DMPhotoInput { Move = new Vector2(0.3f, -1f), Rise = 0.4f, Fast = true };
            yield return new WaitForSecondsRealtime(0.5f);
            DMViewCamera.Instance.Photo.Scripted = default(DMPhotoInput);
            DMOutGameUI.Instance.PhotoView.Shoot();
            yield return new WaitUntil(() => DMOutGameUI.Instance.PhotoView.LastPath != null);
            yield return Capture("11a_photo");
            DMViewCamera.Instance.Photo.Scripted = null;
            DMOutGameUI.Instance.Show(DMOutGameScreen.None);
            // The longest words there are for being caught, first in the dream, then under the verdict.
            DMGameMode.Instance.IgnoreAllDown = true;
            DMDoll.Local.Down(new DMCaughtCause { Monster = "종 달린 말", Why = DMCaughtWhy.HeardBell });
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("11b_caught");
            yield return FriendsToWatch();
            // Four with the longest names and titles there are.
            ulong[] others = { 901, 902, 903 };
            foreach (ulong other in others)
            {
                DMGameState.Instance.Players.Add(new DMPlayerEntry { ClientId = other, Name = "이름이열두글자나되는친구" });
            }
            DMGameState.Instance.AddBroken(1200);
            DMDeeds.Add(901, DMDeed.Walked, 1234f);
            DMDeeds.Add(902, DMDeed.Carried, 1234f);
            DMGameMode.Instance.SoloGetUp.Left = 0;
            DMGameMode.Instance.IgnoreAllDown = false;
            yield return new WaitUntil(() => DMResultView.IsShowing);
            yield return new WaitForSecondsRealtime(3f);
            yield return Capture("12_result");
            // A win with every line there can be.
            DMFavors.Instance.Begin(LongestFavor);
            DMWorkshop.Instance.DebugShow(new DMRoundSettlement { Round = 12, Success = true, LootCount = 14, LootValue = 12400, Reward = 4400, FavorReward = 1200, ReputationChange = 30, Money = 23450 });
            yield return new WaitForSecondsRealtime(3f);
            yield return Capture("12b_result_won");
            while (DMGameState.Instance != null && DMGameState.Instance.Players.Count > 1)
            {
                DMGameState.Instance.Players.RemoveAt(DMGameState.Instance.Players.Count - 1);
            }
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
            Debug.Log($"[DMLayout] {(problems == 0 ? "ALL FINE" : problems + " PROBLEM(S)")}");
            Application.Quit(problems == 0 ? 0 : 1);
        }

        static List<DMDreamWeather> Weathers => DMGameState.Instance.Settings.weathers.weathers;
        static DMFavor LongestFavor => DMGameState.Instance.Settings.favors.favors.OrderByDescending(f => f.Title.Length).First();
        static DMDreamWeather LongestWeather => Weathers.OrderByDescending(w => w.Line.Length).First();

        /// <summary>The same place in every weather there is.</summary>
        IEnumerator WeatherLooks()
        {
            foreach (DMDreamWeather weather in Weathers)
            {
                DMGameState.Instance.SetWeather(weather);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Capture($"10t_{weather.name}");
                yield return new WaitForSecondsRealtime(5.2f);
            }
            DMGameState.Instance.SetWeather(null);
        }

        /// <summary>The workshop's screens, with everything on them the first days bring.</summary>
        IEnumerator Stations()
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            DMStationScreens screens = DMStationScreens.Instance;
            DMDreamWeatherSet.Forced = LongestWeather.name;
            DMFavorSet.Forced = LongestFavor.name;
            workshop.NextStrength();
            yield return Page(new DMQuestBoardPage(workshop), "10c_quests");
            DMDreamWeatherSet.Forced = "none";
            // Not only zeros in the records.
            foreach (DMTally tally in System.Enum.GetValues(typeof(DMTally)))
            {
                DMCollection.Save.Count(tally, 128);
            }
            DMCollection.Save.mostBrought = 12400;
            DMCollection.Save.longestStreak = 12;
            yield return Page(new DMLedgerPage(workshop, () => { }, () => { }), "10d_ledger");
            DMAntiqueBook.Brought(workshop.Rules, DMAntiqueBook.All(workshop.Rules).Where((_, i) => i % 3 != 2)
                .Select(a => new DMMerchantItem(0, a.displayName, a.value, a.value, 0, 3)));
            yield return Page(new DMAntiquePage(workshop, () => { }), "10d_antiques");
            if (workshop.Rules.equipment != null)
            {
                yield return Page(new DMEquipmentPage(workshop), "10e_equipment");
            }
            DMWorkshopStation facility = FindObjectsByType<DMWorkshopStation>(FindObjectsSortMode.None).FirstOrDefault(s => s.Facility != null);
            if (facility != null)
            {
                yield return Page(new DMFacilityPage(workshop, facility.Facility), "10f_facility");
            }
            yield return Collection();
            yield return Notebook();
            var pad = new DMPadCheck();
            screens.Panel.Open(new DMQuestBoardPage(workshop));
            yield return pad.Station();
            problems += pad.Problems;
            // The dealer's carriage with all it can hold.
            DMCosmeticExchange.Luck = 100f;
            DMWorkshopSave save = workshop.DebugBook.Save;
            save.money = 1000;
            save.merchantDay = true;
            for (int i = 0; i < 9; i++)
            {
                save.items.Add(new DMStoredItem { id = save.nextItemId++, name = i % 2 == 0 ? "크리스탈 쿠페 잔" : "도자기 광대 인형", size = Vector3.one * 0.3f, massKg = 1f, fullValue = 1200, remaining = i % 3 == 0 ? 1200 : 780, cracks = i % 3, maxCracks = 3 });
            }
            workshop.DebugCommit();
            yield return new WaitForSecondsRealtime(0.5f);
            screens.Merchant.Open(workshop, workshop);
            yield return Capture("10g_merchant");
            screens.Merchant.Close();
            DMCosmeticExchange.Luck = 0f;
            save.items.Clear();
            save.merchantDay = false;
            workshop.DebugCommit();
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

        /// <summary>The mirror with some things owned and worn, the challenges, and the note for a new one.</summary>
        IEnumerator Collection()
        {
            var mirror = FindAnyObjectByType<DMCollectionMirror>();
            var note = FindAnyObjectByType<DMCollectionNote>();
            DMCosmeticDatabase all = DMCosmeticDatabase.Current;
            DMCollection.Add(all.cosmetics[0], DMCosmeticWay.Dream);
            yield return new WaitUntil(() => note.IsShowing);
            yield return new WaitForSecondsRealtime(0.2f);
            yield return Capture("10k_new_cosmetic");
            // The others quietly, without a note for each.
            for (int i = 2; i < all.cosmetics.Count; i += 2)
            {
                DMCollection.Save.owned.Add(all.cosmetics[i].name);
            }
            yield return new WaitUntil(() => !note.IsShowing);
            DMStationScreens.Instance.Open(mirror);
            foreach (DMCosmetic cosmetic in all.cosmetics.Where(DMCollection.Has))
            {
                mirror.Page.Press(cosmetic);
            }
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("10l_collection");
            mirror.Page.ShowTab(all.slots.Count);
            yield return Capture("10m_challenges");
            DMStationScreens.Instance.Close();
        }

        /// <summary>The monster notebook: nothing met, then everything it can hold on one page and a shadow beside it.</summary>
        IEnumerator Notebook()
        {
            var stand = FindAnyObjectByType<DMMonsterStand>();
            DMStationScreens.Instance.Open(stand);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("10p_notebook_empty");
            DMStationScreens.Instance.Close();
            DMMonsterPage page = DMMonsterPages.Current.pages[0];
            DMMonsterBook.CaughtBy(page, DMCaughtWhy.SeenCarrying);
            DMMonsterBook.CaughtBy(page, DMCaughtWhy.TooClose);
            DMMonsterBook.DroveOff(page);
            DMStationScreens.Instance.Open(stand);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("10q_notebook");
            DMStationScreens.Instance.Close();
        }

        IEnumerator Page(IDMStationPage page, string name)
        {
            DMStationScreens.Instance.Panel.Open(page);
            yield return Capture(name);
            DMStationScreens.Instance.Panel.Close();
        }

        /// <summary>A dream with a long list of tasks, a tool in the hand, something to look at and news.</summary>
        IEnumerator Dream()
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            const string Quest = "DMQuest_ShallowSleep";
            workshop.DebugBook.Save.reputation = 100;
            workshop.DebugBook.Save.offers[0].quest = Quest;
            workshop.DebugBook.Save.offers[0].seed = DMTaskSeed.With(workshop.Rules.questBoard.Quests.First(q => q.name == Quest), DMObjectiveKind.Defeat, DMObjectiveKind.Purify, DMObjectiveKind.Carry);
            workshop.DebugCommit();
            yield return null;
            // One wrapped cosmetic lies there.
            DMCosmeticExchange.Luck = 1000f;
            workshop.Depart(0);
            yield return new WaitUntil(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null);
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("10h_dream");
            yield return WeatherLooks();
            var pad = new DMPadCheck();
            yield return pad.Play(DMOutGameUI.Instance);
            problems += pad.Problems;
            DMWheel.Instance.Scripted = new Vector2(80f, 0f);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("10o_emotes");
            DMWheel.Instance.Scripted = null;
            yield return null;
            yield return QuickTalk();
            DMDoll doll = DMDoll.Local;
            doll.Emote.Play(doll.Emote.Set.emotes.FindIndex(e => e != null && e.loops));
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capture("10r_own_emote");
            doll.Emote.Stop();
            yield return new WaitForSecondsRealtime(0.6f);
            DMCosmeticPickup bundle = DMValuable.All.OfType<DMCosmeticPickup>().First();
            Vector3 home = bundle.transform.position;
            bundle.Body.isKinematic = true;
            bundle.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward * 1.1f, doll.ViewRotation * Quaternion.Euler(-20f, 30f, 0f));
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("10n_bundle");
            bundle.ServerPlace(home, Quaternion.identity);
            yield return WindUp(doll);
            yield return PointOut(doll);
            yield return LastStanding(doll);
            yield return Quirks(doll);
            yield return Views(doll);
            yield return Captions(doll);
            DMPurifier box = DMValuable.All.OfType<DMPurifier>().First();
            box.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward * 0.7f, doll.ViewRotation);
            yield return Tap(new DMDollInput { Interact = true });
            DMValuable scared = DMFear.Scared[0].Item;
            Vector3 place = doll.EyePosition + doll.ViewRotation * Vector3.forward * 1.4f;
            scared.Body.isKinematic = true;
            scared.Body.position = place;
            scared.transform.position = place;
            Physics.SyncTransforms();
            // With news of a cosmetic beside it.
            DMCollection.Add(DMCosmeticDatabase.Current.cosmetics[3], DMCosmeticWay.Dream);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("10i_tool_and_card");
            // The tool in the hand and a wardrobe to hide in: two lines about keys at once.
            Vector3 before = doll.transform.position;
            float facing = doll.transform.eulerAngles.y;
            DMHidingSpot wardrobe = DMHidingSpot.All[0];
            doll.OwnerTeleport(wardrobe.transform.TransformPoint(new Vector3(0f, 0.05f, wardrobe.Size.z * 0.5f + 0.6f)), wardrobe.transform.eulerAngles.y + 180f);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("10j_hide_with_tool");
            doll.OwnerTeleport(before, facing);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        /// <summary>As many sound captions as fit at once, from all sides.</summary>
        IEnumerator Captions(DMDoll doll)
        {
            bool was = DMSettings.Current.soundCaptions;
            DMSettings.Current.soundCaptions = true;
            Vector3 eye = doll.EyePosition;
            DMSounds.Play(DMSoundCue.BumpHeavy, eye - doll.transform.forward * 5f);
            DMSounds.Play(DMSoundCue.Break, eye - doll.transform.right * 5f);
            DMSounds.Play(DMSoundCue.HorseStep, eye + (doll.transform.forward + doll.transform.right) * 4f);
            DMSounds.Play(DMSoundCue.MonsterDoubt, eye + doll.transform.forward * 5f);
            yield return Capture("10v_captions");
            DMSettings.Current.soundCaptions = was;
        }

        /// <summary>The wheel of things to say, then the longest of them.</summary>
        IEnumerator QuickTalk()
        {
            DMWheel wheel = DMWheel.Instance;
            wheel.ScriptedPage = 1;
            wheel.Scripted = new Vector2(80f, 0f);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("10v_talk_wheel");
            wheel.Scripted = Vector2.zero;
            yield return null;
            wheel.Scripted = null;
            wheel.ScriptedPage = 0;
            yield return null;
            DMPhraseSet set = DMQuickTalk.Instance.Set;
            DMQuickTalk.Instance.Say(Enumerable.Range(0, set.phrases.Count).OrderByDescending(i => (set.At(i) ?? "").Length).First());
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("10w_said");
        }

        /// <summary>The longest name there is among the antiques, pointed at.</summary>
        IEnumerator PointOut(DMDoll doll)
        {
            DMValuable item = DMValuable.All.Where(v => v.CanExtract).OrderByDescending(v => v.Title.Length).First();
            Vector3 home = item.transform.position;
            Quaternion turned = item.transform.rotation;
            item.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward * 1.8f, doll.transform.rotation);
            item.Body.isKinematic = true;
            Physics.SyncTransforms();
            yield return Tap(new DMDollInput { Point = true });
            yield return Capture("10u_point");
            item.Body.isKinematic = false;
            item.ServerPlace(home, turned);
        }

        /// <summary>The last one up: the notice, a caught friend's place, and with the friend in the arms the way to the music box.</summary>
        IEnumerator LastStanding(DMDoll doll)
        {
            DMGameMode.Instance.Dolls.SpawnCottonBall(ulong.MaxValue - 1, doll.EyePosition + doll.transform.forward * 5f + doll.transform.right * 3.5f, 0f, default);
            DMLastStanding.Forced = true;
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture("10y_last_standing");
            DMLastStanding.Forced = false;
            DMCottonBall ball = DMCottonBall.Balls[0];
            Vector3 before = doll.transform.position;
            float facing = doll.transform.eulerAngles.y;
            doll.OwnerTeleport(DMExtractionZone.Instance.transform.position + doll.transform.forward * 4f, facing);
            yield return new WaitForSecondsRealtime(0.3f);
            ball.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward * 1.4f, Quaternion.identity);
            Physics.SyncTransforms();
            doll.Grab.ServerGrab(ball, ball.transform.position);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("10z_carry_friend");
            doll.Grab.ServerDropHeld();
            ball.NetworkObject.Despawn(true);
            doll.OwnerTeleport(before, facing);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        /// <summary>The widest and the narrowest view there is to choose.</summary>
        IEnumerator Views(DMDoll doll)
        {
            float was = DMSettings.Current.fieldOfView;
            foreach (float degrees in new[] { DMScreenSettings.Current.widestView, DMScreenSettings.Current.narrowestView })
            {
                DMSettings.Current.fieldOfView = degrees;
                yield return null;
                yield return Capture($"10x_view_{degrees:0}");
            }
            DMSettings.Current.fieldOfView = was;
        }

        /// <summary>One that shines in the hand (the longest card there is without a weight), another on the floor.</summary>
        IEnumerator Quirks(DMDoll doll)
        {
            DMValuable held = DMValuable.All.First(v => v.CanThrow && v.CanExtract && !v.IsScared && v.MassKg < doll.Grab.MaxLiftKg && v.GetComponent<DMQuirky>() != null);
            var quirky = held.GetComponent<DMQuirky>();
            Vector3 home = held.transform.position;
            Quaternion turned = held.transform.rotation;
            held.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward * 1.4f, doll.transform.rotation);
            doll.Grab.ServerGrab(held, held.transform.position);
            foreach (DMQuirk quirk in quirky.Set.quirks)
            {
                quirky.ServerChange(quirk);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Capture($"10w_{quirk.name.ToLowerInvariant()}");
            }
            quirky.ServerChange(null);
            doll.Grab.ServerDropHeld();
            held.ServerPlace(home, turned);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        /// <summary>Something too heavy for one on the thread, about to be thrown: the longest card, the ring and the dotted path.</summary>
        IEnumerator WindUp(DMDoll doll)
        {
            DMValuable heavy = DMValuable.All.First(v => v.CanThrow && v.CanExtract && v.MassKg > doll.Grab.MaxLiftKg);
            Vector3 home = heavy.transform.position;
            Quaternion turned = heavy.transform.rotation;
            heavy.ServerPlace(doll.transform.position + doll.transform.forward * 1.8f + Vector3.up * (heavy.Size.y * 0.5f + 0.05f), doll.transform.rotation);
            doll.Grab.ServerGrab(heavy, heavy.GetComponentInChildren<Collider>().ClosestPoint(doll.EyePosition));
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Tap(new DMDollInput { ThrowPressed = true });
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("10s_throw");
            doll.Grab.ServerDropHeld();
            heavy.ServerPlace(home, turned);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        /// <summary>The row of friends with the longest names there are: one is up, one caught. The friend here is a doll of the host's with another number.</summary>
        IEnumerator FriendsToWatch()
        {
            const ulong Standing = 901;
            var players = DMGameState.Instance.Players;
            players.Add(new DMPlayerEntry { ClientId = Standing, Name = "이름이열두글자나되는친구" });
            players.Add(new DMPlayerEntry { ClientId = Standing + 1, Name = "이름이열두글자인둘째친구" });
            players.Add(new DMPlayerEntry { ClientId = Standing + 2, Name = "셋째" });
            Transform hall = DMGameMode.Instance.Generator.transform;
            var prefab = Unity.Netcode.NetworkManager.Singleton.NetworkConfig.Prefabs.Prefabs.First(p => p.Prefab.GetComponent<DMDoll>() != null).Prefab;
            var friend = Instantiate(prefab, hall.TransformPoint(new Vector3(0f, 0.05f, 0.5f)), hall.rotation).GetComponent<Unity.Netcode.NetworkObject>();
            friend.SpawnWithOwnership(Standing, true);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("11c_friends_to_watch");
            DMViewCamera.Instance.Spectator.Turn(1);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("11d_friends_screen");
            DMViewCamera.Instance.Spectator.GoHome();
            friend.Despawn(true);
            while (players.Count > 1)
            {
                players.RemoveAt(players.Count - 1);
            }
        }

        static IEnumerator Tap(DMDollInput input)
        {
            DMDoll.Local.ScriptedInput = input;
            yield return null;
            DMDoll.Local.ScriptedInput = new DMDollInput();
            yield return null;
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

        IEnumerator Shot(DMOutGameUI ui, DMOutGameScreen screen, string name)
        {
            ui.Show(screen);
            yield return Capture(name);
        }

        IEnumerator Capture(string name)
        {
            // What comes in has to be there (UI_Motion.uss), and two frames: one to lay out, one to draw.
            yield return new WaitForSecondsRealtime(0.4f);
            yield return null;
            yield return new WaitForEndOfFrame();
            yield return null;
            problems += DMLayoutCheck.Look(name);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return new WaitForSecondsRealtime(0.3f);
        }
    }
}
