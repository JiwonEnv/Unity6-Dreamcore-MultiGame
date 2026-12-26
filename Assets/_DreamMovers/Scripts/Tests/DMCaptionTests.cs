using System.Collections;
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
    /// <summary>Sounds in words: only when turned on, one line a sound, with the side it comes from.</summary>
    public class DMCaptionTests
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
            settingsPath = System.IO.Path.Combine(Application.temporaryCachePath, $"dm_settings_caption_{System.Guid.NewGuid():N}.json");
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
            Scene empty = SceneManager.CreateScene("DMCaptionTest Empty");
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

        [UnityTest, Timeout(180000)]
        public IEnumerator WhatIsHeardIsWrittenDown()
        {
            yield return StartDream();
            Doll.OwnerTeleport(Hall.TransformPoint(new Vector3(0f, 0.05f, 0f)), Hall.eulerAngles.y);
            yield return new WaitForSeconds(0.5f);
            var captions = Object.FindAnyObjectByType<DMSoundCaptions>();
            Transform view = DMViewCamera.Instance.transform;

            Assert.IsFalse(DMSettings.Current.soundCaptions, "off at first");
            DMSounds.Play(DMSoundCue.Break, view.position + view.right * 4f);
            Assert.AreEqual(0, captions.Lines.Count);

            DMSettings.Current.soundCaptions = true;
            yield return new WaitForSeconds(0.1f);
            DMSounds.Play(DMSoundCue.Break, view.position + view.right * 4f);
            yield return new WaitForSeconds(0.2f);
            DMSounds.Play(DMSoundCue.Break, view.position + view.right * 5f);
            yield return null;
            Assert.AreEqual(1, captions.Lines.Count, "one line for the same sound");
            Assert.AreEqual(90f, captions.Lines[0].Side, 5f, "from the right");

            // Turned around it comes from the other side.
            Doll.OwnerTeleport(Doll.transform.position, Hall.eulerAngles.y + 180f);
            yield return null;
            yield return null;
            Assert.AreEqual(-90f, captions.Lines[0].Side, 10f, "now from the left");

            // One's own is not worth a line, except when it is a danger; too far away nothing is heard.
            DMSounds.Play(DMSoundCue.Crack, view.position + view.forward * 0.3f);
            DMSounds.Play(DMSoundCue.Caught, view.position + view.forward * 500f);
            Assert.AreEqual(1, captions.Lines.Count);
            DMSounds.Play(DMSoundCue.Reach, view.position + view.forward * 0.3f);
            Assert.AreEqual(2, captions.Lines.Count);

            yield return Until(() => captions.Lines.Count == 0, 5f, "they go again");
        }
    }
}
