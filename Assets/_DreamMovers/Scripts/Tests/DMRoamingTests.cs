using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>The bell horse on its own in the house: it gets about, does not go back to one spot, and minds what it walks into.</summary>
    public class DMRoamingTests
    {
        const int Seed = 535117761;
        const string ScenePath = "Assets/_DreamMovers/Scenes/ProcGen.unity";

        static DMDoll Doll => DMDoll.Local;
        static DMBellHorse Horse => DMMonster.All.OfType<DMBellHorse>().First();
        static PLGGenerator Map => DMGameMode.Instance.Generator;

        static IEnumerator StartDream()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            typeof(PLGGenerator).GetField("seed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Map, Seed);
            typeof(PLGGenerator).GetField("newSeedEachRun", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Map, false);
            Assert.IsTrue(NetworkManager.Singleton.StartHost(), "host started");
            yield return Until(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && Doll != null, 40f, "the dream starts");
            DMGameMode.Instance.IgnoreAllDown = true;
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            Doll.ScriptedInput = new DMDollInput();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            return LeaveRoom();
        }

        /// <summary>The module of the map this is in, -1 for none.</summary>
        static int RoomAt(Vector3 position)
        {
            for (int i = 0; i < Map.Layout.Modules.Count; i++)
            {
                PLGPlacedModule placed = Map.Layout.Modules[i];
                Pose pose = Map.GetModulePose(i);
                Vector3 half = PLGSpace.ToUnity(Map.Modules[placed.Def].Size * 0.5f);
                Vector3 local = Quaternion.Inverse(pose.rotation) * (position - pose.position);
                if (!placed.Removed && Mathf.Abs(local.x) <= Mathf.Abs(half.x) && Mathf.Abs(local.z) <= Mathf.Abs(half.z))
                {
                    return i;
                }
            }
            return -1;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator LeftAloneItGetsAboutTheWholeHouse()
        {
            yield return StartDream();
            DMBellHorse horse = Horse;
            horse.ThinkPaused = false;
            Time.timeScale = 8f;
            var rooms = new HashSet<int>();
            float walked = 0f;
            Vector3 last = horse.transform.position;
            for (float until = Time.time + 240f; Time.time < until;)
            {
                yield return null;
                walked += Vector3.Distance(last, horse.transform.position);
                last = horse.transform.position;
                rooms.Add(RoomAt(last));
            }
            rooms.Remove(-1);
            int all = Map.Layout.Modules.Count(m => !m.Removed);
            Assert.Greater(walked, 150f, "it is on its feet most of the time");
            Assert.GreaterOrEqual(rooms.Count, all / 2, $"half of the {all} rooms and corridors in four minutes");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AfterASearchItWandersOnInsteadOfGoingBack()
        {
            yield return StartDream();
            DMBellHorse horse = Horse;
            horse.ThinkPaused = false;
            DMNoise.Report(horse.transform.position + horse.transform.forward * 3f, 20f, null);
            Assert.AreEqual(DMMonsterState.Charge, horse.State);
            Time.timeScale = 4f;
            yield return Until(() => horse.State == DMMonsterState.Search, 10f, "it ran there");
            yield return Until(() => horse.State != DMMonsterState.Search, 20f, "it has looked around");
            Assert.AreEqual(DMMonsterState.Patrol, horse.State, "on it goes from there");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AFaintSoundItGoesToSeeOnFoot()
        {
            yield return StartDream();
            DMBellHorse horse = Horse;
            Vector3 from = horse.transform.position;
            Assert.IsTrue(NavMesh.SamplePosition(from + horse.transform.forward * 5f, out NavMeshHit there, 3f, DMSafeZone.MonsterAreaMask));
            horse.ThinkPaused = false;
            DMNoise.Report(there.position, 7f, null, DMNoiseKind.Landing);
            Assert.AreEqual(DMMonsterState.Alert, horse.State, "first it listens");
            float nearest = float.MaxValue;
            for (float until = Time.time + 12f; Time.time < until && nearest > 1.6f;)
            {
                yield return null;
                Assert.AreNotEqual(DMMonsterState.Charge, horse.State, "no charge for one faint sound");
                nearest = Mathf.Min(nearest, Vector3.Distance(horse.transform.position, there.position));
            }
            Assert.Less(nearest, 1.6f, "then it walks over");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WalkingIntoADollItRearsBeforeItCatches()
        {
            yield return StartDream();
            DMBellHorse horse = Horse;
            horse.ThinkPaused = false;
            yield return Until(() => horse.State == DMMonsterState.Patrol && horse.Velocity.magnitude > 1f, 15f, "it sets off");
            horse.ThinkPaused = true;
            Vector3 beside = horse.transform.position + horse.transform.right * 1.6f;
            Doll.OwnerTeleport(beside + Vector3.up * 0.05f, 0f);
            yield return new WaitForSeconds(0.3f);
            horse.ThinkPaused = false;
            yield return null;
            Assert.AreEqual(DMMonsterState.Patrol, horse.State, "still, and not in its way: it goes past");
            Doll.OwnerTeleport(horse.transform.position + horse.transform.forward * 1.2f + Vector3.up * 0.05f, 0f);
            yield return Until(() => horse.State == DMMonsterState.Charge, 2f, "it ran into someone");
            Assert.IsTrue(horse.IsRearing, "the warning comes first");
            Assert.IsNotNull(Doll, "nobody is caught without one");
        }
    }
}
