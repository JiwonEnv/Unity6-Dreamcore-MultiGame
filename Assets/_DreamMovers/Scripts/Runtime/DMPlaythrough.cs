using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// -dmplaythrough=FOLDER (dev builds and the editor only): plays a whole solo run by itself, from the main menu
    /// through the waiting room and the workshop into dreams and back, and quits (exit code 1 when something did not
    /// happen). First round: break one antique, turn one, deliver until the task is done, feel the dream stir, leave
    /// through the escape point. Second round: let the dream wake up, then sell to the merchant and repair. Third round:
    /// fail once more without a coin, and still go on. A screenshot of every step goes to FOLDER.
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
            // Keep the clothes it picks out of the player's own settings.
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

            yield return EnterWorkshop();
            if (failures == 0)
            {
                yield return LookAround();
                // Known well enough for the quest with a monster to drive off.
                DMWorkshop.Instance.DebugBook.Save.reputation = 20;
                yield return EnterDream("DMQuest_ShallowSleep");
            }
            if (failures == 0)
            {
                yield return WinRound();
                yield return BackToWorkshop("after_success");
                Check(DMWorkshop.Instance.Items.Count > 0, "loot_is_in_the_store", $"{DMWorkshop.Instance.Items.Count} items");
                yield return CaptureStore();
            }
            if (failures == 0)
            {
                yield return TakeAlong();
                yield return EnterDream("DMQuest_StainedManor");
                yield return Capture("stained_manor");
                yield return UseEquipment();
                yield return LoseRound("result_failure");
                Check(Stock(Gear<DMCartEffect>()) == 1 && Stock(Gear<DMLampEffect>()) == 1, "failure_leaves_the_equipment");
                yield return BackToWorkshop("after_failure");
            }
            if (failures == 0)
            {
                yield return SellAndRepair();
                DMWorkshop.Instance.DebugBook.Save.money = 0;
                TakeOldThings();
                yield return EnterDream("DMQuest_QuietManor");
                yield return UseOldMop();
                yield return LoseRound("result_without_a_coin");
                Check(Stock(Old("OldSlingshot")) == 0 && DMWorkshop.Instance.PiecesOf(Goods[Old("OldMop")]).Single() == 2, "old_things_wear_out");
                yield return BackToWorkshop("without_a_coin");
                Check(DMWorkshop.Instance.Status.Started && DMWorkshop.Instance.Money == 0, "the_run_goes_on");
            }
            Debug.Log($"[DMPlay] {(failures == 0 ? "ALL PASS" : failures + " FAILED")}");
            Application.Quit(failures == 0 ? 0 : 1);
        }

        IEnumerator EnterWorkshop()
        {
            yield return WaitFor(() => DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null, 60f);
            Check(DMDoll.Local != null, "waiting_room");
            if (DMDoll.Local == null)
            {
                yield break;
            }
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("waiting_room");
            DMDoll.Local.ServerInteract();
            yield return WaitFor(WorkshopReady, 60f);
            Check(WorkshopReady(), "workshop");
        }

        static bool WorkshopReady() => DMRoomFlow.InWorkshop && DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen
            && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null;

        /// <summary>Every station of the workshop: its prompt from the spot in front of it, then its screen.</summary>
        IEnumerator LookAround()
        {
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("workshop");
            foreach (DMWorkshopStation station in FindObjectsByType<DMWorkshopStation>(FindObjectsSortMode.InstanceID))
            {
                string name = station.Facility != null ? station.Facility.name : station.Kind.ToString();
                yield return StandAt(station);
                yield return Capture("at_" + name);
                if (station.Kind == DMStationKind.Merchant)
                {
                    continue;
                }
                yield return Press();
                Check(DMStationScreens.Instance.Panel.IsOpen, "opens_" + name);
                yield return Capture("screen_" + name);
                DMStationScreens.Instance.Close();
            }
        }

        IEnumerator StandAt(DMWorkshopStation station)
        {
            Vector3 to = station.transform.position - station.Interactable.Front;
            DMDoll.Local.OwnerTeleport(station.Interactable.Front + Vector3.up * 0.05f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            DMDoll.Local.OwnerSetPitch(0f);
            yield return new WaitForSecondsRealtime(0.4f);
            Check(DMInteractable.InReach(DMDoll.Local) == station.Interactable, "reach_" + station.name);
        }

        static IEnumerator Press()
        {
            DMDoll.Local.ScriptedInput = new DMDollInput { Interact = true };
            yield return null;
            DMDoll.Local.ScriptedInput = new DMDollInput();
            yield return new WaitForSecondsRealtime(0.3f);
        }

        IEnumerator CaptureStore()
        {
            DMStorageDisplay store = FindFirstObjectByType<DMStorageDisplay>();
            Check(store.ShownCount == DMWorkshop.Instance.Items.Count, "store_shows_every_item");
            DMDoll.Local.OwnerTeleport(store.transform.position + new Vector3(0.6f, 0.05f, -2.4f), -10f);
            DMDoll.Local.OwnerSetPitch(25f);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("store_room");
        }

        static List<DMEquipmentData> Goods => DMWorkshop.Instance.Rules.equipment.items;

        static int Gear<T>() where T : DMEquipmentEffect => Goods.FindIndex(g => g.effect is T);

        static int Shelf(int item) => ((DMEquipmentPage)DMStationScreens.Instance.Panel.Page).CardOf(item);

        static int Old(string key) => Goods.FindIndex(g => g.name == "DMEquipment_" + key);

        static void TakeOldThings()
        {
            ulong me = DMDoll.Local.OwnerClientId;
            for (int slot = 0; slot < DMLoadout.Slots; slot++)
            {
                int item = DMLoadouts.Instance.Of(me)[slot];
                if (item >= 0)
                {
                    DMLoadouts.Instance.ServerToggle(me, item);
                }
            }
            DMLoadouts.Instance.ServerToggle(me, Old("OldMop"));
            DMLoadouts.Instance.ServerToggle(me, Old("OldSlingshot"));
        }

        IEnumerator UseOldMop()
        {
            Transform start = DMGameMode.Instance.Generator.transform;
            DMDoll.Local.OwnerTeleport(start.TransformPoint(new Vector3(0f, 0.05f, 0.2f)), start.eulerAngles.y);
            DMDoll.Local.OwnerSetPitch(20f);
            yield return new WaitForSeconds(0.3f);
            int before = DMValuable.All.Count(v => v is DMMop);
            yield return UseSlot(1);
            Check(DMValuable.All.Count(v => v is DMMop) == before + 1, "own_mop_stands_there");
            yield return Capture("own_mop");
        }

        static int Stock(int item) => DMWorkshop.Instance.CountOf(Goods[item]);

        static void AddToStock(int item)
        {
            DMWorkshop.Instance.DebugBook.Save.equipment.Add(new DMSavedEquipment { key = Goods[item].name, count = 1 });
            DMWorkshop.Instance.DebugCommit();
        }

        /// <summary>A lamp and a cart from the shelf, with its own buttons.</summary>
        IEnumerator TakeAlong()
        {
            AddToStock(Gear<DMLampEffect>());
            AddToStock(Gear<DMCartEffect>());
            yield return StandAt(FindObjectsByType<DMWorkshopStation>(FindObjectsSortMode.InstanceID).First(s => s.Kind == DMStationKind.Equipment));
            yield return Press();
            DMStationScreens.Instance.Panel.Page.PressSecond(Shelf(Gear<DMLampEffect>()));
            DMStationScreens.Instance.Panel.Page.PressSecond(Shelf(Gear<DMCartEffect>()));
            yield return new WaitForSecondsRealtime(0.3f);
            Check(DMDoll.Local.Equipment.Find<DMLampEffect>() != null && DMDoll.Local.Equipment.Find<DMCartEffect>() != null, "take_equipment_along");
            yield return Capture("equipment_taken");
            DMStationScreens.Instance.Close();
        }

        static IEnumerator UseSlot(int slot)
        {
            DMDoll.Local.ScriptedInput = new DMDollInput { UseSlot = slot };
            yield return null;
            DMDoll.Local.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(0.6f);
        }

        IEnumerator UseEquipment()
        {
            DMDoll doll = DMDoll.Local;
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            Transform start = DMGameMode.Instance.Generator.transform;
            doll.OwnerTeleport(start.TransformPoint(new Vector3(0f, 0.05f, 0.2f)), start.eulerAngles.y);
            doll.OwnerSetPitch(15f);
            yield return new WaitForSeconds(0.3f);
            int lamp = doll.Equipment.Item(0).effect is DMLampEffect ? 1 : 2;
            yield return UseSlot(lamp);
            Check(doll.GetComponent<DMDollLamp>().IsShining, "lamp_shines");
            yield return Capture("lamp");
            yield return UseSlot(3 - lamp);
            DMCart cart = DMValuable.All.OfType<DMCart>().FirstOrDefault();
            Check(cart != null, "cart_stands_there");
            if (cart != null)
            {
                DMValuable load = DMValuable.All.Where(v => v.CanExtract && v.MassKg <= 1f).First();
                load.Body.linearVelocity = Vector3.zero;
                load.Body.position = cart.transform.position + Vector3.up * 0.3f;
                load.transform.position = load.Body.position;
                Physics.SyncTransforms();
                yield return new WaitForSeconds(0.6f);
                Check(cart.LoadCount == 1, "cart_holds_the_load");
                yield return Capture("cart");
            }
            AddToStock(Gear<DMDecoyEffect>());
            DMLoadouts.Instance.ServerToggle(doll.OwnerClientId, Gear<DMLampEffect>());
            DMLoadouts.Instance.ServerToggle(doll.OwnerClientId, Gear<DMDecoyEffect>());
            yield return UseSlot(lamp);
            Check(FindFirstObjectByType<DMDecoy>() != null, "decoy_is_thrown");
            yield return Capture("decoy");
        }

        IEnumerator SellAndRepair()
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            Check(workshop.Status.MerchantHere, "merchant_comes_after_two_rounds");
            DMWorkshopStation[] stations = FindObjectsByType<DMWorkshopStation>(FindObjectsSortMode.InstanceID);
            DMWorkshopStation window = stations.First(s => s.Kind == DMStationKind.Merchant);
            yield return StandAt(window);
            yield return Capture("merchant_at_the_window");
            yield return Press();
            DMMerchantView view = DMStationScreens.Instance.Merchant;
            Check(view.IsOpen, "merchant_screen");
            foreach (DMMerchantItem item in workshop.Items)
            {
                view.SetSelected(item.Id, true);
            }
            yield return null;
            yield return Capture("merchant_screen");
            int before = workshop.Money;
            int price = view.SelectedTotal;
            view.SellSelected();
            yield return new WaitForSecondsRealtime(0.3f);
            Check(workshop.Money == before + price && workshop.Items.Count == 0, "sell_everything", $"{before} + {price} = {workshop.Money}");
            yield return Capture("merchant_sold");
            DMStationScreens.Instance.Close();

            // Enough for one repair and the bill, whatever the antiques brought.
            workshop.DebugBook.Save.money = Mathf.Max(workshop.Money, 6000);
            workshop.DebugCommit();
            DMWorkshopStation dispatch = stations.First(s => s.Kind == DMStationKind.Facility && s.Facility == workshop.Rules.facilities[1]);
            yield return StandAt(dispatch);
            yield return Press();
            DMStationScreens.Instance.Panel.Page.Press(0);
            yield return new WaitForSecondsRealtime(0.3f);
            Check(workshop.LevelOf(dispatch.Facility) == 1, "repair");
            yield return Capture("repaired");
            DMStationScreens.Instance.Close();
        }

        /// <summary>Hangs this quest on the board first, so every run plays the same ones.</summary>
        IEnumerator EnterDream(string quest)
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            workshop.DebugBook.Save.offers[0].quest = quest;
            workshop.DebugCommit();
            yield return null;
            Check(workshop.Depart(0), "depart_" + quest);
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
            DMValuable fragile = DMValuable.All.Where(v => v.MassKg <= 1f && v.ShowsPrice && !v.IsSturdy).OrderBy(v => v.CurrentValue).First();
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
            yield return DriveOff();
            // Deliver until the list is done; one antique at least, for the store.
            Transform start = DMGameMode.Instance.Generator.transform;
            for (int i = 0; i < 12 && (!State.EscapeOpen || State.CollectedValue == 0); i++)
            {
                DMValuable item = DMValuable.All.FirstOrDefault(v => State.Wants(v) && !v.IsExtracted);
                if (item == null && State.CollectedValue == 0)
                {
                    item = DMValuable.All.Where(v => v.CanExtract && v.MassKg <= 5f).OrderByDescending(v => v.CurrentValue).First();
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
            Check(InState(DMRoundState.Playing), "round_waits_for_the_doll");
            Check(!State.HasTimeLimit && DMDreamStir.Instance.StirCount == 0, "no_time_limit");
            DMDreamStir.Instance.ServerStir();
            yield return new WaitForSeconds(0.5f);
            Check(!DMDreamStir.Instance.IsStirring && Physics.gravity.x == 0f && Physics.gravity.z == 0f, "nothing_tilts");
            doll.OwnerTeleport(start.TransformPoint(new Vector3(0f, 0.05f, -2f)), start.eulerAngles.y + 180f);
            yield return WaitFor(() => !InState(DMRoundState.Playing), 5f);
            Check(InState(DMRoundState.Success), "escape_wins", $"state {State.RoundState}");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("result_success");
        }

        /// <summary>The weapon taken and swung with the buttons, the blows that follow on the server.</summary>
        IEnumerator DriveOff()
        {
            DMDoll doll = DMDoll.Local;
            Check(State.TryGetObjective(DMObjectiveKind.Defeat, out DMObjectiveProgress line), "a_monster_to_drive_off");
            Transform start = DMGameMode.Instance.Generator.transform;
            doll.OwnerTeleport(start.TransformPoint(new Vector3(-1.6f, 0.05f, -0.9f)), start.eulerAngles.y - 90f);
            doll.OwnerSetPitch(30f);
            yield return new WaitForSeconds(0.5f);
            yield return Capture("weapons");
            for (int i = 0; i < DMMonster.All.Count && i < 2; i++)
            {
                DMMonster monster = DMMonster.All[i];
                bool ranged = i > 0;
                DMWeapon weapon = DMValuable.All.OfType<DMWeapon>().First(w => w is DMRangedWeapon == ranged);
                yield return DMFightCheck.StandBefore(doll, monster, ranged ? 5f : 1.6f);
                weapon.transform.SetPositionAndRotation(doll.EyePosition + doll.ViewRotation * Vector3.forward * 0.7f, doll.ViewRotation);
                weapon.Body.position = weapon.transform.position;
                Physics.SyncTransforms();
                doll.ScriptedInput = new DMDollInput { GrabPressed = true };
                yield return null;
                doll.ScriptedInput = new DMDollInput { GrabReleased = true };
                yield return null;
                doll.ScriptedInput = new DMDollInput();
                yield return new WaitForSeconds(0.4f);
                Check(doll.Grab.HeldValuable == weapon, "weapon_in_hand", weapon.DisplayName);
                yield return Capture($"weapon_{i}");
                doll.ScriptedInput = new DMDollInput { GrabPressed = true };
                yield return null;
                doll.ScriptedInput = new DMDollInput();
                // In the middle of the swing, right across the crosshair.
                yield return new WaitForSeconds(weapon.Data is DMMeleeWeaponData needle ? needle.windupSeconds + needle.swingSeconds * 0.45f : 0.1f);
                yield return Capture($"strike_{i}");
                if (ranged)
                {
                    yield return DrawAndShoot(doll);
                }
                yield return new WaitForSeconds(DMFightCheck.SecondsToLand(weapon));
                Check(monster.Health.Left < monster.Health.Max, "blow_lands", $"{monster.name} {monster.Health.Left} of {monster.Health.Max}");
                yield return new WaitForSeconds(weapon.Data.cooldown);
                yield return DMFightCheck.StrikeUntilGone(doll, monster);
                yield return Capture($"gone_{i}");
                Check(monster.Health.IsDefeated, "monster_gone", monster.name);
                if (ranged)
                {
                    yield return RunOut(doll);
                }
                doll.ScriptedInput = new DMDollInput { Interact = true };
                yield return null;
                doll.ScriptedInput = new DMDollInput();
                yield return new WaitForSeconds(0.3f);
                Check(doll.Grab.HeldValuable == null, "weapon_put_down");
            }
            Check(State.TryGetObjective(DMObjectiveKind.Defeat, out line) && line.IsComplete, "monster_task_done", line.Label.ToString());
        }

        /// <summary>Drawn half and all the way, then let go, with the button; after that the last buttons one by one on the counter.</summary>
        IEnumerator DrawAndShoot(DMDoll doll)
        {
            var data = (DMRangedWeaponData)((DMWeapon)doll.Grab.HeldTool).Data;
            yield return new WaitForSeconds(data.drawSeconds * 0.4f);
            yield return Capture("draw_half");
            yield return new WaitForSeconds(data.drawSeconds);
            yield return Capture("draw_full");
            int shots = State.ShotsLeft;
            doll.ScriptedInput = new DMDollInput { GrabReleased = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            Check(State.ShotsLeft == shots - 1, "button_shot", $"{State.ShotsLeft} of {State.ShotsTotal} left");
            yield return Capture("shot");
        }

        /// <summary>What the screen says with few and with no buttons left.</summary>
        IEnumerator RunOut(DMDoll doll)
        {
            while (State.ShotsLeft > 0)
            {
                doll.Grab.ServerUseTool(doll.ViewRotation * new Vector3(0.3f, 0.1f, 1f));
                yield return new WaitForSeconds(0.45f);
                if (State.ShotsLeft == 3)
                {
                    yield return Capture("few_left");
                }
            }
            doll.ScriptedInput = new DMDollInput { GrabPressed = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput { GrabReleased = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            yield return Capture("none_left");
        }

        IEnumerator LoseRound(string shotName)
        {
            Check(!State.EscapeOpen && State.CollectedValue == 0, "round_starts_fresh");
            State.DebugLimitTime(2f);
            yield return WaitFor(() => !InState(DMRoundState.Playing), 10f);
            Check(InState(DMRoundState.Failed), "time_out_fails", $"state {State.RoundState}");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture(shotName);
        }

        IEnumerator BackToWorkshop(string name)
        {
            yield return WaitFor(WorkshopReady, 40f);
            Check(WorkshopReady(), "back_in_workshop_" + name);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("workshop_" + name);
        }
    }
}
