using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers
{
    /// <summary>
    /// Two-process network check (dev builds and the editor only), started with -dmnettest on both a host (-dmhost) and
    /// a client (-dmclient). The client joins in the waiting room; the host starts the dream once both dolls are there,
    /// freezes the monsters, puts both dolls next to a heavy antique and grabs it; the client's own script aims and grabs
    /// too. Two holders must lift what one cannot. Then both go back to the waiting room, the client drops out and comes
    /// back (same clothes and name), and the host closes the room while the next dream loads; both can then play alone. With -dmkick on both the host sends the client
    /// away instead. With -dmfakevoice on both, each must hear the other's tone (needs a sound device: not -batchmode).
    /// Both sides log "[DMNetTest] PASS/FAIL" lines and their layout hash, then quit (exit code 1 on any failure).
    /// </summary>
    public class DMNetSmokeTest : MonoBehaviour
    {
        int failures;
        DMValuable heavy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfAsked()
        {
            if (DMArgs.Has("dmnettest"))
            {
                // The run starts in the menu scene and moves to the game scene: keep the checker alive across it.
                DontDestroyOnLoad(new GameObject("DM Net Smoke Test").AddComponent<DMNetSmokeTest>().gameObject);
            }
            if (DMArgs.TryGet("dmshot=", out string path))
            {
                var shot = new GameObject("DM Shot").AddComponent<DMNetSmokeTest>();
                DontDestroyOnLoad(shot.gameObject);
                shot.StartCoroutine(TakeShot(path));
            }
        }

        /// <summary>-dmshot=PATH: once the round runs, look at the nearest antique, save a screenshot and quit.</summary>
        static IEnumerator TakeShot(string path)
        {
            yield return WaitFor(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null, 60f);
            DMDoll doll = DMDoll.Local;
            DMValuable item = DMValuable.All.OrderBy(v => (v.transform.position - doll.transform.position).sqrMagnitude).FirstOrDefault();
            if (doll != null && item != null)
            {
                foreach (DMMonster monster in DMMonster.All)
                {
                    monster.ThinkPaused = true;
                }
                Vector3 toward = item.transform.position - doll.transform.position;
                toward.y = 0f;
                doll.OwnerTeleport(item.transform.position - toward.normalized * 1.6f + Vector3.up * 0.05f, Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg);
                doll.OwnerSetPitch(20f);
            }
            yield return new WaitForSeconds(2f);
            ScreenCapture.CaptureScreenshot(path);
            yield return new WaitForSeconds(1f);
            Application.Quit(0);
        }

        void Check(bool passed, string name, string detail = "")
        {
            failures += passed ? 0 : 1;
            Debug.Log($"[DMNetTest] {(passed ? "PASS" : "FAIL")} {name}{(string.IsNullOrEmpty(detail) ? "" : ": " + detail)}");
        }

        IEnumerator Start()
        {
            if (!DMArgs.Has("dmnettest"))
            {
                yield break;
            }
            // Its own new files every time, also with -dmprofile: the workshop starts empty (a save left by the last run
            // counts as already repaired and bought), and the player's real settings and save are never touched.
            DMSettings.PathOverride = System.IO.Path.Combine(Application.temporaryCachePath, $"settings_nettest_{System.Guid.NewGuid():N}.json");
            DMSettings.Reload();
            // Nothing lies in a dream or the carriage by chance.
            DMCosmeticExchange.Luck = 0f;
            // Both in the same clothes, so the checks below see real changes, not last run's values.
            DMSettings.Current.SetLook(FirstLook);
            DMSettings.Current.voiceMode = DMVoiceMode.AlwaysOn;
            // Nobody at this computer has to listen to it.
            DMSettings.Current.masterVolume = 0f;
            DMSettings.Current.Apply();
            yield return new WaitUntil(() => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening);
            yield return NetworkManager.Singleton.IsServer ? RunHost() : RunClient();
            Debug.Log($"[DMNetTest] {(failures == 0 ? "ALL PASSED" : "FAILED")}, {failures} failure(s)");
            yield return new WaitForSeconds(1f);
            Application.Quit(failures == 0 ? 0 : 1);
        }

        static IEnumerator WaitFor(System.Func<bool> condition, float timeout)
        {
            float until = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }
        }

        /// <summary>With the pretend microphones: the other player's tone comes out here.</summary>
        IEnumerator CheckHears(ulong clientId, string name)
        {
            if (!DMArgs.Has("dmfakevoice"))
            {
                yield break;
            }
            yield return WaitFor(() => DMVoiceChat.Instance != null && DMVoiceChat.Instance.IsSpeaking(clientId), 10f);
            Check(DMVoiceChat.Instance != null && DMVoiceChat.Instance.IsSpeaking(clientId), name);
        }

        /// <summary>The settings' microphone test: heard here, not sent, and the voice goes on afterwards.</summary>
        IEnumerator TryMicrophone()
        {
            ulong me = NetworkManager.Singleton.LocalClientId;
            var test = new DMMicTest();
            test.Start();
            yield return new WaitForSeconds(0.6f);
            Check(test.Loudness > 0f && !DMVoiceChat.Instance.IsSpeaking(me), "microphone_test_is_not_sent", $"loudness {test.Loudness:0.000}");
            test.Stop();
            yield return WaitFor(() => DMVoiceChat.Instance.IsSpeaking(me), 5f);
            Check(DMVoiceChat.Instance.IsSpeaking(me), "voice_goes_on_after_the_test");
        }

        /// <summary>A monster says what the client just said; both have to hear it.</summary>
        IEnumerator SpeakAsClient()
        {
            if (!DMArgs.Has("dmfakevoice"))
            {
                yield break;
            }
            ulong client = RemoteDoll.OwnerClientId;
            DMVoiceMemory memory = DMVoiceKeeper.Instance.Memory;
            yield return WaitFor(() => memory.CountOf(client) > 0, 10f);
            Check(memory.CountOf(client) > 0, "host_kept_clients_words");
            DMVoiceClip clip = memory.Take(client, 0f);
            if (clip == null)
            {
                yield break;
            }
            DMMonster monster = DMMonster.All[0];
            monster.ServerPlace(RemoteDoll.transform.position + RemoteDoll.transform.right * 3f, 0f);
            bool heard = false;
            float startedAt = Time.time;
            for (int i = 0; i < clip.Pieces.Count; i++)
            {
                while (Time.time - startedAt < clip.Pieces[i].At)
                {
                    yield return null;
                }
                DMVoiceChat.Instance.SpeakAs(monster, client, (ushort)(i + 1), clip.Pieces[i]);
                heard |= DMVoiceChat.Instance.IsSpeaking(monster);
            }
            Check(heard, "host_hears_monster_with_clients_voice", $"{clip.Seconds:0.0} s, {clip.Pieces.Count} pieces");
        }

        /// <summary>-dmnetshots=FOLDER: what only shows with a second player (who is speaking, the people on the pause screen).</summary>
        static IEnumerator Shots()
        {
            if (!DMArgs.TryGet("dmnetshots=", out string folder) || DMOutGameUI.Instance == null)
            {
                yield break;
            }
            System.IO.Directory.CreateDirectory(folder);
            yield return Shot(folder, "01_speaking");
            DMOutGameUI.Instance.OpenPause();
            yield return Shot(folder, "02_pause_people");
            DMOutGameUI.Instance.Show(DMOutGameScreen.None);
        }

        static IEnumerator Shot(string folder, string name)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, name + ".png"));
            yield return new WaitForSecondsRealtime(0.3f);
        }

        static IEnumerable<DMToy> Toys => DMValuable.All.OfType<DMToy>();
        static DMDoll RemoteDoll => DMDoll.All.FirstOrDefault(d => !d.IsOwner);

        static DMNameTags Tags => FindAnyObjectByType<DMNameTags>();

        const int WorkshopMoney = 5000;
        const float TossMeters = 5f;
        static readonly DMLook FirstLook = new DMLook(1, 1, 0);
        static readonly DMLook ClientLook = new DMLook(2, 3, 1, default(DMWornCosmetics).With(0, 1));
        const string ClientName = "새 이름";

        static bool Wears(ulong clientId, DMLook look, string name = null) => DMGameState.Instance != null
            && DMGameState.Instance.TryGetPlayer(clientId, out DMPlayerEntry entry) && entry.Look.Equals(look) && (name == null || entry.Name.ToString() == name);

        IEnumerator RunHost()
        {
            NetworkManager net = NetworkManager.Singleton;
            // The client comes in while the host waits in the waiting room; the client changes clothes, then the host starts the dream.
            yield return WaitFor(() => DMWaitingRoom.Instance != null && RemoteDoll != null && DMDoll.Local != null, 90f);
            Check(DMWaitingRoom.Instance != null && RemoteDoll != null, "host_sees_client_in_waiting_room", $"{net.ConnectedClientsIds.Count} clients connected");
            // The client changes clothes and its name at the wardrobe: the host sees it.
            yield return WaitFor(() => RemoteDoll != null && Wears(RemoteDoll.OwnerClientId, ClientLook, ClientName), 20f);
            Check(RemoteDoll != null && Wears(RemoteDoll.OwnerClientId, ClientLook, ClientName), "host_sees_client_clothes_and_name");
            // Face to face: the name is over the friend's head.
            if (RemoteDoll != null)
            {
                Vector3 away = DMDoll.Local.transform.position - RemoteDoll.transform.position;
                away.y = 0f;
                away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
                DMDoll.Local.OwnerTeleport(RemoteDoll.transform.position + away * 2f, Mathf.Atan2(-away.x, -away.z) * Mathf.Rad2Deg);
                yield return WaitFor(() => Tags != null && Tags.ShownCount == 1, 5f);
                Check(Tags != null && Tags.ShownCount == 1, "host_sees_client_name_over_head");
                if (DMArgs.TryGet("dmnetshots=", out string folder))
                {
                    System.IO.Directory.CreateDirectory(folder);
                    yield return Shot(folder, "00_name_over_head");
                }
            }
            yield return WaitFor(() => DMWaitingRoom.Instance.CanStart, 10f);
            // The client sees its own doll a moment after the host spawns it: let it log its waiting room check first.
            yield return new WaitForSeconds(2f);
            Check(DMRoomFlow.EnterWorkshop(), "host_opens_workshop");
            yield return WaitFor(() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && RemoteDoll != null && DMWorkshop.Instance.IsOpen, 60f);
            Check(DMRoomFlow.InWorkshop && RemoteDoll != null, "both_in_workshop");
            // Money to repair with; the client presses the button.
            DMWorkshop workshop = DMWorkshop.Instance;
            workshop.DebugBook.Save.money = WorkshopMoney;
            workshop.DebugCommit();
            yield return WaitFor(() => workshop.LevelOf(workshop.Rules.facilities[0]) == 1, 20f);
            Check(workshop.LevelOf(workshop.Rules.facilities[0]) == 1, "client_repairs_workbench");
            // The client then buys the first thing the repair opened, and tries one that is still locked.
            DMEquipmentData bought = JustOpened(workshop);
            yield return WaitFor(() => workshop.CountOf(bought) == 1, 10f);
            Check(workshop.CountOf(bought) == 1 && workshop.Money == WorkshopMoney - workshop.Rules.facilities[0].levels[0].cost - bought.price,
                "client_buys_equipment", $"money {workshop.Money}");
            // Found by one, everyone's: each keeps it in a collection of their own.
            DMCosmeticExchange.Instance.ServerGive(DMCosmeticDatabase.Current.Find(2), DMCosmeticWay.Dream);
            yield return WaitFor(() => DMCollection.Has(DMCosmeticDatabase.Current.Find(2)), 5f);
            Check(DMCollection.Count == 1, "host_collects_what_was_found", $"{DMCollection.Count}");
            // A lamp for the client to take along.
            DMEquipmentData lamp = Lamp(workshop);
            if (workshop.CountOf(lamp) == 0)
            {
                workshop.DebugBook.Save.equipment.Add(new DMSavedEquipment { key = lamp.name, count = 1 });
                workshop.DebugCommit();
            }
            int lampIndex = workshop.Rules.equipment.items.IndexOf(lamp);
            yield return WaitFor(() => DMLoadouts.Instance.TakenOf(lampIndex) == 1, 10f);
            Check(DMLoadouts.Instance.Carries(RemoteDoll.OwnerClientId, lampIndex), "client_takes_lamp_along");
            // The client's throw, as the basket reports it.
            DMTossBoard.Instance.ServerScore(RemoteDoll.OwnerClientId, TossMeters, Toys.First().Settings);
            var people = FindAnyObjectByType<DMPeopleBoard>();
            if (people != null)
            {
                people.Interactable.Use();
                Check(people.IsOpen && DMStationScreens.IsAnyOpen, "people_board_opens");
                if (DMArgs.TryGet("dmnetshots=", out string shots))
                {
                    yield return Shot(shots, "03_people_board");
                }
                DMStationScreens.Instance.Close();
                Check(!people.IsOpen && !DMStationScreens.IsAnyOpen, "people_board_closes");
            }
            yield return new WaitForSeconds(2f);
            Check(workshop.Depart(0), "host_starts_quest");
            yield return WaitFor(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing
                && RemoteDoll != null && DMDoll.Local != null, 90f);
            DMGameState state = DMGameState.Instance;
            Check(state != null && state.RoundState == DMRoundState.Playing, "host_round_playing");
            Check(RemoteDoll != null, "host_sees_client_doll", $"{net.ConnectedClientsIds.Count} clients connected");
            if (RemoteDoll == null || DMDoll.Local == null)
            {
                yield break;
            }
            Debug.Log($"[DMNetTest] host layout seed {DMGameMode.Instance.Generator.Seed} hash {DMGameMode.Instance.Generator.LayoutHash:x8}");
            Check(state.Objectives.Count >= 2 && state.Objectives[0].Target > 0, "quest_sets_tasks", $"{state.Objectives.Count} tasks, first {state.Objectives[0].Label}");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }

            // The heaviest one-piece job: needs two holders (more than 20 kg).
            heavy = DMValuable.All.Where(v => !(v is DMCottonBall) && v.CanExtract && v.MassKg > 20f).OrderBy(v => v.MassKg).First();
            Transform origin = DMGameMode.Instance.Generator.transform;
            Vector3 itemAt = origin.TransformPoint(new Vector3(0f, heavy.Size.y * 0.5f + 0.02f, 2f));
            heavy.Body.linearVelocity = Vector3.zero;
            heavy.Body.angularVelocity = Vector3.zero;
            heavy.transform.SetPositionAndRotation(itemAt, origin.rotation);
            heavy.Body.position = itemAt;
            Physics.SyncTransforms();

            // Host doll on the left, client doll on the right, both two meters back and facing it.
            DMDoll.Local.OwnerTeleport(origin.TransformPoint(new Vector3(-0.8f, 0.05f, 0f)), origin.eulerAngles.y);
            RemoteDoll.ServerTeleport(origin.TransformPoint(new Vector3(0.8f, 0.05f, 0f)), origin.eulerAngles.y);
            yield return new WaitForSeconds(2f);
            Vector3 clientAt = RemoteDoll.transform.position;
            Check(Vector3.Distance(clientAt, origin.TransformPoint(new Vector3(0.8f, 0.05f, 0f))) < 0.3f, "client_movement_syncs_to_host", $"client doll at {clientAt}");

            var friendsLamp = RemoteDoll.GetComponent<DMDollLamp>();
            yield return WaitFor(() => friendsLamp.IsShining, 10f);
            Check(friendsLamp.IsShining, "host_sees_client_lamp");
            if (DMArgs.TryGet("dmnetshots=", out string lampShots))
            {
                float facing = origin.eulerAngles.y;
                DMDoll.Local.OwnerTeleport(DMDoll.Local.transform.position, facing + 60f);
                yield return Shot(lampShots, "04_friends_lamp");
                DMDoll.Local.OwnerTeleport(DMDoll.Local.transform.position, facing);
            }

            yield return WaitFor(() => RemoteDoll.Pointer.Pointed != null, 10f);
            Check(RemoteDoll.Pointer.Pointed != null && RemoteDoll.Pointer.Pointed.Name == heavy.Title, "host_sees_what_client_points_at", RemoteDoll.Pointer.Pointed?.Name ?? "nothing");
            for (int i = 0; i < 20 && DMLearning.Level(DMTrick.Striking) == 0; i++)
            {
                DMLearning.Saw(DMTrick.Striking, itemAt);
            }
            yield return CheckHears(RemoteDoll.OwnerClientId, "host_hears_client");
            yield return SpeakAsClient();
            yield return Shots();
            bool pinged = DMConnectionWatch.Instance.TryGetPing(RemoteDoll.OwnerClientId, out int ping);
            Check(pinged, "host_knows_client_ping", $"{ping} ms");

            // Host alone first.
            float startY = heavy.transform.position.y;
            Vector3 point = heavy.GetComponentInChildren<Collider>().ClosestPoint(DMDoll.Local.EyePosition);
            Check(DMDoll.Local.Grab.ServerGrab(heavy, point), "host_grabs_heavy");
            DMDoll.Local.OwnerSetPitch(-25f);
            // The client grabs on its own once it sees the item next to it; wait for that.
            yield return WaitFor(() => heavy.NumHolders >= 2, 15f);
            Check(heavy.NumHolders == 2, "two_holders", $"{heavy.NumHolders} holding {heavy.DisplayName} ({heavy.MassKg} kg)");
            yield return new WaitForSeconds(2.5f);
            float rise = heavy.transform.position.y - startY;
            Check(rise > 0.3f, "two_dolls_lift_heavy", $"rose {rise:0.00} m");

            // Let go, give the client time to log, then everyone back to the waiting room.
            DMDoll.Local.Grab.ServerDropHeld();
            yield return ClientMops();
            yield return new WaitForSeconds(3f);
            foreach (DMDoll doll in new List<DMDoll>(DMDoll.All))
            {
                doll.Down();
            }
            yield return WaitFor(() => workshop.LastRound.IsSet, 5f);
            Check(workshop.LastRound.IsSet && !workshop.LastRound.Success && workshop.LastRound.RepairFee == workshop.Rules.repairFee, "failed_round_is_settled", $"money {workshop.Money}");
            yield return WaitFor(() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && RemoteDoll != null && DMDoll.Local != null, 45f);
            Check(DMRoomFlow.InWorkshop && RemoteDoll != null && DMGameState.Instance.Players.Count == 2, "both_back_in_workshop",
                $"{(DMGameState.Instance != null ? DMGameState.Instance.Players.Count : 0)} players");
            // The client drops out and comes back.
            yield return WaitFor(() => net.ConnectedClientsIds.Count == 1, 20f);
            Check(DMGameState.Instance.Players.Count == 1, "client_dropped_out");
            yield return WaitFor(() => DMWaitingRoom.Instance.CanStart && DMGameState.Instance.Players.Count == 2 && RemoteDoll != null, 30f);
            Check(DMGameState.Instance.Players.Count == 2, "client_came_back");
            yield return new WaitForSeconds(4f);
            if (DMArgs.Has("dmkick") && RemoteDoll != null)
            {
                Check(DMDoorkeeper.Kick(RemoteDoll.OwnerClientId), "host_kicks_client");
                yield return WaitFor(() => net.ConnectedClientsIds.Count == 1, 10f);
                Check(net.ConnectedClientsIds.Count == 1 && DMGameState.Instance.Players.Count == 1, "kicked_client_is_gone");
                // The client knocks once more meanwhile.
                yield return new WaitForSeconds(12f);
                Check(net.ConnectedClientsIds.Count == 1, "kicked_client_stays_out");
            }
            // The worst moment to close the room: the dream is loading on both sides. Players are told, then the network goes.
            if (net.ConnectedClientsIds.Count == 2)
            {
                int quest = Enumerable.Range(0, workshop.Offers.Count).First(workshop.CanDepart);
                Check(workshop.Depart(quest), "host_leaves_for_another_dream");
                yield return null;
            }
            DMSession.Leave();
            yield return WaitFor(() => !DMSession.IsClosing && NetworkManager.Singleton == null, 10f);
            Check(!DMSession.IsClosing && NetworkManager.Singleton == null, "host_closed_room", $"closing {DMSession.IsClosing}");
            yield return PlayAloneAfterwards("host");
        }

        static DMEquipmentData Lamp(DMWorkshop workshop) => workshop.Rules.equipment.items.First(g => g.effect is DMLampEffect);

        /// <summary>The first thing on the shelf with a condition that is met now.</summary>
        static DMEquipmentData JustOpened(DMWorkshop workshop) =>
            workshop.Rules.equipment.items.First(g => g.conditions.Count > 0 && DMQuestCondition.AllMet(g.conditions, workshop));

        /// <summary>Host: a mop, by the end of its handle, into the hand of the client, who looks at the floor behind it.</summary>
        IEnumerator ClientMops()
        {
            RemoteDoll.Grab.ServerDropHeld();
            GameObject prefab = NetworkManager.Singleton.NetworkConfig.Prefabs.Prefabs.Select(p => p.Prefab).First(p => p != null && p.GetComponent<DMMop>() != null);
            var mop = Instantiate(prefab, RemoteDoll.EyePosition + Vector3.up, Quaternion.Euler(90f, 40f, 0f)).GetComponent<DMMop>();
            mop.NetworkObject.Spawn(true);
            Check(RemoteDoll.Grab.ServerGrab(mop, mop.transform.TransformPoint(Vector3.down * 0.5f)), "client_takes_mop");
            yield return new WaitForSeconds(2.5f);
            bool there = MopIsWhereItLooks(RemoteDoll, mop, out string where);
            Check(there && mop.Grip.IsTouching, "host_sees_client_mop_the_floor", where);
        }

        static bool MopIsWhereItLooks(DMDoll doll, DMMop mop, out string where)
        {
            Vector3 eye = doll.EyePosition;
            bool floor = DMPhysics.StaticLinecast(eye, eye + doll.ViewRotation * Vector3.forward * 4f, out RaycastHit seen);
            where = $"looks at {seen.point}, head at {mop.HeadPosition}";
            return floor && Vector3.Distance(seen.point, mop.HeadPosition) < 0.3f;
        }

        IEnumerator RunClient()
        {
            NetworkManager net = NetworkManager.Singleton;
            yield return WaitFor(() => net.IsConnectedClient && DMRoomFlow.InWaitingRoom && DMDoll.Local != null, 90f);
            Check(net.IsConnectedClient && DMRoomFlow.InWaitingRoom && DMDoll.Local != null, "client_joined_in_waiting_room");
            // The player list may come in a moment after the doll.
            bool listedAtOnce = DMMyLook.TryGetLocal(out _);
            yield return WaitFor(() => DMMyLook.TryGetLocal(out _), 10f);
            DMMyLook.TryGetLocal(out DMPlayerEntry me);
            DMGameState.Instance.TryGetPlayer(NetworkManager.ServerClientId, out DMPlayerEntry host);
            Check(me.Look.Equals(FirstLook) && host.Look.Equals(FirstLook), "both_came_in_the_same_clothes", $"me {me.Look}, host {host.Look}, listed at once {listedAtOnce}");
            yield return WaitFor(() => DMMyLook.CanChange, 10f);
            // With the first cosmetic on: worn in the next room too, because it is theirs.
            DMCollection.Add(DMCosmeticDatabase.Current.Find(1), DMCosmeticWay.Dream);
            DMMyLook.Wear(ClientLook);
            DMMyLook.Rename(ClientName);
            yield return WaitFor(() => Wears(net.LocalClientId, ClientLook, ClientName), 10f);
            Check(Wears(net.LocalClientId, ClientLook, ClientName), "client_changed_clothes_and_name");
            yield return WaitFor(() => DMRoomFlow.InWorkshop && DMDoll.Local != null && DMWorkshop.Instance != null && DMWorkshop.Instance.Money == WorkshopMoney, 60f);
            DMWorkshop workshop = DMWorkshop.Instance;
            Check(DMRoomFlow.InWorkshop && workshop.Money == WorkshopMoney && workshop.Offers.Count >= 2, "client_sees_workshop", $"money {workshop.Money}, {workshop.Offers.Count} quests");
            Check(!workshop.Depart(0), "client_cannot_start_quest");
            workshop.RepairRpc(0, 0);
            // Pressed twice in the same moment: one level, one price.
            workshop.RepairRpc(0, 0);
            yield return WaitFor(() => workshop.LevelOf(workshop.Rules.facilities[0]) == 1, 10f);
            Check(workshop.LevelOf(workshop.Rules.facilities[0]) == 1, "client_sees_repair");
            List<DMEquipmentData> goods = workshop.Rules.equipment.items;
            DMEquipmentData wanted = JustOpened(workshop);
            DMEquipmentData locked = goods.First(g => !DMQuestCondition.AllMet(g.conditions, workshop));
            workshop.BuyRpc((byte)goods.IndexOf(locked));
            workshop.BuyRpc((byte)goods.IndexOf(wanted));
            yield return WaitFor(() => workshop.CountOf(wanted) == 1, 10f);
            Check(workshop.CountOf(wanted) == 1 && workshop.CountOf(locked) == 0, "client_sees_purchase");
            yield return WaitFor(() => DMCollection.Has(DMCosmeticDatabase.Current.Find(2)), 40f);
            Check(DMCollection.Count == 2, "client_collects_what_was_found", $"{DMCollection.Count}");
            int lamp = goods.IndexOf(Lamp(workshop));
            yield return WaitFor(() => workshop.CountOf(goods[lamp]) == 1, 10f);
            DMLoadouts.Instance.ToggleRpc((byte)lamp);
            yield return WaitFor(() => DMLoadouts.Instance.Carries(net.LocalClientId, lamp), 10f);
            Check(DMLoadouts.Instance.Carries(net.LocalClientId, lamp), "client_has_lamp_along");
            yield return WaitFor(() => DMTossBoard.Instance.Best.Meters > 0f, 10f);
            Check(DMTossBoard.Instance.Best.Meters == TossMeters && DMCollection.Save.furthestToss == TossMeters && Toys.Any(), "client_sees_toys_and_its_record", $"{Toys.Count()} toys");
            yield return WaitFor(() => net.IsConnectedClient && DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing
                && DMDoll.Local != null && DMLevelSync.Ready, 90f);
            Check(net.IsConnectedClient, "client_connected");
            Check(DMDoll.Local != null, "client_has_own_doll");
            var generator = FindAnyObjectByType<ProcLevelGen.PLGGenerator>();
            Debug.Log($"[DMNetTest] client layout seed {generator.Seed} hash {generator.LayoutHash:x8}");
            Check(generator.IsGenerated && generator.Seed == DMGameState.Instance.LevelSeed, "client_built_server_seed", $"seed {generator.Seed}");
            int antiques = DMValuable.All.Count(v => !(v is DMCottonBall) && (v.CanExtract || v.IsScared));
            Check(antiques == 15, "client_sees_antiques", $"{antiques}");
            Check(!Toys.Any(), "toys_stay_in_the_workshop");
            Check(DMHidingSpot.All.Count > 0 && DMMonster.All.Count == 2, "client_sees_wardrobes_and_monsters", $"{DMHidingSpot.All.Count} wardrobes, {DMMonster.All.Count} monsters");
            if (DMDoll.Local == null)
            {
                yield break;
            }

            // Wait for the host to bring a heavy antique next to us, then aim, grab, and look up.
            DMDoll doll = DMDoll.Local;
            yield return WaitFor(() => DMValuable.All.Any(v => v.MassKg > 20f && Vector3.Distance(v.transform.position, doll.transform.position) < 3f), 60f);
            heavy = DMValuable.All.FirstOrDefault(v => v.MassKg > 20f && Vector3.Distance(v.transform.position, doll.transform.position) < 3f);
            Check(heavy != null, "client_sees_heavy_brought_over");
            if (heavy == null)
            {
                yield break;
            }
            yield return new WaitForSeconds(0.5f);
            Vector3 to = heavy.transform.position - doll.EyePosition;
            doll.OwnerTeleport(doll.transform.position, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            doll.OwnerSetPitch(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
            yield return new WaitForSeconds(0.3f);
            doll.ScriptedInput = new DMDollInput { Point = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput { UseSlot = 1 };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            yield return WaitFor(() => doll.GetComponent<DMDollLamp>().IsShining, 5f);
            Check(doll.GetComponent<DMDollLamp>().IsShining, "client_lights_lamp");
            doll.ScriptedInput = new DMDollInput { GrabPressed = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            yield return WaitFor(() => doll.Grab.HeldValuable == heavy, 5f);
            Check(doll.Grab.HeldValuable == heavy, "client_grab_accepted_by_server");
            yield return CheckHears(NetworkManager.ServerClientId, "client_hears_host");
            if (DMArgs.Has("dmfakevoice"))
            {
                yield return TryMicrophone();
                yield return WaitFor(() => DMMonster.All.Any(DMVoiceChat.Instance.IsSpeaking), 15f);
                Check(DMMonster.All.Any(DMVoiceChat.Instance.IsSpeaking), "client_hears_monster_with_its_voice");
            }
            yield return WaitFor(() => DMLearning.Level(DMTrick.Striking) == 1, 5f);
            Check(DMLearning.Level(DMTrick.Striking) == 1, "client_is_told_what_monsters_learned");
            Check(DMConnectionWatch.Instance.TryGetPing(net.LocalClientId, out int ping), "client_knows_its_ping", $"{ping} ms");
            doll.OwnerSetPitch(-25f);
            yield return WaitFor(() => heavy.NumHolders >= 2, 10f);
            Check(heavy.NumHolders == 2, "client_sees_two_holders");
            float startY = heavy.transform.position.y;
            yield return new WaitForSeconds(2f);
            Check(heavy.transform.position.y - startY > 0.2f || heavy.transform.position.y > 0.8f, "client_sees_item_lifted", $"item at y {heavy.transform.position.y:0.00}");
            // Away from the heavy thing, at the floor; not before the host has measured the lift and let go for both.
            yield return WaitFor(() => doll.Grab.HeldValuable != heavy, 10f);
            doll.OwnerTeleport(doll.transform.position, doll.Yaw + 180f);
            doll.OwnerSetPitch(40f);
            yield return WaitFor(() => doll.Grab.HeldValuable is DMMop, 10f);
            var mop = doll.Grab.HeldValuable as DMMop;
            yield return new WaitForSeconds(1.5f);
            string where = "no mop";
            Check(mop != null && MopIsWhereItLooks(doll, mop, out where), "client_mops_where_it_looks", where);
            yield return WaitFor(() => workshop.LastRound.IsSet, 40f);
            Check(workshop.LastRound.IsSet && !workshop.LastRound.Success, "client_sees_settlement");
            yield return WaitFor(() => DMRoomFlow.InWorkshop && DMDoll.Local != null, 45f);
            Check(DMRoomFlow.InWorkshop && DMDoll.Local != null, "client_back_in_workshop");
            yield return new WaitForSeconds(2f);
            yield return ComeBack(true);
            Check(DMMyLook.TryGetLocal(out DMPlayerEntry again) && again.Look.Equals(ClientLook) && again.Name.ToString() == ClientName,
                "back_in_the_same_clothes", $"{again.Look} {again.Name}");
            if (DMArgs.Has("dmkick"))
            {
                yield return WaitFor(() => DMSession.LastLeaveReason != null, 30f);
                Check(DMSession.LastLeaveReason == DMConnectionMessages.Kicked, "client_told_it_was_kicked", DMSession.LastLeaveReason ?? "no reason");
                yield return ComeBack(false);
                Check(DMSession.LastLeaveReason == DMConnectionMessages.Kicked, "kicked_client_is_refused", DMSession.LastLeaveReason ?? "no reason");
                yield break;
            }
            // The host ends the test by closing the room; this side must say so, not "connection lost".
            yield return WaitFor(() => DMSession.LastLeaveReason != null, 30f);
            Check(DMSession.LastLeaveReason == "방장이 방을 닫았습니다", "client_told_host_closed_room", DMSession.LastLeaveReason ?? "no reason");
            yield return PlayAloneAfterwards("client");
        }

        /// <summary>Nothing of the closed room is left in the menu, and a room of one's own opens as always.</summary>
        IEnumerator PlayAloneAfterwards(string who)
        {
            yield return WaitFor(() => !DMSession.InRoom && SceneManager.GetActiveScene().name == DMSession.MenuScene, 20f);
            yield return new WaitForSecondsRealtime(1f);
            Check(NetworkManager.Singleton == null && DMGameState.Instance == null && DMDoll.All.Count == 0, who + "_menu_has_nothing_left", SceneManager.GetActiveScene().name);
            DMSession.HostSolo();
            yield return WaitFor(() => DMRoomFlow.InWaitingRoom && DMDoll.Local != null, 30f);
            Check(DMRoomFlow.InWaitingRoom && DMDoll.Local != null, who + "_plays_alone_afterwards", SceneManager.GetActiveScene().name);
        }

        /// <summary>Out of the room (if still in it) and knock again.</summary>
        static IEnumerator ComeBack(bool welcome)
        {
            DMSession.Leave();
            yield return WaitFor(() => !DMSession.InRoom, 15f);
            yield return new WaitForSeconds(1f);
            DMSession.Join("127.0.0.1");
            yield return WaitFor(() => welcome ? DMDoll.Local != null && DMMyLook.TryGetLocal(out _) : DMSession.LastLeaveReason != null, 30f);
            yield return new WaitForSeconds(1f);
        }
    }
}
