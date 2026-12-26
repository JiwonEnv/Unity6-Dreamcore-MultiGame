using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers
{
    /// <summary>
    /// -dmcomeandgo=SECONDS, on a host (-dmhost) and its players (-dmclient; dev builds only): a room nobody stays in. The host
    /// goes from dream to dream and now and then closes the room and opens it again; the players knock, fool about for a
    /// moment and leave at any time, also while a scene loads. Everyone must always end up somewhere: in the room, or in the
    /// menu with nothing left of it and a reason to read. -dmendureseed=N rolls the dice. Give the host a little longer
    /// than the players. Logs "[DMComeAndGo]" lines and quits (exit code 1 on any failure).
    /// </summary>
    public class DMComeAndGo : MonoBehaviour
    {
        /// <summary>The room and its people have to agree again after this long (s).</summary>
        const float SettleSeconds = 8f;

        float seconds;
        bool hosts;
        System.Random dice;
        DMFoolingAbout fooling;
        int failures;
        int rooms;
        int dreams;
        int visits;
        /// <summary>Why this player was not let in or had to go, and how often.</summary>
        readonly Dictionary<string, int> reasons = new Dictionary<string, int>();
        bool ended;
        string wrong;
        float wrongSince;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfAsked()
        {
            if (!DMArgs.TryGet("dmcomeandgo=", out string text) || !float.TryParse(text, out float seconds))
            {
                return;
            }
            // Never the player's own settings or save.
            DMSettings.PathOverride = Path.Combine(Application.temporaryCachePath, $"settings_comeandgo_{System.Guid.NewGuid():N}.json");
            DMSettings.Reload();
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            var test = new GameObject("DM Come And Go").AddComponent<DMComeAndGo>();
            test.seconds = seconds;
            test.hosts = DMArgs.Has("dmhost");
            test.dice = new System.Random(DMArgs.TryGet("dmendureseed=", out string seed) && int.TryParse(seed, out int number) ? number : 1);
            DontDestroyOnLoad(test.gameObject);
        }

        static NetworkManager Net => NetworkManager.Singleton;
        static DMGameState State => DMGameState.Instance;
        static bool IsPlaying => State != null && State.RoundState == DMRoundState.Playing;
        static bool CanLeaveHere => DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null;

        /// <summary>In the room and part of it.</summary>
        static bool IsIn => Net != null && Net.IsConnectedClient && State != null && State.TryGetPlayer(Net.LocalClientId, out _);

        /// <summary>An error inside the check itself ends it without a word: then it is stopped here.</summary>
        void Update()
        {
            const float longest = 120f;
            if (Time.realtimeSinceStartup > seconds + longest && !ended)
            {
                Fail($"never came to an end (in {SceneManager.GetActiveScene().name}, {fooling?.Doing})");
                Finish();
            }
        }

        IEnumerator Start()
        {
            fooling = new DMFoolingAbout(dice, Fail);
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && failures < 10)
            {
                yield return hosts ? KeepRoom(until) : Visit();
            }
            Finish();
        }

        void Finish()
        {
            ended = true;
            foreach (KeyValuePair<string, int> problem in DMProblemLog.Kinds)
            {
                Fail($"in the log {problem.Value} times: {problem.Key}");
            }
            string did = hosts ? $"{rooms} rooms, {dreams} dreams" : $"{visits} visits; " + string.Join(", ", reasons.Select(r => $"{r.Value}x {r.Key}"));
            Debug.Log($"[DMComeAndGo] {(failures == 0 ? "ALL FINE" : failures + " FAILED")} {(hosts ? "host" : "player")}: {did}");
            Application.Quit(failures == 0 ? 0 : 1);
        }

        void Fail(string what)
        {
            failures++;
            Debug.Log($"[DMComeAndGo] FAIL {what}");
        }

        IEnumerator WaitFor(System.Func<bool> done, float most, string what)
        {
            float until = Time.realtimeSinceStartup + most;
            while (!done() && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }
            if (!done())
            {
                Fail($"waited in vain for {what} (in {SceneManager.GetActiveScene().name}, round {(State != null ? State.RoundState.ToString() : "none")})");
            }
        }

        // ---- The host ----

        IEnumerator KeepRoom(float until)
        {
            if (rooms > 0)
            {
                DMSession.AskFromCommandLine();
                DMSession.EnterAskedRoom();
            }
            DMSession.AllowJoinDuringRound = true;
            rooms++;
            yield return WaitFor(() => DMRoomFlow.InWaitingRoom && CanLeaveHere, 90f, "the waiting room");
            if (DMRoomFlow.InWaitingRoom)
            {
                DMRoomFlow.EnterWorkshop();
            }
            // Closes at any moment, whatever is going on.
            float closes = Time.realtimeSinceStartup + fooling.Between(20f, 90f);
            Coroutine play = StartCoroutine(PlayDreams());
            while (Time.realtimeSinceStartup < Mathf.Min(closes, until))
            {
                CheckPeople();
                yield return null;
            }
            StopCoroutine(play);
            DMSession.Leave();
            yield return CheckMenu();
        }

        IEnumerator PlayDreams()
        {
            while (true)
            {
                yield return WaitFor(() => DMRoomFlow.InWorkshop && DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen && CanLeaveHere, 90f, "the workshop");
                yield return new WaitForSeconds(fooling.Between(0f, 4f));
                DMWorkshop workshop = DMWorkshop.Instance;
                int[] open = Enumerable.Range(0, workshop.Offers.Count).Where(workshop.CanDepart).ToArray();
                if (open.Length == 0 || !DMDeparture.Instance.Begin(open[dice.Next(open.Length)]))
                {
                    yield return null;
                    continue;
                }
                // Called off when someone comes in or goes meanwhile.
                yield return new WaitUntil(() => !DMDeparture.Instance.IsCounting);
                if (!DMRoomFlow.IsChangingScene)
                {
                    continue;
                }
                dreams++;
                yield return WaitFor(() => IsPlaying, 90f, "the dream");
                for (float end = Time.time + fooling.Between(5f, 25f); IsPlaying && Time.time < end;)
                {
                    if (DMDoll.All.Count > 0 && fooling.Chance(0.15))
                    {
                        DMDoll.All[dice.Next(DMDoll.All.Count)].Down();
                    }
                    yield return DMDoll.Local != null ? fooling.DoSomething() : null;
                }
                DMGameMode.Instance.SoloGetUp.Left = 0;
                while (IsPlaying)
                {
                    // Also those who come in just now.
                    foreach (DMDoll doll in DMDoll.All.ToArray())
                    {
                        doll.Down();
                    }
                    yield return new WaitForSeconds(0.2f);
                }
            }
        }

        /// <summary>Host: everyone in the room is on the list and has a body, and nobody else.</summary>
        void CheckPeople()
        {
            string now = null;
            if (Net != null && Net.IsListening && State != null && !DMRoomFlow.IsChangingScene && !DMDoorkeeper.HasPendingJoins)
            {
                var listed = new List<ulong>();
                foreach (DMPlayerEntry player in State.Players)
                {
                    listed.Add(player.ClientId);
                }
                bool bodies = IsPlaying || DMRoomFlow.InWaitingRoom;
                now = !listed.OrderBy(id => id).SequenceEqual(Net.ConnectedClientsIds.OrderBy(id => id)) ? $"list {string.Join(",", listed)}, connected {string.Join(",", Net.ConnectedClientsIds)}"
                    : DMDoll.All.Any(doll => !listed.Contains(doll.OwnerClientId)) ? "a doll of someone who is gone"
                    : bodies && listed.Any(id => DMDoll.ForClient(id) == null && DMCottonBall.ForClient(id) == null) ? "someone without a body"
                    : null;
            }
            if (now == null || wrong == null)
            {
                wrongSince = Time.realtimeSinceStartup;
            }
            wrong = now;
            if (wrong != null && Time.realtimeSinceStartup - wrongSince > SettleSeconds)
            {
                Fail($"{wrong} in {SceneManager.GetActiveScene().name}, round {State.RoundState}");
                wrong = null;
            }
        }

        // ---- A player ----

        IEnumerator Visit()
        {
            if (!DMSession.InRoom)
            {
                DMSession.Join("127.0.0.1");
            }
            if (fooling.Chance(0.2))
            {
                // Thinks better of it, wherever that is.
                yield return new WaitForSecondsRealtime(fooling.Between(0f, 3f));
            }
            else
            {
                yield return WaitFor(() => IsIn || !DMSession.InRoom, 80f, "an answer from the host");
                if (IsIn)
                {
                    visits++;
                }
                for (float until = Time.realtimeSinceStartup + fooling.Between(0.2f, 30f); IsIn && Time.realtimeSinceStartup < until;)
                {
                    yield return DMDoll.Local != null ? fooling.DoSomething() : null;
                }
            }
            if (DMSession.InRoom)
            {
                DMSession.Leave();
            }
            else
            {
                string reason = DMSession.LastLeaveReason;
                if (string.IsNullOrEmpty(reason))
                {
                    Fail("back in the menu without a word");
                    reason = "?";
                }
                reasons.TryGetValue(reason, out int times);
                reasons[reason] = times + 1;
            }
            yield return CheckMenu();
            yield return new WaitForSecondsRealtime(fooling.Between(0f, 4f));
        }

        IEnumerator CheckMenu()
        {
            yield return WaitFor(() => !DMSession.InRoom && SceneManager.GetActiveScene().name == DMSession.MenuScene, 30f, "the menu");
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }
            if (Net != null || State != null || DMDoll.All.Count > 0 || DMRoomFlow.IsChangingScene || Time.timeScale != 1f || SceneManager.sceneCount != 1)
            {
                Fail($"left over in the menu: network {Net != null}, room {State != null}, {DMDoll.All.Count} dolls, on the way {DMRoomFlow.IsChangingScene}, time {Time.timeScale}, {SceneManager.sceneCount} scenes");
            }
        }
    }
}
