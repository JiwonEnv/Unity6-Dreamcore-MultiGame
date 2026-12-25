using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Profiling;

namespace DreamMovers
{
    /// <summary>
    /// -dmendure=QUEST (DMQuest_DeepManor; dev builds only): solo dreams of this quest one after another, each with another
    /// map, with a doll that does things at random while the monsters hunt it. Before it starts, everything the tasks need has
    /// to be within reach; then nobody may fall out of the world, the tasks have to come to an end, and nothing may be
    /// written to the log as an error. Logs "[DMEndure]" lines and quits (exit code 1 on any failure).
    /// -dmendureseed=N the first map, -dmendurerounds=N how many, -dmendureseconds=N of fooling about in each.
    /// The same numbers give the same maps and the same doings, though not the same physics.
    /// </summary>
    public class DMEndurance : MonoBehaviour
    {
        string quest;
        int firstSeed;
        int rounds;
        int seconds;
        int failures;
        System.Random dice;
        string doing = "";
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
            DMOutGameUI.Instance.PlaySolo();
            yield return WaitFor(() => DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && Doll != null, 60f, "the waiting room");
            Doll.ServerInteract();
            yield return WaitFor(() => InOpenWorkshop, 60f, "the workshop");
            for (int i = 0; i < rounds && failures == 0; i++)
            {
                yield return PlayRound(firstSeed + i);
            }
            foreach (KeyValuePair<string, int> problem in DMProblemLog.Kinds)
            {
                Fail($"in the log {problem.Value} times: {problem.Key}");
            }
            Debug.Log($"[DMEndure] {(failures == 0 ? "ALL FINE" : failures + " FAILED")} {quest} from seed {firstSeed}");
            Application.Quit(failures == 0 ? 0 : 1);
        }

        IEnumerator PlayRound(int seed)
        {
            dice = new System.Random(seed);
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
            CheckReach(seed);
            string tasks = string.Join(", ", State.Objectives.AsNativeArray().ToArray().Select(line => line.Label));
            float began = Time.time;
            while (IsPlaying && Doll != null && Time.time - began < seconds)
            {
                yield return DoSomething();
                CheckPlaces(seed);
            }
            bool caught = Doll == null || !IsPlaying;
            if (!caught)
            {
                yield return Finish(seed);
            }
            yield return WaitFor(() => !IsPlaying, 10f, $"the end of seed {seed}");
            Debug.Log($"[DMEndure] seed {seed}: {(State != null ? State.RoundState.ToString() : "no state")} after {Time.time - began:0} s ({tasks})");
            yield return WaitFor(() => InOpenWorkshop, 40f, $"the workshop after seed {seed}");
            yield return Resources.UnloadUnusedAssets();
            System.GC.Collect();
            Debug.Log($"[DMEndure] left over: {FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length} objects, " +
                $"{Resources.FindObjectsOfTypeAll<Mesh>().Length} meshes, {Resources.FindObjectsOfTypeAll<Material>().Length} materials, " +
                $"{Resources.FindObjectsOfTypeAll<Texture>().Length} textures, {Profiler.GetTotalAllocatedMemoryLong() >> 20} MB, managed {System.GC.GetTotalMemory(false) >> 20} MB");
        }

        // ---- What has to hold ----

        /// <summary>A way on foot from the start to within an arm of everything the tasks need.</summary>
        void CheckReach(int seed)
        {
            foreach (DMObjectiveProgress line in State.Objectives)
            {
                if (line.Target <= 0)
                {
                    Fail($"seed {seed}: nothing to do for '{line.Label}'");
                }
            }
            foreach (DMValuable item in DMValuable.All.Where(v => State.Wants(v) || v.IsScared || v is IDMHandTool))
            {
                CheckWayTo(seed, item.transform.position, item.Title);
            }
            DMStainField stains = DMStainField.Instance;
            for (int i = 0; stains != null && i < stains.Count; i++)
            {
                CheckWayTo(seed, stains[i].Position, $"stain {i}");
            }
        }

