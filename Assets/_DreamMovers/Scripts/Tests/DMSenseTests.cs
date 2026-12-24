#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using ProcLevelGen;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamMovers.Tests
{
    /// <summary>The senses on plain objects, without a monster around them: ears by kind of sound, eyes and a memory of its own for every doll.</summary>
    public class DMSenseTests
    {
        const int Seed = 535117761;

        int heard;
        DMHeardNoise last;
        DMHearingSettings ears;

        static NetworkManager Net => NetworkManager.Singleton;
        static Vector3 InHall(float x, float y, float z) => DMGameMode.Instance.Generator.transform.TransformPoint(new Vector3(x, y, z));

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(ears);
            if (Net != null)
            {
                Net.Shutdown();
                Object.Destroy(Net.gameObject);
            }
            yield return null;
            Scene played = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene($"After {played.name} {System.Guid.NewGuid():N}"));
            yield return SceneManager.UnloadSceneAsync(played);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator EarsAndEyesWorkOnAnything()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/ProcGen.unity", LoadSceneMode.Single);
            Object.FindAnyObjectByType<DMSafeZone>().gameObject.SetActive(false);
            yield return null;
            PLGGenerator generator = DMGameMode.Instance.Generator;
            typeof(PLGGenerator).GetField("seed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, Seed);
            typeof(PLGGenerator).GetField("newSeedEachRun", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, false);
            Assert.IsTrue(Net.StartHost(), "host started");
            float until = Time.realtimeSinceStartup + 40f;
            while (DMGameState.Instance == null || DMGameState.Instance.RoundState != DMRoundState.Playing || DMDoll.Local == null)
            {
                Assert.Less(Time.realtimeSinceStartup, until, "timed out: the dream starts");
                yield return null;
            }
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }

            // Ears: every kind its own way, unlisted ones the plain way.
            var thing = new GameObject("Listening thing");
            thing.transform.position = InHall(0f, 0f, 1f);
            ears = ScriptableObject.CreateInstance<DMHearingSettings>();
            ears.rules.Add(new DMHearingSettings.Rule { kind = DMNoiseKind.Mop, ignored = true });
            ears.rules.Add(new DMHearingSettings.Rule { kind = DMNoiseKind.Cart, reach = 0.5f });
            ears.rules.Add(new DMHearingSettings.Rule { kind = DMNoiseKind.Footstep, evenWhenClose = true });
            ears.rules.Add(new DMHearingSettings.Rule { kind = DMNoiseKind.Bell, throughWalls = true, alwaysLoud = true });
            var hearing = thing.AddComponent<DMHearingSense>();
            hearing.Settings = ears;
            hearing.Heard += noise =>
            {
                heard++;
                last = noise;
            };
            bool Hears(DMNoiseKind kind, float away, float radius)
            {
                hearing.Forget();
                int before = heard;
                DMNoise.Report(thing.transform.position + Vector3.up * (ears.earHeight + away), radius, null, kind);
                return heard > before;
            }
            Physics.SyncTransforms();
            Assert.IsTrue(Hears(DMNoiseKind.Other, 1.4f, 5f) && !last.Loud, "a plain faint sound");
            Assert.IsFalse(Hears(DMNoiseKind.Mop, 1.4f, 20f), "a kind it ignores");
            Assert.IsFalse(Hears(DMNoiseKind.Cart, 1.4f, 5f), "half as far: 2.5 m of 2.7");
            Assert.IsTrue(Hears(DMNoiseKind.Cart, 1.4f, 7f));
            Assert.IsFalse(Hears(DMNoiseKind.Other, -0.5f, 5f), "too close");
            Assert.IsTrue(Hears(DMNoiseKind.Footstep, -0.5f, 5f), "close, but steps always count");
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = thing.transform.position + Vector3.up * (ears.earHeight + 0.7f);
            wall.transform.localScale = new Vector3(2f, 0.2f, 2f);
            Physics.SyncTransforms();
            Assert.IsFalse(Hears(DMNoiseKind.Other, 1.4f, 4f), "muffled by what stands in between");
            Assert.IsTrue(Hears(DMNoiseKind.Bell, 1.4f, 4f) && last.Loud, "the bell goes through it");
            Object.Destroy(wall);
            hearing.enabled = false;
            Assert.IsFalse(Hears(DMNoiseKind.Other, 1.4f, 5f), "turned off");

            // Eyes and memory: two dolls, each with its own meter.
            DMDoll first = DMDoll.Local;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_DreamMovers/Gameplay/DollPlayer.prefab");
            DMDoll second = Object.Instantiate(prefab, InHall(0.8f, 0.05f, 4f), Quaternion.identity).GetComponent<DMDoll>();
            second.NetworkObject.Spawn(true);
            first.OwnerTeleport(InHall(-0.8f, 0.05f, 4f), 0f);
            yield return new WaitForSeconds(0.3f);
            thing.transform.position = InHall(0f, 0f, 1f);
            Physics.SyncTransforms();
            var sight = thing.AddComponent<DMSightSense>();
            sight.Settings = AssetDatabase.LoadAssetAtPath<DMSightSettings>("Assets/_DreamMovers/Data/Monsters/DMSight_Butler.asset");
            var awareness = AssetDatabase.LoadAssetAtPath<DMAwarenessSettings>("Assets/_DreamMovers/Data/Monsters/DMAwareness_Butler.asset");
            var mind = new DMPerception(awareness);
            Vector3 look = Vector3.ProjectOnPlane(InHall(0f, 0f, 2f) - InHall(0f, 0f, 1f), Vector3.up).normalized;
            float straight = sight.RateOf(first, look, out _);
            Assert.Greater(straight, 0f, "in view");
            Assert.AreEqual(straight, sight.RateOf(second, look, out _), 0.05f, "both of them");
            Assert.AreEqual(0f, sight.RateOf(first, -look, out _), "behind it");
            second.OwnerTeleport(InHall(0.8f, 0.05f, -1.5f), 0f);
            yield return new WaitForSeconds(0.2f);
            Assert.IsNull(mind.Look(sight, look, 1f, 0.3f));
            float firstAlone = mind.SuspicionOf(first);
            Assert.Greater(firstAlone, 0.02f);
            Assert.AreEqual(0f, mind.SuspicionOf(second));
            Assert.IsTrue(mind.Sees(first) && !mind.Sees(second));
            // Now the other one steps in: it starts from nothing, while the first is remembered for a moment, then fades.
            first.OwnerTeleport(InHall(-0.8f, 0.05f, -1.5f), 0f);
            second.OwnerTeleport(InHall(0.8f, 0.05f, 4f), 0f);
            yield return new WaitForSeconds(0.2f);
            Assert.IsNull(mind.Look(sight, look, 1f, 0.3f), "half noticing one does not spot the other");
            Assert.AreEqual(firstAlone, mind.SuspicionOf(first), 0.001f, "not forgotten at once");
            yield return new WaitForSeconds(awareness.forgetDelay);
            Assert.IsNull(mind.Look(sight, look, 1f, 0.1f));
            Assert.Less(mind.SuspicionOf(first), firstAlone, "then fading");
            Assert.AreSame(second, mind.Look(sight, look, 1f, 30f), "seen long enough");
            Assert.AreEqual(1f, mind.Suspicion, "never past full");
            Assert.AreEqual(2, mind.Count);

            // The frame rate changes nothing: the same second in 10 looks or in 200 frames.
            float Filled(float step)
            {
                var fresh = new DMPerception(awareness);
                for (float t = 0f; t < 1f - step * 0.5f; t += step)
                {
                    fresh.Look(sight, look, 1f, step);
                }
                return fresh.SuspicionOf(second);
            }
            float smooth = Filled(0.005f);
            float rough = Filled(0.1f);
            Assert.AreEqual(smooth, rough, smooth * 0.12f + 0.005f, "same meter at 200 and at 10 frames a second (one look apart at most)");

            // A place that bothered it is watched more closely, for a while.
            Vector3 there = second.transform.position;
            Assert.AreEqual(0f, mind.SuspectBonus(there));
            Assert.AreEqual(1, mind.Suspect(there));
            Assert.AreEqual(2, mind.Suspect(there + Vector3.right));
            Assert.Greater(mind.SuspectBonus(there), awareness.suspectBonus);
            Assert.AreEqual(0f, mind.SuspectBonus(there + Vector3.right * 20f), "only there");

            // The butler with two dolls: it turns to whoever shows, not to the empty spot where the other one was.
            DMGameMode.Instance.IgnoreAllDown = true;
            DMButler butler = Object.FindAnyObjectByType<DMButler>();
            float yaw = Quaternion.LookRotation(look).eulerAngles.y;
            IEnumerator Until(System.Func<bool> done, float seconds, string what)
            {
                float end = Time.time + seconds;
                while (!done())
                {
                    Assert.Less(Time.time, end, $"timed out: {what} (state {butler.State}, on {butler.Attention})");
                    yield return null;
                }
            }
            first.OwnerTeleport(InHall(-0.8f, 0.05f, -1.5f), 0f);
            second.OwnerTeleport(InHall(0.8f, 0.05f, 4f), 0f);
            yield return new WaitForSeconds(0.2f);
            butler.ServerPlace(InHall(0f, 0f, 1f), yaw);
            butler.Perception.Reset();
            butler.ServerResumePatrol();
            butler.ServerPlace(InHall(0f, 0f, 1f), yaw);
            butler.ThinkPaused = false;
            yield return Until(() => butler.State == DMMonsterState.Suspicious, 5f, "it gets suspicious");
            Assert.AreSame(second, butler.Attention);
            second.OwnerTeleport(InHall(0.8f, 0.05f, -1.5f), 0f);
            first.OwnerTeleport(InHall(-0.8f, 0.05f, 4f), 0f);
            yield return Until(() => butler.Attention == first, 0.6f, "it turns to the one that shows");
            yield return Until(() => butler.State == DMMonsterState.Chase, 8f, "it spots the first");
            Assert.AreSame(first, butler.Attention);
            // Chasing one that is gone, with the other right in front of it.
            butler.ServerPlace(InHall(0f, 0f, 1f), yaw);
            first.OwnerTeleport(InHall(-0.8f, 0.05f, -1.5f), 0f);
            second.OwnerTeleport(InHall(0.8f, 0.05f, 4.5f), 0f);
            yield return Until(() => butler.State == DMMonsterState.Chase && butler.Attention == second, 2.9f, "it takes the one in plain view");
            butler.ThinkPaused = true;

            second.NetworkObject.Despawn(true);
            yield return null;
            mind.Look(sight, look, 1f, 0.01f);
            Assert.AreEqual(1, mind.Count, "whoever is gone is forgotten");
            Object.Destroy(thing);
        }
    }
}
#endif
