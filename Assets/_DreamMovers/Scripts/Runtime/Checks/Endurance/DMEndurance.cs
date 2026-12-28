using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;

namespace DreamMovers
{
    /// <summary>
    /// -dmendure=QUEST (DMQuest_DeepManor; dev builds only): solo dreams of this quest one after another, each with another
    /// map, with a doll that does things at random while the monsters hunt it. Before it starts, everything the tasks need has
    /// to be within reach; then nobody may fall out of the world, the tasks have to come to an end, and nothing may be
    /// written to the log as an error. Logs "[DMEndure]" lines and quits (exit code 1 on any failure).
    /// -dmendureseed=N the first map, -dmendurerounds=N how many, -dmendureseconds=N of fooling about in each
    /// (0: only look at each map, <see cref="DMMapCheck"/>).
    /// The same numbers give the same maps and the same doings, though not the same physics.
    /// </summary>
    public class DMEndurance : MonoBehaviour
    {
        string quest;
        int firstSeed;
        int rounds;
        int seconds;
        int failures;
        /// <summary>Managed memory left over after each dream (MB).</summary>
        readonly List<long> leftOver = new List<long>();
        DMFoolingAbout fooling;
        /// <summary>Where the doll last stood on something, and what it was doing.</summary>
        string lastStood = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfAsked()
        {
            if (!DMArgs.TryGet("dmendure=", out string name))
            {
                return;
            }
            // Never the player's own settings or save.
            DMSettings.PathOverride = Path.Combine(Application.temporaryCachePath, $"settings_endure_{System.Guid.NewGuid():N}.json");
            DMSettings.Reload();
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            var test = new GameObject("DM Endurance").AddComponent<DMEndurance>();
            test.quest = name;
            test.firstSeed = Number("dmendureseed=", 1);
            test.rounds = Number("dmendurerounds=", 2);
            test.seconds = Number("dmendureseconds=", 25);
            DontDestroyOnLoad(test.gameObject);
        }

        static int Number(string flag, int otherwise) => DMArgs.TryGet(flag, out string text) && int.TryParse(text, out int number) ? number : otherwise;

        static DMGameState State => DMGameState.Instance;
        static DMDoll Doll => DMDoll.Local;
        static bool IsPlaying => State != null && State.RoundState == DMRoundState.Playing;
        static bool InOpenWorkshop => DMRoomFlow.InWorkshop && DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen
            && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && Doll != null;

        void Fail(string what)
        {
            failures++;
            Debug.Log($"[DMEndure] FAIL {what}");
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
                Fail("waited in vain for " + what);
            }
        }

        IEnumerator Start()
        {
            yield return WaitFor(() => DMOutGameUI.Instance != null, 30f, "the menu");
            DMOutGameUI.Instance.PlaySolo(true);
            yield return WaitFor(() => DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && Doll != null, 60f, "the waiting room");
            Doll.ServerInteract();
            yield return WaitFor(() => InOpenWorkshop, 60f, "the workshop");
            // Only looking at maps: every one of them, whatever is wrong with the ones before.
            for (int i = 0; i < rounds && (failures == 0 || seconds == 0); i++)
            {
                yield return PlayRound(firstSeed + i);
            }
            CheckMemory();
            foreach (KeyValuePair<string, int> problem in DMProblemLog.Kinds)
            {
                Fail($"in the log {problem.Value} times: {problem.Key}");
            }
            Debug.Log($"[DMEndure] {(failures == 0 ? "ALL FINE" : failures + " FAILED")} {quest} from seed {firstSeed}");
            Application.Quit(failures == 0 ? 0 : 1);
        }

        IEnumerator PlayRound(int seed)
        {
            fooling = new DMFoolingAbout(new System.Random(seed), Fail);
            // The host's choice stays, so three dreams in a row have every strength.
            DMWorkshop.Instance.NextStrength();
            string strength = DMWorkshop.Instance.Strength != null ? DMWorkshop.Instance.Strength.name : "no strength";
            if (!DMWorkshop.Instance.DebugDepart(quest, seed))
            {
                Fail($"seed {seed}: could not leave for {quest}");
                yield break;
            }
            yield return WaitFor(() => (IsPlaying && Doll != null) || (State != null && State.AbortReason.Length > 0), 60f, $"the dream of seed {seed}");
            if (!IsPlaying)
            {
                Fail($"seed {seed}: no dream, {State.AbortReason}");
                yield break;
            }
            yield return new DMMapCheck(what => Fail($"seed {seed}: {what}")).Run();
            if (seconds == 0)
            {
                DMGameMode.Instance.SoloGetUp.Left = 0;
                Doll.Down();
            }
            string tasks = string.Join(", ", State.Objectives.AsNativeArray().ToArray().Select(line => line.Label));
            float began = Time.time;
            while (IsPlaying && Time.time - began < seconds)
            {
                // Caught alone it gets up again by itself.
                yield return Doll != null ? fooling.DoSomething() : null;
                CheckPlaces(seed);
            }
            // Not any more from here on: one who lies there now ends the dream.
            DMGameMode.Instance.SoloGetUp.Left = 0;
            if (IsPlaying && Doll != null)
            {
                yield return Finish(seed);
            }
            yield return WaitFor(() => !IsPlaying, 10f, $"the end of seed {seed}");
            Debug.Log($"[DMEndure] seed {seed}: {(State != null ? State.RoundState.ToString() : "no state")} after {Time.time - began:0} s ({strength}; {tasks})");
            yield return WaitFor(() => InOpenWorkshop, 40f, $"the workshop after seed {seed}");
            yield return Resources.UnloadUnusedAssets();
            System.GC.Collect();
            leftOver.Add(System.GC.GetTotalMemory(true) >> 20);
            Debug.Log($"[DMEndure] left over: {FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length} objects, " +
                $"{Resources.FindObjectsOfTypeAll<Mesh>().Length} meshes, {Resources.FindObjectsOfTypeAll<Material>().Length} materials, " +
                $"{Resources.FindObjectsOfTypeAll<Texture>().Length} textures, {Profiler.GetTotalAllocatedMemoryLong() >> 20} MB, managed {System.GC.GetTotalMemory(false) >> 20} MB");
        }