        void CheckWayTo(int seed, Vector3 goal, string what)
        {
            const float arm = 1.5f;
            var way = new NavMeshPath();
            if (!NavMesh.SamplePosition(Doll.transform.position, out NavMeshHit from, arm, NavMesh.AllAreas) || !NavMesh.SamplePosition(goal, out NavMeshHit to, arm, NavMesh.AllAreas)
                || !NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, way) || way.status != NavMeshPathStatus.PathComplete)
            {
                Fail($"seed {seed}: no way to {what} at {goal}");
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

        // ---- Fooling about ----

        bool Chance(double of) => dice.NextDouble() < of;

        float Between(float least, float most) => Mathf.Lerp(least, most, (float)dice.NextDouble());

        void Update()
        {
            if (Doll != null && Doll.IsGrounded)
            {
                lastStood = $"{Doll.transform.position} while {doing}";
            }
        }

        IEnumerator DoSomething()
        {
            if (Doll == null)
            {
                yield break;
            }
            if (Doll.IsHiding)
            {
                doing = "climbing out of a wardrobe";
                yield return new WaitForSeconds(Between(0.2f, 2f));
                yield return Press(new DMDollInput { Interact = true });
                yield break;
            }
            switch (dice.Next(8))
            {
                case 0 when DMHidingSpot.All.Count > 0:
                    DMHidingSpot spot = DMHidingSpot.All[dice.Next(DMHidingSpot.All.Count)];
                    GoTo(spot.transform.position + spot.transform.forward * 1.2f, spot.transform.position);
                    doing = "climbing into a wardrobe";
                    yield return Press(new DMDollInput { Interact = true });
                    break;
                case 1:
                    yield return Press(new DMDollInput { Pocket = dice.Next(1, 5) });
                    break;
                case 2:
                    yield return Press(new DMDollInput { UseSlot = dice.Next(1, 3) });
                    break;
                case 3:
                    yield return Press(new DMDollInput { Drop = true });
                    break;
                default:
                    if (Doll.Grab.HeldValuable == null && DMValuable.All.Count > 0)
                    {
                        DMValuable item = DMValuable.All[dice.Next(DMValuable.All.Count)];
                        if (!item.IsPocketed && !item.IsExtracted)
                        {
                            GoTo(item.transform.position + Quaternion.Euler(0f, Between(0f, 360f), 0f) * Vector3.forward * (item.Size.z * 0.5f + 0.7f), item.transform.position);
                            yield return Press(Chance(0.3) ? new DMDollInput { Interact = true } : new DMDollInput { GrabPressed = true });
                        }
                    }
                    if (Doll == null)
                    {
                        break;
                    }
                    doing = "walking about with " + (Doll.Grab.HeldValuable != null ? Doll.Grab.HeldValuable.name : "nothing");
                    yield return Wander(Between(0.8f, 3f));
                    if (Doll != null && Chance(0.6))
                    {
                        yield return Press(Chance(0.5) ? new DMDollInput { GrabPressed = true } : new DMDollInput { GrabReleased = true });
                    }
                    break;
            }
        }

        static void GoTo(Vector3 place, Vector3 lookAt)
        {
            if (!NavMesh.SamplePosition(place, out NavMeshHit free, 1.5f, NavMesh.AllAreas))
            {
                return;
            }
            Vector3 to = lookAt - (free.position + Vector3.up * 0.9f);
            Doll.OwnerTeleport(free.position + Vector3.up * 0.05f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            Doll.OwnerSetPitch(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
        }

        static IEnumerator Press(DMDollInput input)
        {
            yield return new WaitForSeconds(0.15f);
            if (Doll == null)
            {
                yield break;
            }
            Doll.ScriptedInput = input;
            yield return null;
            if (Doll != null)
            {
                Doll.ScriptedInput = new DMDollInput();
            }
            yield return new WaitForSeconds(0.15f);
        }

        IEnumerator Wander(float time)
        {
            var move = new Vector2(Between(-0.5f, 0.5f), 1f);
            float turn = Between(-120f, 120f);
            bool sprint = Chance(0.5);
            bool crouch = !sprint && Chance(0.3);
            bool rotate = Chance(0.2);
            float reach = Between(-1f, 1f);
            for (float until = Time.time + time; Time.time < until && Doll != null;)
            {
                Doll.ScriptedInput = new DMDollInput
                {
                    Move = move, Look = new Vector2(turn * Time.deltaTime, 0f), Sprint = sprint, Crouch = crouch, Rotate = rotate,
                    HoldDistance = reach * Time.deltaTime, Jump = Chance(0.02)
                };
                yield return null;
            }
            if (Doll != null)
            {
                Doll.ScriptedInput = new DMDollInput();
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
                yield return Press(new DMDollInput { Interact = true });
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
                Doll.Down();
                DMGameMode.Instance.IgnoreAllDown = false;
                yield break;
            }
            Transform exit = DMGameMode.Instance.Generator.transform;
            Doll.OwnerTeleport(exit.TransformPoint(new Vector3(0f, 0.05f, -2f)), exit.eulerAngles.y);
        }
    }
}
