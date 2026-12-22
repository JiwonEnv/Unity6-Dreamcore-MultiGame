using System.Collections;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Two-process network check (dev builds and the editor only), started with -dmnettest on both a host (-dmhost) and
    /// a client (-dmclient). The client joins in the waiting room; the host starts the dream once both dolls are there,
    /// freezes the monsters, puts both dolls next to a heavy antique and grabs it; the client's own script aims and grabs
    /// too. Two holders must lift what one cannot. Then both go back to the waiting room, the client drops out and comes
    /// back (same character and clothes), and the host closes the room. With -dmkick on both the host sends the client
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
            if (!DMArgs.TryGet("dmprofile=", out _))
            {
                // Run without its own profile: never touch the player's real settings file.
                DMSettings.PathOverride = System.IO.Path.Combine(Application.temporaryCachePath, $"settings_nettest_{System.Diagnostics.Process.GetCurrentProcess().Id}.json");
                DMSettings.Reload();
            }
            // Start from no saved character or clothes, so the checks below see real changes, not last run's values.
            DMSettings.Current.character = -1;
            DMSettings.Current.outfit = -1;
            DMSettings.Current.hat = -1;
            DMSettings.Current.voiceMode = DMVoiceMode.AlwaysOn;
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

        static DMDoll RemoteDoll => DMDoll.All.FirstOrDefault(d => !d.IsOwner);

        const int WorkshopMoney = 5000;

        IEnumerator RunHost()
        {
            NetworkManager net = NetworkManager.Singleton;
            // The client comes in while the host waits in the waiting room; both pick a character, then the host starts the dream.
            yield return WaitFor(() => DMWaitingRoom.Instance != null && RemoteDoll != null && DMDoll.Local != null && DMCharacterSelect.IsChoosing, 90f);
            Check(DMWaitingRoom.Instance != null && RemoteDoll != null, "host_sees_client_in_waiting_room", $"{net.ConnectedClientsIds.Count} clients connected");
            DMCharacterSelect.Confirm();
            // The host is ready now; the client is still choosing (it tries a refused pick first), which must hold the dream.
            yield return WaitFor(() => !DMCharacterSelect.IsChoosing, 5f);
            DMGameState waitingState = DMGameState.Instance;
            bool clientChoosing = RemoteDoll != null && waitingState.TryGetPlayer(RemoteDoll.OwnerClientId, out DMPlayerEntry clientEntry) && !clientEntry.Ready;
            Check(clientChoosing && !DMWaitingRoom.Instance.CanStart && !DMRoomFlow.StartDream(), "choosing_client_blocks_dream", $"client choosing {clientChoosing}");
            // The client tries the host's character (refused), takes a free one, and presses ready.
            yield return WaitFor(() => DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart, 60f);
            DMGameState characters = DMGameState.Instance;
            int hostCharacter = characters.CharacterOf(NetworkManager.ServerClientId);
            int clientCharacter = RemoteDoll != null ? characters.CharacterOf(RemoteDoll.OwnerClientId) : -1;
            Check(DMWaitingRoom.Instance.CanStart && characters.EveryoneReady, "everyone_ready", $"host {hostCharacter}, client {clientCharacter}");
            Check(DMCharacters.IsValid(hostCharacter) && DMCharacters.IsValid(clientCharacter) && hostCharacter != clientCharacter, "characters_unique",
                $"host {hostCharacter}, client {clientCharacter}");
            // The client changes clothes at the wardrobe right after: the host sees it.
            yield return WaitFor(() => RemoteDoll != null && characters.TryGetPlayer(RemoteDoll.OwnerClientId, out DMPlayerEntry dressed) && dressed.Outfit == 2 && dressed.Hat == 1, 15f);
            bool seen = RemoteDoll != null && characters.TryGetPlayer(RemoteDoll.OwnerClientId, out DMPlayerEntry clientWears) && clientWears.Outfit == 2 && clientWears.Hat == 1;
            Check(seen && characters.CharacterOf(RemoteDoll.OwnerClientId) == clientCharacter, "host_sees_client_outfit");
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
            Check(workshop.LevelOf(workshop.Rules.facilities[0]) == 1 && workshop.Money == WorkshopMoney - workshop.Rules.facilities[0].levels[0].cost, "client_repairs_workbench", $"money {workshop.Money}");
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
            state.TryGetObjective(DMObjectiveKind.Carry, out DMObjectiveProgress carry);
            Check(carry.Target > 0 && carry.Target < DMGameMode.Instance.MapValue, "quest_sets_carry_target", $"carry target {carry.Target}, map {DMGameMode.Instance.MapValue}");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }

            // The heaviest one-piece job: needs two holders (more than 20 kg).
            heavy = DMValuable.All.Where(v => !(v is DMCottonBall) && !(v is DMMop) && v.MassKg > 20f).OrderBy(v => v.MassKg).First();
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

            yield return CheckHears(RemoteDoll.OwnerClientId, "host_hears_client");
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
            yield return new WaitForSeconds(3f);
            state.DebugDrainStability(state.RemainingSeconds);
            yield return WaitFor(() => workshop.LastRound.IsSet, 5f);
            Check(workshop.LastRound.IsSet && !workshop.LastRound.Success && workshop.LastRound.RepairFee == workshop.Rules.repairFee, "failed_round_is_settled", $"money {workshop.Money}");
            yield return WaitFor(() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && RemoteDoll != null && DMDoll.Local != null, 45f);
            Check(DMRoomFlow.InWorkshop && RemoteDoll != null && DMGameState.Instance.Players.Count == 2, "both_back_in_workshop",
                $"{(DMGameState.Instance != null ? DMGameState.Instance.Players.Count : 0)} players");
            // The client drops out and comes back.
            yield return WaitFor(() => net.ConnectedClientsIds.Count == 1, 20f);
            Check(DMGameState.Instance.Players.Count == 1, "client_dropped_out");
            yield return WaitFor(() => DMWaitingRoom.Instance.CanStart && DMGameState.Instance.Players.Count == 2 && RemoteDoll != null, 30f);
            Check(DMGameState.Instance.Players.Count == 2 && DMGameState.Instance.EveryoneReady, "client_came_back_ready");
            yield return new WaitForSeconds(4f);
            if (DMArgs.Has("dmkick") && RemoteDoll != null)
            {
                Check(DMSession.Kick(RemoteDoll.OwnerClientId), "host_kicks_client");
                yield return WaitFor(() => net.ConnectedClientsIds.Count == 1, 10f);
                Check(net.ConnectedClientsIds.Count == 1 && DMGameState.Instance.Players.Count == 1, "kicked_client_is_gone");
                // The client knocks once more meanwhile.
                yield return new WaitForSeconds(12f);
                Check(net.ConnectedClientsIds.Count == 1, "kicked_client_stays_out");
            }
            // Close the room as the pause menu does: players are told, then the network goes.
            DMSession.Leave();
            yield return WaitFor(() => !DMSession.IsClosing && NetworkManager.Singleton == null, 10f);
            Check(!DMSession.IsClosing && NetworkManager.Singleton == null, "host_closed_room", $"closing {DMSession.IsClosing}");
        }

        IEnumerator RunClient()
        {
            NetworkManager net = NetworkManager.Singleton;
            yield return WaitFor(() => net.IsConnectedClient && DMRoomFlow.InWaitingRoom && DMDoll.Local != null, 90f);
            Check(net.IsConnectedClient && DMRoomFlow.InWaitingRoom && DMDoll.Local != null, "client_joined_in_waiting_room");
            yield return WaitFor(() => DMCharacterSelect.IsChoosing && DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current == DMOutGameScreen.CharacterSelect, 20f);
            Check(DMCharacterSelect.IsChoosing && DMOutGameUI.Instance.Current == DMOutGameScreen.CharacterSelect, "client_sees_character_select");
            // The screen asks for the character this profile picked last time when it opens: let that answer arrive first.
            yield return new WaitForSeconds(1.5f);
            DMGameState characters = DMGameState.Instance;
            int hostCharacter = characters.CharacterOf(NetworkManager.ServerClientId);
            int mine = DMCharacterSelect.Current;
            Check(DMCharacters.IsValid(mine) && mine != hostCharacter, "client_got_a_free_character", $"mine {mine}, host {hostCharacter}");
            // Ask the server for the host's character directly (the screen would not even send it): it must say no.
            characters.PickCharacterRpc((byte)hostCharacter);
            yield return new WaitForSeconds(1.5f);
            Check(DMCharacterSelect.Current == mine && characters.CharacterOf(NetworkManager.ServerClientId) == hostCharacter, "server_refuses_taken_character",
                $"mine {DMCharacterSelect.Current}, host {characters.CharacterOf(NetworkManager.ServerClientId)}");
            DMCharacterSelect.Step(1);
            yield return WaitFor(() => DMCharacterSelect.Current != mine, 5f);
            int picked = DMCharacterSelect.Current;
            Check(picked != mine && picked != hostCharacter, "client_picks_next_free_character", $"from {mine} to {picked}, host {hostCharacter}");
            DMCharacterSelect.Confirm();
            yield return WaitFor(() => !DMCharacterSelect.IsChoosing && DMOutGameUI.Instance.Current == DMOutGameScreen.None, 10f);
            Check(!DMCharacterSelect.IsChoosing && DMOutGameUI.Instance.Current == DMOutGameScreen.None, "client_ready_closes_select");
            // Clothes change in the waiting room; the character does not, even asked for directly.
            Check(DMCharacterSelect.CanChangeOutfit, "client_can_change_outfit");
            DMCharacterSelect.ChangeOutfit(2, 1);
            int other = DMCharacters.NextFree(picked, 1, c => characters.OwnerOf(c) != DMGameState.NoOwner);
            characters.PickCharacterRpc((byte)other);
            yield return WaitFor(() => DMCharacterSelect.TryGetLocal(out DMPlayerEntry dressed) && dressed.Outfit == 2 && dressed.Hat == 1, 10f);
            bool dressedOk = DMCharacterSelect.TryGetLocal(out DMPlayerEntry wears) && wears.Outfit == 2 && wears.Hat == 1;
            Check(dressedOk, "client_outfit_changed", $"outfit {wears.Outfit}, hat {wears.Hat}");
            Check(DMCharacterSelect.Current == picked, "no_character_change_after_ready", $"have {DMCharacterSelect.Current}, picked {picked}, asked {other}");
            yield return WaitFor(() => DMRoomFlow.InWorkshop && DMDoll.Local != null && DMWorkshop.Instance != null && DMWorkshop.Instance.Money == WorkshopMoney, 60f);
            DMWorkshop workshop = DMWorkshop.Instance;
            Check(DMRoomFlow.InWorkshop && workshop.Money == WorkshopMoney && workshop.Offers.Count >= 2, "client_sees_workshop", $"money {workshop.Money}, {workshop.Offers.Count} quests");
            Check(!workshop.Depart(0), "client_cannot_start_quest");
            workshop.RepairRpc(0, 0);
            // Pressed twice in the same moment: one level, one price.
            workshop.RepairRpc(0, 0);
            yield return WaitFor(() => workshop.LevelOf(workshop.Rules.facilities[0]) == 1, 10f);
            Check(workshop.LevelOf(workshop.Rules.facilities[0]) == 1, "client_sees_repair");
            yield return WaitFor(() => net.IsConnectedClient && DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing
                && DMDoll.Local != null && DMLevelSync.Ready, 90f);
            Check(net.IsConnectedClient, "client_connected");
            Check(DMDoll.Local != null, "client_has_own_doll");
            var generator = FindAnyObjectByType<ProcLevelGen.PLGGenerator>();
            Debug.Log($"[DMNetTest] client layout seed {generator.Seed} hash {generator.LayoutHash:x8}");
            Check(generator.IsGenerated && generator.Seed == DMGameState.Instance.LevelSeed, "client_built_server_seed", $"seed {generator.Seed}");
            int antiques = DMValuable.All.Count(v => !(v is DMCottonBall) && !(v is DMMop));
            Check(antiques == 15, "client_sees_antiques", $"{antiques}");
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
            doll.ScriptedInput = new DMDollInput { GrabPressed = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            yield return WaitFor(() => doll.Grab.HeldValuable == heavy, 5f);
            Check(doll.Grab.HeldValuable == heavy, "client_grab_accepted_by_server");
            yield return CheckHears(NetworkManager.ServerClientId, "client_hears_host");
            Check(DMConnectionWatch.Instance.TryGetPing(net.LocalClientId, out int ping), "client_knows_its_ping", $"{ping} ms");
            doll.OwnerSetPitch(-25f);
            yield return WaitFor(() => heavy.NumHolders >= 2, 10f);
            Check(heavy.NumHolders == 2, "client_sees_two_holders");
            float startY = heavy.transform.position.y;
            yield return new WaitForSeconds(2f);
            Check(heavy.transform.position.y - startY > 0.2f || heavy.transform.position.y > 0.8f, "client_sees_item_lifted", $"item at y {heavy.transform.position.y:0.00}");
            yield return WaitFor(() => workshop.LastRound.IsSet, 40f);
            Check(workshop.LastRound.IsSet && !workshop.LastRound.Success, "client_sees_settlement");
            yield return WaitFor(() => DMRoomFlow.InWorkshop && DMDoll.Local != null, 45f);
            Check(DMRoomFlow.InWorkshop && DMDoll.Local != null, "client_back_in_workshop");
            yield return new WaitForSeconds(2f);
            yield return ComeBack(true);
            Check(DMCharacterSelect.TryGetLocal(out DMPlayerEntry again) && again.Ready && again.Character == picked && again.Outfit == 2 && again.Hat == 1,
                "back_with_same_character_and_clothes", $"character {again.Character}, outfit {again.Outfit}, hat {again.Hat}");
            if (DMArgs.Has("dmkick"))
            {
                yield return WaitFor(() => DMSession.LastLeaveReason != null, 30f);
                Check(DMSession.LastLeaveReason == DMSession.KickedReason, "client_told_it_was_kicked", DMSession.LastLeaveReason ?? "no reason");
                yield return ComeBack(false);
                Check(DMSession.LastLeaveReason == DMSession.KickedReason, "kicked_client_is_refused", DMSession.LastLeaveReason ?? "no reason");
                yield break;
            }
            // The host ends the test by closing the room; this side must say so, not "connection lost".
            yield return WaitFor(() => DMSession.LastLeaveReason != null, 30f);
            Check(DMSession.LastLeaveReason == "방장이 방을 닫았습니다", "client_told_host_closed_room", DMSession.LastLeaveReason ?? "no reason");
        }

        /// <summary>Out of the room (if still in it) and knock again.</summary>
        static IEnumerator ComeBack(bool welcome)
        {
            DMSession.Leave();
            yield return WaitFor(() => !DMSession.InRoom, 15f);
            yield return new WaitForSeconds(1f);
            DMSession.Join("127.0.0.1");
            yield return WaitFor(() => welcome ? DMDoll.Local != null && DMCharacterSelect.TryGetLocal(out _) : DMSession.LastLeaveReason != null, 30f);
            yield return new WaitForSeconds(1f);
        }
    }
}