        // ---- What has to hold ----

        /// <summary>Something that holds on to the dreams it was in shows only after many of them. The first two still load things.</summary>
        void CheckMemory()
        {
            const float most = 2f;
            if (leftOver.Count >= 5)
            {
                float each = (leftOver[leftOver.Count - 1] - leftOver[1]) / (float)(leftOver.Count - 2);
                if (each > most)
                {
                    Fail($"every dream leaves {each:0.0} MB behind: {string.Join(", ", leftOver)}");
                }
            }
        }

        void CheckPlaces(int seed)
        {
            const float below = 5f;
            float floor = DMGameMode.Instance.Generator.transform.position.y;
            if (Doll != null && !(Doll.transform.position.y > floor - below))
            {
                Fail($"seed {seed}: the doll fell out of the world, last stood at {lastStood}");
                Doll.OwnerTeleport(DMGameMode.Instance.Generator.transform.position + Vector3.up * 0.1f, 0f);
            }
            foreach (DMMonster monster in DMMonster.All)
            {
                if (!(monster.transform.position.y > floor - below))
                {
                    Fail($"seed {seed}: {monster.DisplayName} fell out of the world at {monster.transform.position}");
                }
            }
        }

        void Update()
        {
            if (Doll != null && Doll.IsGrounded)
            {
                lastStood = $"{Doll.transform.position} while {fooling?.Doing}";
            }
        }

        // ---- To the end ----

        /// <summary>What the tasks still want is done by the server, then the doll stands at the way out.</summary>
        IEnumerator Finish(int seed)
        {
            // From here on it is about the tasks.
            DMGameMode.Instance.IgnoreAllDown = true;
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            if (Doll.IsHiding)
            {
                yield return DMFoolingAbout.Press(new DMDollInput { Interact = true });
            }
            for (float until = Time.time + 40f; Time.time < until && IsPlaying && !State.EscapeOpen;)
            {
                DMStainField stains = DMStainField.Instance;
                for (int i = 0; stains != null && i < stains.Count; i++)
                {
                    stains.ServerScrub(i, float.MaxValue, DMCleaningToolKind.Mop);
                }
                if (State.TryGetObjective(DMObjectiveKind.Defeat, out DMObjectiveProgress line) && !line.IsComplete)
                {
                    foreach (DMMonster monster in DMMonster.All)
                    {
                        monster.Health.ServerHit(new DMDefeatHit(monster.Health.Max, 0f, Doll.transform.position));
                    }
                }
                foreach (DMFear fear in DMFear.Scared.ToArray())
                {
                    fear.ServerSoothe(1f);
                }
                DMValuable next = DMValuable.All.FirstOrDefault(v => State.Wants(v) && v.CanExtract && !v.IsExtracted);
                if (next != null)
                {
                    Doll.Grab.ServerDropHeld();
                    if (next.IsPocketed)
                    {
                        Doll.Pocket.ServerEmpty();
                    }
                    next.ServerPlace(DMExtractionZone.Instance.transform.position + Vector3.up * (next.Size.y * 0.5f + 0.1f), Quaternion.identity);
                }
                yield return new WaitForSeconds(0.7f);
            }
            if (!State.EscapeOpen)
            {
                Fail($"seed {seed}: the tasks could not be finished: " + string.Join(", ", State.Objectives.AsNativeArray().ToArray().Select(l => l.Label)));
                DMGameMode.Instance.SoloGetUp.Left = 0;
                Doll.Down();
                DMGameMode.Instance.IgnoreAllDown = false;
                yield break;
            }
            Transform exit = DMGameMode.Instance.Generator.transform;
            Doll.OwnerTeleport(exit.TransformPoint(new Vector3(0f, 0.05f, -2f)), exit.eulerAngles.y);
        }
    }
}
