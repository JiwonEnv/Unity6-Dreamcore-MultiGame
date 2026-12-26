using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// -dmcrew=N on one host (-dmhost) and N - 1 clients (-dmclient), dev builds and the editor only: a full room plays one
    /// dream to the end. Everyone walks about with the monsters awake; one is caught and brought back; one is sent away
    /// while holding an antique; the rest deliver until the way out opens, and only when all of them stand there the round
    /// is won and they go back to the workshop. Every side logs "[DMCrew] PASS/FAIL" lines and its frame times, then
    /// quits (exit code 1 on any failure). -dmnetshots=FOLDER on a side with a window: pictures of the crew.
    /// -dmcrewquest=NAME on the host: this quest (DMQuest_ShallowSleep) and not the quiet manor.
    /// </summary>
    public class DMCrewTest : MonoBehaviour
    {
        const float WalkSeconds = 40f;

        int crew;
        int failures;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfAsked()
        {
            if (DMArgs.TryGet("dmcrew=", out string text) && int.TryParse(text, out int size) && size >= 3)
            {
                // Never the player's own settings or save.
                DMSettings.PathOverride = System.IO.Path.Combine(Application.temporaryCachePath, $"settings_crew_{System.Guid.NewGuid():N}.json");
                DMSettings.Reload();
                // Nothing lies in a dream or the carriage by chance.
                DMCosmeticExchange.Luck = 0f;
                Application.runInBackground = true;
                var test = new GameObject("DM Crew Test").AddComponent<DMCrewTest>();
                test.crew = size;
                DontDestroyOnLoad(test.gameObject);
            }
        }

        static NetworkManager Net => NetworkManager.Singleton;
        static DMGameState State => DMGameState.Instance;
        static bool IsPlaying => State != null && State.RoundState == DMRoundState.Playing;
        static bool InOpenWorkshop => DMRoomFlow.InWorkshop && DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen && DMDoll.Local != null;

        void Check(bool passed, string name, string detail = "")
        {
            failures += passed ? 0 : 1;
            Debug.Log($"[DMCrew] {(passed ? "PASS" : "FAIL")} {name}{(string.IsNullOrEmpty(detail) ? "" : ": " + detail)}");
        }

        /// <summary>Waits for it, then checks it.</summary>
        IEnumerator Expect(System.Func<bool> condition, float seconds, string name, System.Func<string> detail = null)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }
            Check(condition(), name, detail?.Invoke());
        }

        IEnumerator Start()
        {
            yield return new WaitUntil(() => Net != null && Net.IsListening);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            bool host = Net.IsServer;
            yield return Gather(host);
            if (failures == 0)
            {
                yield return WalkAbout();
                yield return host ? PlayHost() : PlayClient();
            }
            if (host && Net != null)
            {
                DMSession.Leave();
                yield return Expect(() => !DMSession.IsClosing && Net == null, 10f, "host_closed_room");
            }
            Debug.Log($"[DMCrew] {(failures == 0 ? "ALL PASSED" : "FAILED")}, {failures} failure(s)");
            yield return new WaitForSeconds(1f);
            Application.Quit(failures == 0 ? 0 : 1);
        }

        /// <summary>Steps back and looks at the friends, all of them in the picture.</summary>
        static IEnumerator Shoot(string name)
        {
            List<Vector3> friends = DMDoll.All.Where(d => !d.IsOwner).Select(d => d.transform.position).ToList();
            if (DMDoll.Local == null || friends.Count == 0)
            {
                yield break;
            }
            Vector3 to = friends.Aggregate((a, b) => a + b) / friends.Count - DMDoll.Local.transform.position;
            DMDoll.Local.OwnerTeleport(DMDoll.Local.transform.position, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            DMDoll.Local.OwnerSetPitch(5f);
            yield return new WaitForSeconds(0.5f);
            yield return Snap(name);
        }

        /// <summary>The picture as it is.</summary>
        static IEnumerator Snap(string name)
        {
            if (!DMArgs.TryGet("dmnetshots=", out string folder))
            {
                yield break;
            }
            System.IO.Directory.CreateDirectory(folder);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, name + ".png"));
            yield return new WaitForSeconds(0.3f);
        }

        /// <summary>Waiting room, workshop, dream: everyone sees everyone in each.</summary>
        IEnumerator Gather(bool host)
        {
            yield return Expect(() => DMRoomFlow.InWaitingRoom && DMDoll.Local != null && DMDoll.All.Count == crew && State.Players.Count == crew, 90f, "everyone_in_waiting_room",
                () => $"{DMDoll.All.Count} dolls, {(State != null ? State.Players.Count : 0)} players");
            int me = (int)Net.LocalClientId;
            DMMyLook.Wear(new DMLook(me % DMWardrobeData.Current.costumes.Count, (me + 1) % DMWardrobeData.Current.colors.Count, me % DMWardrobeData.Current.hats.Count));
            if (!host)
            {
                // Something for the host to look at: up and down with the view, a few steps to and fro.
                DMDoll.Local.ScriptedInput = new DMDollInput();
                StartCoroutine(Fidget());
            }
            if (host)
            {
                yield return Expect(() => DMWaitingRoom.Instance.CanStart, 20f, "host_can_start");
                yield return new WaitForSeconds(2f);
                yield return Shoot("01_waiting_room");
                if (DMArgs.TryGet("dmnetshots=", out string folder))
                {
                    yield return DMFrameRecorder.Record(System.IO.Path.Combine(folder, "friends_move"), 2f);
                }
                yield return LineUp();
                Check(DMRoomFlow.EnterWorkshop(), "host_opens_workshop");
            }
            yield return Expect(() => InOpenWorkshop && DMDoll.All.Count == crew, 60f, "everyone_in_workshop", () => $"{DMDoll.All.Count} dolls");
            if (host)
            {
                yield return Expect(() => DMWaitingRoom.Instance.CanStart, 20f, "host_can_depart");
                yield return new WaitForSeconds(2f);
                yield return Shoot("02_workshop");
                if (!DMArgs.TryGet("dmcrewquest=", out string quest))
                {
                    quest = "DMQuest_QuietManor";
                }
                // Far enough along for every quest.
                DMWorkshopSave save = DMWorkshop.Instance.DebugBook.Save;
                save.reputation = 100;
                foreach (DMFacilityData facility in DMWorkshop.Instance.Rules.facilities)
                {
                    save.facilities.Add(new DMSavedFacility { key = facility.name, level = 2 });
                }
                save.offers[0].quest = quest;
                DMQuestData chosen = DMWorkshop.Instance.Rules.questBoard.Quests.First(q => q.name == quest);
                if (chosen.objectives.Defeat.Weight > 0)
                {
                    save.offers[0].seed = DMTaskSeed.With(chosen, DMObjectiveKind.Defeat, DMObjectiveKind.Purify);
                }
                DMWorkshop.Instance.DebugCommit();
                Check(DMWorkshop.Instance.Depart(0), "host_departs", quest);
            }
            yield return Expect(() => IsPlaying && DMLevelSync.Ready && DMDoll.Local != null && DMDoll.All.Count == crew, 120f, "everyone_in_dream", () => $"{DMDoll.All.Count} dolls");
            if (!host || failures > 0)
            {
                yield break;
            }
            DMGameMode.Instance.IgnoreAllDown = true;
            yield return Shoot("03_dream");
            Check(Target == Promised(crew), "the_list_the_board_showed", $"{Target} antiques for {crew}: {Tasks()}");
        }

        /// <summary>In the waiting room only.</summary>
        static IEnumerator Fidget()
        {
            while (DMRoomFlow.InWaitingRoom && DMDoll.Local != null)
            {
                float t = Time.time + Net.LocalClientId;
                DMDoll.Local.OwnerSetPitch(Mathf.Sin(t * 2f) * 45f);
                DMDoll.Local.ScriptedInput = new DMDollInput { Move = new Vector2(Mathf.Sign(Mathf.Sin(t * 3f)), 0f) };
                yield return null;
            }
        }

        /// <summary>The wardrobe's page with everyone side by side, small and large.</summary>
        IEnumerator LineUp()
        {
            DMOutGameUI ui = DMOutGameUI.Instance;
            ui.OpenOutfit();
            Check(ui.Current == DMOutGameScreen.Outfit, "wardrobe_opens");
            ui.OutfitView.Show(DMOutfitPage.Lineup);
            foreach (float size in new[] { 1f, 1.6f })
            {
                DMSettings.Current.uiSize = size;
                DMSettings.Current.Apply();
                yield return new WaitForSeconds(0.5f);
                Check(DMLayoutCheck.Look($"line-up at {size}") == 0, $"lineup_fits_at_{size}");
                yield return Snap($"01b_lineup_{size * 100f:0}");
            }
            DMSettings.Current.uiSize = 1f;
            DMSettings.Current.Apply();
            ui.CloseOutfit();
        }

        /// <summary>All the antiques asked for.</summary>
        static int Target => Lines().Where(line => line.Kind == DMObjectiveKind.Carry).Sum(line => line.Target);

        static int Promised(int players) =>
            DMWorkshop.Instance.ActiveQuest.DrawTasks(DMWorkshop.Instance.ActiveSeed).Where(task => task.Item != null).Sum(task => task.AmountFor(players));

        static string Tasks() => string.Join(", ", Lines().Select(line => line.Label));

        static IEnumerable<DMObjectiveProgress> Lines()
        {
            for (int i = 0; i < State.Objectives.Count; i++)
            {
                yield return State.Objectives[i];
            }
        }

        /// <summary>Everyone walks, runs, jumps and turns for a while, with the monsters after them.</summary>
        IEnumerator WalkAbout()
        {
            Debug.Log($"[DMCrew] layout {FindAnyObjectByType<PLGGenerator>().LayoutHash:x8}");
            Dictionary<ulong, Vector3> from = DMDoll.All.ToDictionary(d => d.OwnerClientId, d => d.transform.position);
            var farthest = new Dictionary<ulong, float>();
            var random = new System.Random((int)Net.LocalClientId * 7919 + 17);
            using (var stats = new DMFrameStats())
            {
                float until = Time.time + WalkSeconds;
                float turnAt = 0f;
                float turn = 0f;
                bool sprint = false;
                while (Time.time < until)
                {
                    if (Time.time >= turnAt)
                    {
                        turnAt = Time.time + 1f + (float)random.NextDouble() * 1.5f;
                        turn = (float)random.NextDouble() * 240f - 120f;
                        sprint = random.Next(3) == 0;
                    }
                    if (DMDoll.Local != null)
                    {
                        DMDoll.Local.ScriptedInput = new DMDollInput { Move = Vector2.up, Look = new Vector2(turn * Time.deltaTime, 0f), Sprint = sprint, Jump = random.Next(200) == 0 };
                    }
                    foreach (DMDoll doll in DMDoll.All)
                    {
                        if (from.TryGetValue(doll.OwnerClientId, out Vector3 start))
                        {
                            farthest.TryGetValue(doll.OwnerClientId, out float so);
                            farthest[doll.OwnerClientId] = Mathf.Max(so, Vector3.Distance(start, doll.transform.position));
                        }
                    }
                    yield return null;
                    stats.Sample();
                }
                Debug.Log($"[DMCrew] frames: {stats}");
            }
            if (DMDoll.Local != null)
            {
                DMDoll.Local.ScriptedInput = new DMDollInput();
            }
            Check(farthest.Count == crew && farthest.Values.All(m => m > 1f), "sees_everyone_move", string.Join(", ", farthest.Select(f => $"{f.Key}: {f.Value:0.0} m")));
            Check(IsPlaying, "round_still_runs");
        }

        // ---- Host ----

        IEnumerator PlayHost()
        {
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            // The others stop walking a moment later; whoever the monsters got is brought back first.
            yield return new WaitForSeconds(3f);
            Debug.Log($"[DMCrew] caught while walking: {DMCottonBall.Balls.Count}");
            yield return BringBack();
            yield return Expect(() => DMDoll.All.Count == crew, 10f, "everyone_up", () => $"{DMDoll.All.Count} dolls");
            if (failures > 0)
            {
                yield break;
            }

            ulong[] friends = Net.ConnectedClientsIds.Where(id => id != NetworkManager.ServerClientId).ToArray();
            ulong victim = friends[friends.Length - 1];
            int target = Target;
            DMDoll.ForClient(victim).Down(new DMCaughtCause(DMMonster.All[0], DMDoll.ForClient(victim)));
            yield return Expect(() => DMCottonBall.ForClient(victim) != null && DMDoll.All.Count == crew - 1, 5f, "caught_friend_is_a_cotton_ball");
            yield return new WaitForSeconds(1f);
            yield return Snap("07_friend_caught");
            yield return new WaitForSeconds(2f);
            Check(IsPlaying && Target == target, "caught_friend_still_counts", $"target {Target}");
            // Where they stand they would lie on the music box and be up again at once.
            DMExtractionZone.Instance.enabled = false;
            foreach (DMDoll friend in DMDoll.All.Where(d => !d.IsOwner).ToList())
            {
                friend.Down();
            }
            yield return Expect(() => DMCottonBall.Balls.Count == crew - 1, 5f, "every_friend_is_caught");
            for (int i = 0; i < DMCottonBall.Balls.Count; i++)
            {
                Put(DMCottonBall.Balls[i], DMDoll.Local.EyePosition + DMDoll.Local.transform.forward * (4f + i) + DMDoll.Local.transform.right * (i - 1f));
            }
            yield return Expect(() => DMRescueMarks.Instance.ShownCount == crew - 1 && DMPrompts.Instance.WordsAt("headline") == "혼자 남았다!", 3f, "last_one_standing_is_told", () => $"{DMRescueMarks.Instance.ShownCount} marks");
            yield return new WaitForSeconds(0.5f);
            yield return Snap("07b_last_one_standing");
            DMExtractionZone.Instance.enabled = true;
            yield return BringBack();
            yield return Expect(() => DMDoll.ForClient(victim) != null && DMCottonBall.Balls.Count == 0, 10f, "caught_friend_is_back");

            yield return WatchFriends();
            yield return SendAwayHolding(friends[0], target);
            // Whoever was brought back still stands where they leave: with everyone there it would be over at once.
            StepAway();
            yield return new WaitForSeconds(1f);
            yield return LookAtNames();
            yield return HandOverByHand();
            yield return Deliver();
            if (failures == 0)
            {
                yield return LeaveTogether();
            }
            if (failures > 0)
            {
                yield break;
            }

            yield return Expect(() => InOpenWorkshop && DMWaitingRoom.Instance.CanStart && DMDoll.All.Count == crew - 1, 60f, "back_in_workshop", () => $"{DMDoll.All.Count} dolls");
            yield return new WaitForSeconds(3f);
        }

        /// <summary>The host does an emote, is caught, looks out of every friend's eyes in turn and goes home. The others check what they see of it (<see cref="PlayClient"/>).</summary>
        IEnumerator WatchFriends()
        {
            StepAway();
            yield return new WaitForSeconds(0.5f);
            Check(DMDoll.Local.Emote.Play(DMDoll.Local.Emote.Set.emotes.FindIndex(e => e != null && e.loops)), "host_does_an_emote");
            yield return new WaitForSeconds(2f);
            DMSpectator spectator = DMViewCamera.Instance.Spectator;
            DMDoll.Local.Down(new DMCaughtCause(DMMonster.All[0], DMDoll.Local));
            yield return Expect(() => spectator.HasFriends, 5f, "caught_host_can_watch");
            var seen = new HashSet<ulong>();
            for (int i = 1; i < crew; i++)
            {
                spectator.Turn(1);
                yield return new WaitForSeconds(0.7f);
                DMDoll friend = spectator.Watched;
                float away = friend != null ? Vector3.Distance(friend.EyePosition, DMViewCamera.Instance.transform.position) : -1f;
                Check(friend != null && seen.Add(friend.OwnerClientId) && away < 0.1f, "looks_out_of_a_friends_eyes", $"{away:0.00} m off");
                yield return Snap($"14_friends_screen_{i}");
            }
            spectator.GoHome();
            yield return new WaitForSeconds(0.5f);
            Check(DMViewCamera.Instance.FollowedBall != null, "back_at_the_own_ball");
            Check(DMQuickTalk.Instance.Say(0) && !DMQuickTalk.Instance.Say(1), "caught_host_says_something_once");
            yield return Expect(() => DMQuickTalk.Instance.Said.Count == 1, 3f, "and_reads_it");
            yield return Snap("15_own_place");
            yield return BringBack();
            yield return Expect(() => DMDoll.Local != null && spectator.Watched == null, 10f, "host_is_back");
        }

        /// <summary>Every cotton ball onto the music box.</summary>
        IEnumerator BringBack()
        {
            foreach (DMCottonBall ball in DMCottonBall.Balls.ToList())
            {
                Put(ball, DMExtractionZone.Instance.transform.position);
                yield return new WaitForSeconds(1f);
            }
        }

        static void Put(DMValuable item, Vector3 place)
        {
            item.Body.linearVelocity = Vector3.zero;
            item.Body.angularVelocity = Vector3.zero;
            item.Body.position = place;
            item.transform.position = place;
            Physics.SyncTransforms();
        }

        IEnumerator SendAwayHolding(ulong leaver, int targetBefore)
        {
            Transform hall = DMGameMode.Instance.Generator.transform;
            DMDoll doll = DMDoll.ForClient(leaver);
            doll.ServerTeleport(hall.TransformPoint(new Vector3(0f, 0.05f, 0.2f)), hall.eulerAngles.y);
            DMValuable item = DMValuable.All.Where(v => v.CanExtract && !(v is DMCottonBall) && v.MassKg <= 5f).OrderBy(v => v.CurrentValue).First();
            Put(item, hall.TransformPoint(new Vector3(0f, 0.8f, 1.6f)));
            yield return new WaitForSeconds(1f);
            Check(doll.Grab.ServerGrab(item, item.GetComponentInChildren<Collider>().ClosestPoint(doll.EyePosition)) && item.NumHolders == 1, "friend_holds_an_antique", item.DisplayName);
            yield return new WaitForSeconds(1f);
            Check(DMDoorkeeper.Kick(leaver), "friend_is_sent_away");
            yield return Expect(() => DMDoll.All.Count == crew - 1 && State.Players.Count == crew - 1, 10f, "friend_is_gone", () => $"{DMDoll.All.Count} dolls, {State.Players.Count} players");
            yield return new WaitForSeconds(1f);
            Check(item != null && item.IsSpawned && item.NumHolders == 0, "antique_is_let_go");
            Check(DMCottonBall.ForClient(leaver) == null, "nothing_left_of_the_friend");
            Check(Target == Promised(crew - 1) && Target <= targetBefore, "target_fits_one_less", $"{targetBefore} -> {Target}");
        }

        /// <summary>The host carries one antique onto the music box and lets go, with another cracking beside it: what the HUD says.</summary>
        IEnumerator HandOverByHand()
        {
            Transform box = DMExtractionZone.Instance.transform;
            Transform hall = DMGameMode.Instance.Generator.transform;
            DMDoll host = DMDoll.Local;
            Vector3 stand = box.position + box.forward * 3f;
            stand.y = hall.position.y + 0.05f;
            Vector3 to = box.position - stand;
            host.ServerTeleport(stand, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            yield return new WaitForSeconds(0.5f);
            List<DMValuable> small = DMValuable.All.Where(v => v.CanExtract && !(v is DMCottonBall) && v.MassKg <= 5f && !v.IsSturdy).OrderBy(v => v.CurrentValue).Take(2).ToList();
            DMValuable item = small[0];
            Vector3 ahead = host.ViewRotation * Vector3.forward;
            Put(item, host.EyePosition + ahead);
            Check(host.Grab.ServerGrab(item, item.GetComponentInChildren<Collider>().ClosestPoint(host.EyePosition)), "host_holds_an_antique", item.DisplayName);
            host.Grab.ServerSetHoldDistance(1f);
            yield return new WaitForSeconds(0.5f);
            yield return Snap("08_in_hand");
            host.Grab.ServerSetHoldDistance(2.4f);
            yield return Expect(() => DMExtractionZone.Instance.Contains(item.transform.position), 5f, "held_over_the_music_box");
            yield return new WaitForSeconds(0.3f);
            yield return Snap("09_let_go");
            int before = State.CollectedValue;
            host.Grab.ServerDropHeld();
            yield return Expect(() => State.CollectedValue > before, 5f, "delivered_by_letting_go");
            Vector3 side = Vector3.Cross(Vector3.up, ahead);
            Put(small[1], stand + ahead * 1.6f + side * 1.2f + Vector3.up * 0.9f);
            yield return null;
            small[1].GetComponent<DMBreakable>().ServerCrack(small[1].GetComponent<DMBreakable>().CrackSpeed);
            yield return new WaitForSeconds(0.4f);
            yield return Snap("10_delivered_and_cracked");
            StepAway();
        }

        IEnumerator Deliver()
        {
            int delivered = 0;
            DMStainField stains = DMStainField.Instance;
            for (int i = 0; stains != null && i < stains.Count; i++)
            {
                stains.ServerScrub(i, float.MaxValue, DMCleaningToolKind.Mop);
            }
            yield return DriveOff();
            yield return Purify();
            while (IsPlaying && !State.EscapeOpen)
            {
                DMValuable item = DMValuable.All.FirstOrDefault(v => State.Wants(v) && v.CanExtract && !v.IsExtracted);
                if (item == null)
                {
                    break;
                }
                int before = State.CollectedValue;
                Put(item, DMExtractionZone.Instance.transform.position);
                float until = Time.time + 3f;
                while (State.CollectedValue == before && Time.time < until)
                {
                    yield return null;
                }
                delivered++;
                yield return new WaitForSeconds(0.6f);
            }
            Check(IsPlaying && State.EscapeOpen, "way_out_opens", $"{delivered} antiques, worth {State.CollectedValue}, {Tasks()}, {Time.timeSinceLevelLoad:0} s in the dream");
        }

        /// <summary>When the list asks for it: a friend goes for the first monster with the needle, the host shoots the second.</summary>
        IEnumerator DriveOff()
        {
            if (!State.TryGetObjective(DMObjectiveKind.Defeat, out DMObjectiveProgress line))
            {
                yield break;
            }
            List<DMWeapon> weapons = DMValuable.All.OfType<DMWeapon>().ToList();
            Check(weapons.Count == 3, "weapons_beside_the_starts", $"{weapons.Count} for {crew}");
            DMDoll friend = DMDoll.All.First(d => !d.IsOwner);
            DMMonster[] monsters = DMMonster.All.Where(m => m.Health != null && !m.Health.IsDefeated).Take(line.Target).ToArray();
            for (int i = 0; i < monsters.Length; i++)
            {
                DMDoll fighter = i == 0 ? friend : DMDoll.Local;
                DMWeapon weapon = weapons.First(w => w is DMRangedWeapon == i > 0);
                yield return DMFightCheck.StandBefore(fighter, monsters[i], i == 0 ? 1.4f : 3f);
                if (i == 0)
                {
                    // Watched from a few steps further back.
                    yield return DMFightCheck.StandBefore(DMDoll.Local, monsters[i], 3f);
                }
                Check(DMFightCheck.Take(fighter, weapon), "takes_" + weapon.Data.name);
                yield return new WaitForSeconds(0.5f);
                fighter.Grab.ServerUseTool(DMFightCheck.AimAt(fighter, monsters[i]));
                yield return new WaitForSeconds(0.15f);
                yield return Snap($"11_fight_{i}");
                yield return DMFightCheck.StrikeUntilGone(fighter, monsters[i]);
                yield return Snap($"12_gone_{i}");
                Check(monsters[i].Health.IsDefeated, "drives_off_" + monsters[i].name, $"{monsters[i].Health.Left} of {monsters[i].Health.Max} left");
                if (i > 0)
                {
                    fighter.Grab.ServerDropHeld();
                }
            }
            // A friend draws and shoots with their own button, from their own machine.
            Check(DMFightCheck.Take(friend, weapons.First(w => w is DMRangedWeapon)), "friend_takes_the_slingshot");
            int shots = State.ShotsLeft;
            yield return Expect(() => State.ShotsLeft == shots - 1, 8f, "friend_shoots", () => $"{State.ShotsLeft} of {shots} left");
            yield return new WaitForSeconds(0.1f);
            Check(FindObjectsByType<DMWeaponShot>(FindObjectsSortMode.None).Length > 0, "their_button_flies_here");
            yield return Pockets(friend);
            StepAway();
            yield return new WaitForSeconds(1f);
        }

        /// <summary>One frightened antique breaks: stains, and it is back elsewhere. Then all of them are calmed, a friend and the host together.</summary>
        IEnumerator Purify()
        {
            if (!State.TryGetObjective(DMObjectiveKind.Purify, out DMObjectiveProgress line))
            {
                yield break;
            }
            List<DMPurifier> boxes = DMValuable.All.OfType<DMPurifier>().ToList();
            // One who left asks for less, but what lies in the dream stays.
            int frightened = DMFear.Scared.Count;
            Check(boxes.Count == 2 && frightened >= line.Target, "frightened_antiques", $"{frightened}, {line.Target} to calm, {boxes.Count} boxes for {crew}");
            DMFear first = DMFear.Scared[0];
            int stains = DMStainField.Instance.Count;
            var breakable = first.GetComponent<DMBreakable>();
            yield return new WaitForSeconds(1f);
            for (int i = breakable.MaxCracks; i > 0 && first.IsSpawned; i--)
            {
                breakable.ServerCrack(10f);
            }
            Check(DMFear.Scared.Count == frightened - 1 && DMStainField.Instance.Count > stains, "fear_leaves_stains", $"{DMStainField.Instance.Count - stains} more");
            yield return Expect(() => DMFear.Scared.Count == frightened, 15f, "it_is_back", () => $"{DMFear.Scared.Count} of {frightened}");
            DMDoll friend = DMDoll.All.First(d => !d.IsOwner);
            var dolls = new[] { friend, DMDoll.Local };
            Transform hall = DMGameMode.Instance.Generator.transform;
            for (int i = 0; i < 2; i++)
            {
                dolls[i].ServerTeleport(hall.TransformPoint(new Vector3(-0.6f + i * 1.2f, 0.05f, 0.2f)), hall.eulerAngles.y + 25f - i * 50f);
                yield return new WaitForSeconds(0.5f);
                boxes[i].ServerPlace(dolls[i].EyePosition + dolls[i].ViewRotation * Vector3.forward * 0.6f, dolls[i].ViewRotation);
                Check(dolls[i].Grab.ServerGrab(boxes[i], boxes[i].transform.position), "takes_a_lullaby_box");
                boxes[i].ServerHold(true);
            }
            while (DMFear.Scared.Count > 0)
            {
                DMFear fear = DMFear.Scared[0];
                fear.Item.Body.isKinematic = true;
                fear.Item.ServerPlace(friend.EyePosition + hall.forward * 1.3f + hall.right * 0.6f, Quaternion.identity);
                float until = Time.time + 12f;
                yield return new WaitForSeconds(2f);
                yield return Snap("13_soothing");
                while (fear.IsScared && Time.time < until)
                {
                    yield return null;
                }
                Check(!fear.IsScared, "purified", $"{fear.Item.DisplayName}, {until - Time.time:0.0} s to spare");
                fear.Item.Body.isKinematic = false;
                if (fear.IsScared)
                {
                    yield break;
                }
            }
            foreach (DMDoll doll in dolls)
            {
                doll.Grab.ServerDropHeld();
            }
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>A friend's tool goes away and a small antique beside it; then all of it on the floor again.</summary>
        IEnumerator Pockets(DMDoll friend)
        {
            DMValuable tool = friend.Grab.HeldValuable;
            DMValuable small = DMValuable.All.First(v => !(v is IDMHandTool) && !v.IsPocketed && v.NumHolders == 0 && friend.Pocket.Settings.Fits(v));
            Put(small, friend.EyePosition + friend.ViewRotation * Vector3.forward);
            Check(friend.Pocket.ServerStore(small, small.GetComponentInChildren<Collider>().ClosestPoint(friend.EyePosition)), "friend_pockets", small.DisplayName);
            friend.Pocket.ServerPutAway();
            Check(tool.IsPocketed && small.IsPocketed && friend.Grab.HeldValuable == null, "friend_has_free_hands");
            // Long enough for the others to look (see WatchPockets).
            yield return new WaitForSeconds(1.5f);
            friend.Pocket.ServerEmpty();
            yield return new WaitForSeconds(0.5f);
            Check(!tool.IsPocketed && !small.IsPocketed && !tool.Body.isKinematic, "friend_empties_the_pocket");
        }

        /// <summary>Two friends beside each other: two names. One behind the other: only the nearer one's. Needs a window.</summary>
        IEnumerator LookAtNames()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                yield break;
            }
            Transform hall = DMGameMode.Instance.Generator.transform;
            var names = FindAnyObjectByType<DMNameTags>();
            List<DMDoll> friends = DMDoll.All.Where(d => !d.IsOwner).ToList();
            DMDoll.Local.ServerTeleport(hall.TransformPoint(new Vector3(0f, 0.05f, 0f)), hall.eulerAngles.y);
            for (int i = 0; i < friends.Count; i++)
            {
                friends[i].ServerTeleport(hall.TransformPoint(new Vector3(-0.7f + 1.4f * i, 0.05f, 2.8f)), hall.eulerAngles.y + 180f);
            }
            yield return new WaitForSeconds(1f);
            Check(names.ShownCount == friends.Count, "names_side_by_side", $"{names.ShownCount} of {friends.Count}");
            yield return Shoot("05_names_side_by_side");
            for (int i = 0; i < friends.Count; i++)
            {
                friends[i].ServerTeleport(hall.TransformPoint(new Vector3(0f, 0.05f, 2.8f + 0.8f * i)), hall.eulerAngles.y + 180f);
            }
            yield return new WaitForSeconds(1f);
            yield return Shoot("06_names_in_a_row");
            Check(names.ShownCount == 1, "nearer_name_only", $"{names.ShownCount}");
            yield return LookAtTagBehind(friends[0], hall);
            StepAway();
            yield return new WaitForSeconds(1f);
        }

        /// <summary>An antique behind a friend keeps its price to itself until the friend steps aside. Needs a window.</summary>
        IEnumerator LookAtTagBehind(DMDoll friend, Transform hall)
        {
            var hud = FindAnyObjectByType<DMHudView>();
            DMValuable item = DMValuable.All.First(v => v.CanExtract && !(v is DMCottonBall) && v.NumHolders == 0);
            item.Body.position = hall.TransformPoint(new Vector3(0f, item.Size.y * 0.5f + 0.02f, 2.6f));
            item.Body.linearVelocity = Vector3.zero;
            friend.ServerTeleport(hall.TransformPoint(new Vector3(0f, 0.05f, 1.6f)), hall.eulerAngles.y + 180f);
            yield return new WaitForSeconds(0.7f);
            Check(!hud.HasTag(item), "no_tag_through_a_friend");
            yield return Shoot("07_tag_behind_friend");
            friend.ServerTeleport(hall.TransformPoint(new Vector3(-1.1f, 0.05f, 2.2f)), hall.eulerAngles.y + 180f);
            yield return new WaitForSeconds(0.7f);
            Check(hud.HasTag(item), "tag_beside_a_friend");
            yield return Shoot("08_tag_beside_friend");
        }

        /// <summary>Everyone out of the way out, into the hall.</summary>
        static void StepAway()
        {
            Transform hall = DMGameMode.Instance.Generator.transform;
            int spot = 0;
            foreach (DMDoll doll in DMDoll.All.ToList())
            {
                doll.ServerTeleport(hall.TransformPoint(new Vector3(-1.2f + 1.2f * spot++, 0.05f, 2.5f)), hall.eulerAngles.y);
            }
        }

        IEnumerator LeaveTogether()
        {
            Vector3 middle = DMEscapePoint.Instance.transform.position - Vector3.up * 0.9f;
            yield return Expect(() => State.EscapeNeeded == crew - 1 && State.EscapeInside == 0, 5f, "waits_for_all_of_them", () => $"{State.EscapeInside} of {State.EscapeNeeded}");
            // The host's own doll last: it takes the pictures.
            List<DMDoll> dolls = DMDoll.All.OrderBy(d => d.IsOwner).ToList();
            for (int i = 0; i < dolls.Count; i++)
            {
                dolls[i].ServerTeleport(middle + new Vector3(-0.8f + 0.8f * i, 0f, 0f), 0f);
                if (i < dolls.Count - 1)
                {
                    int inside = i + 1;
                    yield return Expect(() => State.EscapeInside == inside, 5f, "counts_" + inside, () => $"{State.EscapeInside} of {State.EscapeNeeded}");
                    yield return new WaitForSeconds(1.5f);
                    Check(IsPlaying, "round_waits_with_" + inside);
                    if (inside == dolls.Count - 1)
                    {
                        yield return Shoot("04_last_one_out");
                    }
                }
            }
            yield return Expect(() => State.RoundState == DMRoundState.Success, 5f, "leaving_together_wins", () => State.RoundState.ToString());
            yield return new WaitForSeconds(0.5f);
            Check(DMResultView.IsShowing, "result_shows");
            CheckTitles(crew - 1);
            yield return new WaitForSeconds(2.5f);
            yield return Snap("09_result");
        }

        void CheckTitles(int people)
        {
            var titles = State.GetComponent<DMTitles>();
            var had = new HashSet<DMTitle>();
            for (int i = 0; i < State.Players.Count; i++)
            {
                if (titles.TryGet(State.Players[i].ClientId, out DMTitle title, out _))
                {
                    had.Add(title);
                }
            }
            Check(titles.Count == people && had.Count == people, "a_title_for_everyone", string.Join(", ", had.Select(title => title.displayName)));
        }

        // ---- Clients ----

        /// <summary>With the button: drawn all the way and let go. The own shot is there at once, and only once when the server's word comes.</summary>
        IEnumerator ShootOnce(DMRangedWeapon weapon)
        {
            DMDoll doll = DMDoll.Local;
            doll.ScriptedInput = new DMDollInput { GrabPressed = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(((DMRangedWeaponData)weapon.Data).drawSeconds + 0.1f);
            Check(weapon.Draw >= 1f, "own_slingshot_is_drawn", $"{weapon.Draw:0.00}");
            yield return Snap("13_client_draws");
            int flying = FindObjectsByType<DMWeaponShot>(FindObjectsSortMode.None).Length;
            doll.ScriptedInput = new DMDollInput { GrabReleased = true };
            yield return null;
            doll.ScriptedInput = new DMDollInput();
            yield return null;
            Check(FindObjectsByType<DMWeaponShot>(FindObjectsSortMode.None).Length == flying + 1, "own_shot_at_once");
            yield return new WaitForSeconds(0.5f);
            Check(FindObjectsByType<DMWeaponShot>(FindObjectsSortMode.None).Length == flying + 1, "own_shot_only_once");
            doll.ScriptedInput = null;
        }

        /// <summary>Caught: the first friend's screen, then home, before anyone comes to help.</summary>
        IEnumerator WatchAndReturn()
        {
            DMSpectator spectator = DMViewCamera.Instance.Spectator;
            spectator.Turn(1);
            yield return new WaitForSeconds(0.6f);
            if (spectator.Watched == null)
            {
                // Brought back, or that friend was caught meanwhile.
                yield break;
            }
            float away = Vector3.Distance(spectator.Watched.EyePosition, DMViewCamera.Instance.transform.position);
            Check(away < 0.3f, "looks_out_of_a_friends_eyes", $"{away:0.00} m off");
            spectator.GoHome();
            yield return new WaitForSeconds(0.2f);
            Check(DMViewCamera.Instance.FollowedBall != null || DMDoll.Local != null, "back_at_the_own_ball");
        }

        IEnumerator PlayClient()
        {
            // Sent away, or part of the crew to the end: each hears what fits.
            bool won = false;
            bool openSeen = false;
            int monstersAsked = 0;
            int monstersGone = 0;
            bool shot = false;
            int hidden = 0;
            int fears = 0;
            bool allCalm = true;
            bool askedToPurify = false;
            bool backAgain = false;
            bool emoteSeen = false;
            bool heardHost = false;
            bool caughtOnce = false;
            float until = Time.realtimeSinceStartup + 180f;
            while (DMSession.LastLeaveReason == null && Time.realtimeSinceStartup < until)
            {
                won |= State != null && State.RoundState == DMRoundState.Success;
                openSeen |= State != null && State.EscapeOpen;
                if (IsPlaying && State.TryGetObjective(DMObjectiveKind.Defeat, out DMObjectiveProgress line))
                {
                    monstersAsked = line.Target;
                    monstersGone = DMMonster.All.Count(m => m.Health.IsDefeated);
                }
                DMDoll host = DMDoll.ForClient(NetworkManager.ServerClientId);
                heardHost |= DMQuickTalk.Instance != null && DMQuickTalk.Instance.Said.Any(s => s.Who == NetworkManager.ServerClientId && s.Words == DMQuickTalk.Instance.Set.At(0));
                emoteSeen |= host != null && host.Emote.Current != null;
                if (!caughtOnce && DMViewCamera.Instance != null && DMViewCamera.Instance.FollowedBall != null)
                {
                    caughtOnce = true;
                    yield return WatchAndReturn();
                }
                fears = Mathf.Max(fears, DMFear.Scared.Count);
                askedToPurify |= IsPlaying && State.TryGetObjective(DMObjectiveKind.Purify, out _);
                if (IsPlaying)
                {
                    allCalm = DMFear.Scared.Count == 0;
                }
                // In a friend's pocket: seen by nobody, in the way of nobody.
                int inside = DMValuable.All.Count(v => v.IsPocketed && !v.GetComponentsInChildren<Renderer>().Any(r => r.enabled) && !v.GetComponentsInChildren<Collider>().Any(c => c.enabled));
                backAgain |= hidden >= 2 && inside == 0 && DMValuable.All.All(v => !v.IsPocketed);
                hidden = Mathf.Max(hidden, inside);
                if (won && InOpenWorkshop)
                {
                    break;
                }
                if (!shot && DMDoll.Local != null && DMDoll.Local.Grab.HeldTool is DMRangedWeapon weapon)
                {
                    shot = true;
                    yield return ShootOnce(weapon);
                }
                yield return null;
            }
            if (DMSession.LastLeaveReason != null)
            {
                Check(DMSession.LastLeaveReason == DMConnectionMessages.Kicked, "told_it_was_sent_away", DMSession.LastLeaveReason);
                yield break;
            }
            Check(emoteSeen, "saw_the_hosts_emote");
            Check(heardHost, "read_what_the_caught_host_said");
            Check(DMHudMoments.SawDelivery, "read_about_the_deliveries");
            // Only a quest with monsters to drive off shows it. The needle from the fight may be in there, too.
            Check(monstersAsked == 0 || (hidden >= 2 && backAgain), "saw_the_pocket", $"{hidden} hidden, back {backAgain}");
            // One swing may drive off two that stand together.
            Check(monstersGone >= monstersAsked, "saw_the_monsters_go", $"{monstersGone} of {monstersAsked}");
            Check(!askedToPurify || (fears > 0 && allCalm), "saw_the_fear_go", $"{fears} frightened");
            Check(openSeen && won, "saw_the_way_out_and_the_win", $"open {openSeen}, won {won}");
            yield return Expect(() => InOpenWorkshop && DMDoll.All.Count == crew - 1 && State.Players.Count == crew - 1, 30f, "back_in_workshop", () => $"{DMDoll.All.Count} dolls");
            Check(DMWorkshop.Instance.LastRound.IsSet && DMWorkshop.Instance.LastRound.Success, "sees_the_settlement", $"money {DMWorkshop.Instance.Money}");
            CheckTitles(crew - 1);
            int known = DMAntiqueBook.CountKnown(DMAntiqueBook.All(DMWorkshop.Instance.Rules));
            Check(DMWorkshop.Instance.LastRound.LootCount == 0 || known > 0, "wrote_in_the_antique_book", $"{known} kinds");
            Check(monstersAsked == 0 || DMMonsterBook.MetCount > 0, "wrote_in_the_monster_notebook", $"{DMMonsterBook.MetCount} met");
            yield return Expect(() => DMSession.LastLeaveReason != null, 30f, "told_the_room_closed", () => DMSession.LastLeaveReason);
        }
    }
}
