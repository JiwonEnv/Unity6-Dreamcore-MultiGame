using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProcLevelGen;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>The butler looking for a doll it lost: where it thinks the doll went, and what it does when one half shows.</summary>
    public class DMSearchTests
    {
        const int Seed = 535117761;
        const string ScenePath = "Assets/_DreamMovers/Scenes/ProcGen.unity";

        static DMDoll Doll => DMDoll.Local;
        static DMButler Butler => DMMonster.All.OfType<DMButler>().First();
        static Transform Hall => DMGameMode.Instance.Generator.transform;

        static IEnumerator StartDream()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            PLGGenerator generator = DMGameMode.Instance.Generator;
            typeof(PLGGenerator).GetField("seed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, Seed);
            typeof(PLGGenerator).GetField("newSeedEachRun", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, false);
            Assert.IsTrue(NetworkManager.Singleton.StartHost(), "host started");
            yield return Until(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && Doll != null, 40f, "the dream starts");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            Doll.ScriptedInput = new DMDollInput();
        }

        [UnityTearDown]
        public IEnumerator TearDown() => LeaveRoom();

        /// <summary>Somewhere on open floor: four metres to walk and to see that way, and two the other way.</summary>
        static void OpenFloor(out Vector3 at, out Vector3 ahead)
        {
            int mask = DMSafeZone.MonsterAreaMask;
            for (float x = -7f; x <= 7f; x += 1f)
            {
                for (float z = -7f; z <= 7f; z += 1f)
                {
                    if (!NavMesh.SamplePosition(Hall.TransformPoint(new Vector3(x, 0f, z)), out NavMeshHit hit, 0.4f, mask))
                    {
                        continue;
                    }
                    for (int turn = 0; turn < 8; turn++)
                    {
                        at = hit.position;
                        ahead = Quaternion.Euler(0f, turn * 45f, 0f) * Vector3.forward;
                        Vector3 there = at + ahead * 4f;
                        if (!NavMesh.Raycast(at, there, out _, mask) && !NavMesh.Raycast(at, at - ahead * 2f, out _, mask)
                            && !DMPhysics.Linecast(at + Vector3.up * 1.7f, there + Vector3.up * 0.3f, null, out _)
                            && !DMSafeZone.Contains(at + Vector3.up * 0.5f) && !DMSafeZone.Contains(at + ahead * 3f + Vector3.up * 0.5f))
                        {
                            return;
                        }
                    }
                }
            }
            at = ahead = Vector3.zero;
            Assert.Fail("no open floor in the hall");
        }

        static float YawOf(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;

        /// <summary>How far the meter gets in a second of looking at the doll so many metres away.</summary>
        static IEnumerator Noticed(DMButler butler, Vector3 at, Vector3 ahead, float metres, bool staring, System.Action<float> tell)
        {
            Doll.OwnerTeleport(at + ahead * metres + Vector3.up * 0.05f, 0f);
            yield return new WaitForSeconds(0.4f);
            var fresh = new DMPerception(butler.Profile.awareness);
            DMSightSense eyes = butler.GetComponent<DMSightSense>();
            fresh.Look(eyes, ahead, 1f, 1f, staring);
            tell(fresh.SuspicionOf(Doll));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WhileItStaresThereIsAMomentToHideButNotRightInFrontOfIt()
        {
            yield return StartDream();
            DMButler butler = Butler;
            OpenFloor(out Vector3 at, out Vector3 ahead);
            butler.ServerPlace(at, YawOf(ahead));
            at = butler.transform.position;
            float walking = 0f, staring = 0f, near = 0f;
            yield return Noticed(butler, at, ahead, 3.8f, false, m => walking = m);
            yield return Noticed(butler, at, ahead, 3.8f, true, m => staring = m);
            yield return Noticed(butler, at, ahead, 2f, true, m => near = m);
            Assert.Greater(walking, 0.1f, "in view");
            Assert.Greater(staring, 0f, "it still notices");
            Assert.Less(staring, walking * 0.5f, "but slowly");
            Assert.Greater(near, staring * 2f, "right in front of it there is no mercy");
        }

        /// <summary>How long until it turns from the doll it is after to one half as far away (99: it never does).</summary>
        static IEnumerator TimeToTurn(DMButler butler, DMDoll first, DMDoll near, Vector3 aside, Vector3 at, Vector3 ahead, System.Action<float> tell)
        {
            near.OwnerTeleport(aside, 0f);
            first.OwnerTeleport(at + ahead * 3.8f + Vector3.up * 0.05f, 0f);
            butler.ServerResumePatrol();
            butler.Perception.Reset();
            butler.ServerPlace(at, YawOf(ahead));
            butler.ThinkPaused = false;
            yield return Until(() => butler.State == DMMonsterState.Chase, 6f, "it is after the first doll");
            Assert.AreEqual(first, butler.Attention);
            // Uneasy, it had walked up already: back to where it began.
            butler.ServerPlace(at, YawOf(ahead));
            near.OwnerTeleport(at + ahead * 1.5f + Vector3.up * 0.05f, 0f);
            float from = Time.time;
            float turned = 99f;
            while (Time.time - from < 4f && butler.State == DMMonsterState.Chase && turned > 90f)
            {
                yield return null;
                turned = near != null && butler.Attention == near ? Time.time - from : turned;
            }
            butler.ThinkPaused = true;
            tell(turned);
        }

        /// <summary>All the chance on the cells that lie this way of start.</summary>
        static float ChanceThatWay(DMWhereabouts map, Vector3 start, Vector3 way)
        {
            float all = 0f;
            for (int i = 0; i < map.Count; i++)
            {
                all += Vector3.Dot(map.CellAt(i) - start, way) > 0.5f ? map.ChanceAt(i) : 0f;
            }
            return all;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ItGuessesWhereTheDollWentAndRulesOutWhatItSees()
        {
            yield return StartDream();
            DMSearchSettings settings = Butler.Profile.search;
            Assert.IsTrue(settings.guesses);
            OpenFloor(out Vector3 start, out Vector3 ahead);
            Butler.ServerPlace(start, YawOf(ahead));
            yield return null;
            start = Butler.transform.position;
            var map = new DMWhereabouts();
            map.Begin(settings, start, ahead, 1f, DMSafeZone.MonsterAreaMask);
            Assert.Greater(map.Count, 20, "cells around it");
            Assert.Greater(ChanceThatWay(map, start, ahead), ChanceThatWay(map, start, -ahead) * 1.5f, "rather the way it was heading");
            float farthest = Enumerable.Range(0, map.Count).Where(i => map.ChanceAt(i) > 0f).Max(i => Vector3.Distance(map.CellAt(i), start));
            Assert.Less(farthest, settings.guessSpeed + 0.5f, "no further than it can have run");

            // A good look ahead: that half is ruled out, and it goes to look behind.
            DMSightSense eyes = Butler.GetComponent<DMSightSense>();
            float before = ChanceThatWay(map, start, ahead);
            for (int i = 0; i < 60; i++)
            {
                map.Look(eyes, ahead, 0.11f);
            }
            Assert.Less(ChanceThatWay(map, start, ahead), before * 0.6f, "seen for itself");
            Assert.IsTrue(map.TryNext(start, out Vector3 spot));
            Assert.Less(Vector3.Dot(spot - start, ahead), 1f, "not where it just looked");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ItTurnsToSomeoneMuchNearerThanTheDollItIsAfter()
        {
            yield return StartDream();
            DMButler butler = Butler;
            OpenFloor(out Vector3 at, out Vector3 ahead);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_DreamMovers/Gameplay/DollPlayer.prefab");
            // The second one becomes the local doll of this machine: keep hold of the first.
            DMDoll first = Doll;
            Vector3 aside = first.transform.position + Vector3.up * 0.05f;
            DMDoll near = Object.Instantiate(prefab, aside, Quaternion.identity).GetComponent<DMDoll>();
            near.NetworkObject.Spawn(true);
            DMAwarenessSettings awareness = butler.Profile.awareness;
            var walk = (DMButlerProfile)butler.Profile;
            float share = awareness.switchNearerShare;
            float speed = walk.chaseSpeed;
            float once = 99f;
            float never = 0f;
            try
            {
                // So slow that it does not simply bump into the nearer one.
                walk.chaseSpeed = 0.25f;
                yield return TimeToTurn(butler, first, near, aside, at, ahead, t => once = t);
                awareness.switchNearerShare = 0f;
                yield return TimeToTurn(butler, first, near, aside, at, ahead, t => never = t);
            }
            finally
            {
                walk.chaseSpeed = speed;
                awareness.switchNearerShare = share;
            }
            Assert.Less(once, 3.5f, "it turns to the one under its nose");
            Assert.Greater(once, 0.3f, "not in the blink of an eye");
            Assert.Greater(never, 90f, "turned off: one doll at a time");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheHorseLooksWhereItHearsSomethingFaintWhileSearching()
        {
            yield return StartDream();
            DMBellHorse horse = DMMonster.All.OfType<DMBellHorse>().First();
            OpenFloor(out Vector3 at, out Vector3 ahead);
            horse.ServerPlace(at, YawOf(ahead));
            at = horse.transform.position;
            horse.ThinkPaused = false;
            DMNoise.Report(at - ahead * 2f, 5f, null, DMNoiseKind.Landing);
            Assert.AreEqual(DMMonsterState.Alert, horse.State, "one faint sound: it listens");
            DMNoise.Report(at - ahead * 2f, 10f, null, DMNoiseKind.Landing);
            yield return Until(() => horse.State == DMMonsterState.Search, 8f, "it ran there and looks around");
            Vector3 there = at + ahead * 3f;
            DMNoise.Report(there, 6f, null, DMNoiseKind.Landing);
            Assert.AreEqual(DMMonsterState.Search, horse.State, "no charge for a faint sound");
            Vector3 from = horse.transform.position;
            yield return Until(() => Vector3.Distance(horse.transform.position, from) > 0.5f, 2f, "off as soon as it has its breath back");
            yield return Until(() => Vector3.Distance(horse.transform.position, there) < 1.6f, 6f, "it goes to look there");
            horse.ThinkPaused = true;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SearchingItLooksAgainWhenSomethingHalfShows()
        {
            yield return StartDream();
            DMButler butler = Butler;
            OpenFloor(out Vector3 at, out Vector3 ahead);
            butler.ServerPlace(at, YawOf(ahead));
            at = butler.transform.position;
            Doll.OwnerTeleport(at + ahead * 3f + Vector3.up * 0.05f, 0f);
            Doll.ScriptedInput = new DMDollInput { Crouch = true };
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(butler.CanSee(Doll), "in plain view");
            butler.ServerSearchFrom(at, ahead * 2f);
            butler.ThinkPaused = false;
            float seen = 0f;
            float worst = 0f;
            for (float until = Time.time + 12f; Time.time < until && butler.State == DMMonsterState.Search; seen += Time.deltaTime)
            {
                yield return null;
                if (butler.Perception.SuspicionOf(Doll) > butler.Profile.awareness.suspiciousAt + 0.15f)
                {
                    Vector3 to = Doll.transform.position - butler.transform.position;
                    to.y = 0f;
                    worst = Mathf.Max(worst, Vector3.Angle(butler.LookDirection, to));
                }
            }
            Assert.AreEqual(DMMonsterState.Chase, butler.State, "it does not walk past a doll it is looking at");
            Assert.Less(worst, 45f, "and keeps its eyes on it");
            butler.ThinkPaused = true;
        }
    }
}
