using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamMovers.Tests
{
    /// <summary>Antiques with a habit: how often, what each does while it is carried, and how to keep it calm.</summary>
    public class DMQuirkTests
    {
        const int Seed = 535117761;
        const string ScenePath = "Assets/_DreamMovers/Scenes/ProcGen.unity";

        string settingsPath;

        static NetworkManager Net => NetworkManager.Singleton;
        static DMGameState State => DMGameState.Instance;
        static Transform Hall => DMGameMode.Instance.Generator.transform;
        static DMDoll Doll => DMDoll.Local;

        [SetUp]
        public void UseTestSettings()
        {
            settingsPath = System.IO.Path.Combine(Application.temporaryCachePath, $"dm_settings_quirk_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (Net != null)
            {
                Net.Shutdown();
                Object.Destroy(Net.gameObject);
            }
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, "time runs again after the room closes");
            Assert.Less(Vector3.Angle(Physics.gravity, Vector3.down), 0.01f, "gravity is level again after the room closes");
            Scene empty = SceneManager.CreateScene("DMQuirkTest Empty");
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; --i)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene != empty && scene.isLoaded)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
            }
            DMSettings.PathOverride = null;
            DMSettings.Reload();
            if (System.IO.File.Exists(settingsPath))
            {
                System.IO.File.Delete(settingsPath);
            }
        }

        static IEnumerator StartDream()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            PLGGenerator generator = DMGameMode.Instance.Generator;
            typeof(PLGGenerator).GetField("seed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, Seed);
            typeof(PLGGenerator).GetField("newSeedEachRun", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, false);
            Assert.IsTrue(Net.StartHost(), "host started");
            yield return Until(() => State != null && State.RoundState == DMRoundState.Playing && Doll != null, 40f, "the dream starts");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
        }

        static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup, until, $"timed out: {what}");
                yield return null;
            }
        }

        [Test]
        public void DrawnAsOftenAsItSays()
        {
            var set = ScriptableObject.CreateInstance<DMQuirkSet>();
            var often = ScriptableObject.CreateInstance<DMQuirk>();
            var never = ScriptableObject.CreateInstance<DMQuirk>();
            var rare = ScriptableObject.CreateInstance<DMQuirk>();
            often.weight = 3f;
            never.weight = 0f;
            set.quirks = new List<DMQuirk> { often, never, rare };
            set.chance = 0.2f;
            DMQuirkSet.Forced = null;
            try
            {
                const int Antiques = 5000;
                var random = new System.Random(7);
                List<DMQuirk> drawn = Enumerable.Range(0, Antiques).Select(_ => set.Draw(random)).ToList();
                Assert.AreEqual(0.8f, drawn.Count(q => q == null) / (float)Antiques, 0.03f);
                Assert.AreEqual(0.15f, drawn.Count(q => q == often) / (float)Antiques, 0.03f);
                Assert.AreEqual(0.05f, drawn.Count(q => q == rare) / (float)Antiques, 0.02f);
                Assert.IsFalse(drawn.Contains(never));
                set.chance = 0f;
                Assert.IsNull(set.Draw(random), "switched off");
            }
            finally
            {
                DMQuirkSet.Forced = DMOrdinaryDreams.None;
            }
            foreach (DMQuirk quirk in new[] { often, never, null })
            {
                Assert.AreSame(quirk, set.Numbered(set.NumberOf(quirk)), "there and back over the network");
            }
        }

        /// <summary>In the middle of the hall, carried at this speed for as long as it takes.</summary>
        static IEnumerator Carry(DMValuable item, float speed, float seconds, System.Func<bool> until = null)
        {
            for (float t = 0f; t < seconds && (until == null || !until()); t += Time.fixedDeltaTime)
            {
                item.Body.position = Hall.position + Vector3.up * 2f;
                item.Body.linearVelocity = Vector3.right * speed;
                yield return new WaitForFixedUpdate();
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator EachDoesItsOwnWhileCarried()
        {
            yield return StartDream();
            DMValuable item = DMValuable.All.First(v => v.CanExtract && !v.IsSturdy && !v.IsScared);
            var quirky = item.GetComponent<DMQuirky>();
            Assert.IsNull(item.Quirk, "the other tests run without");
            DMQuirk crying = quirky.Set.quirks.First(q => q.noise > 0f);
            DMQuirk stubborn = quirky.Set.quirks.First(q => q.kick > 0f);
            DMQuirk glowing = quirky.Set.quirks.First(q => q.glow > 0f);
            var heard = new List<float>();
            void Hear(Vector3 at, float radius, GameObject source, DMNoiseKind kind)
            {
                if (source == item.gameObject)
                {
                    heard.Add(radius);
                }
            }
            DMNoise.Heard += Hear;
            item.Body.useGravity = false;

            quirky.ServerChange(crying);
            StringAssert.StartsWith(crying.displayName, item.Title);
            yield return Carry(item, 4f, crying.every.y * 1.3f);
            Assert.IsEmpty(heard, "nobody holds it");
            item.AddHolder();
            yield return Carry(item, 1.5f, crying.every.y * 1.3f);
            Assert.IsEmpty(heard, "carried slowly it is quiet");
            yield return Carry(item, 4f, crying.every.y * 1.5f, () => heard.Count > 0);
            Assert.AreEqual(crying.noise, heard.Single());

            // It gives notice; let go then, nothing comes of it.
            var stirs = 0;
            void Stir(DMSound sound, Vector3 at) => stirs += sound.name.Contains("QuirkStir") ? 1 : 0;
            DMSounds.Heard += Stir;
            quirky.ServerChange(stubborn);
            yield return Carry(item, 0f, stubborn.every.y * 1.3f, () => stirs > 0);
            Assert.AreEqual(1, stirs, "it says so");
            item.RemoveHolder();
            item.Body.linearVelocity = Vector3.zero;
            yield return new WaitForSeconds(stubborn.warnSeconds + 0.3f);
            Assert.Less(item.Body.linearVelocity.magnitude, 0.1f, "calm again");
            item.AddHolder();
            yield return Carry(item, 0f, stubborn.every.y * 1.3f, () => stirs > 1);
            item.Body.linearVelocity = Vector3.zero;
            float fastest = 0f;
            for (float t = 0f; t < stubborn.warnSeconds + 0.3f; t += Time.fixedDeltaTime)
            {
                fastest = Mathf.Max(fastest, item.Body.linearVelocity.magnitude);
                yield return new WaitForFixedUpdate();
            }
            Assert.Greater(fastest, stubborn.kick * 0.7f, "it pulls away");
            item.RemoveHolder();
            DMSounds.Heard -= Stir;
            DMNoise.Heard -= Hear;

            // The light shows up what is beside it, but not from a pocket.
            quirky.ServerChange(null);
            yield return null;
            item.Body.isKinematic = true;
            Vector3 beside = item.transform.position + Vector3.forward;
            DMBrightness.Refresh();
            float before = BrightnessAt(beside);
            quirky.ServerChange(glowing);
            yield return null;
            yield return null;
            DMBrightness.Refresh();
            float lit = BrightnessAt(beside);
            Assert.Greater(lit, before);
            item.ServerPocket(true);
            yield return null;
            yield return null;
            DMBrightness.Refresh();
            Assert.AreEqual(before, BrightnessAt(beside), 0.001f, "in a pocket");
        }

        static float BrightnessAt(Vector3 at)
        {
            // Without the sun, which would drown it.
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                light.enabled &= light.type != LightType.Directional;
            }
            return DMBrightness.At(at, null);
        }
    }
}
