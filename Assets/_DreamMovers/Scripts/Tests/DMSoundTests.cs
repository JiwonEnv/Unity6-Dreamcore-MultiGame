using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace DreamMovers.Tests
{
    public class DMSoundTests
    {
        GameObject ears;

        [SetUp]
        public void SetUp()
        {
            foreach (AudioListener other in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(other);
            }
            ears = new GameObject("Ears", typeof(AudioListener));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(ears);

        static DMSound MakeSound(float seconds = 0.5f)
        {
            var sound = ScriptableObject.CreateInstance<DMSound>();
            sound.clips.Add(AudioClip.Create("Test", Mathf.CeilToInt(8000 * seconds), 1, 8000, false));
            sound.gapSeconds = 0f;
            return sound;
        }

        [Test]
        public void EveryMomentHasASound()
        {
            foreach (DMSoundCue cue in Enum.GetValues(typeof(DMSoundCue)))
            {
                if (cue == DMSoundCue.None)
                {
                    continue;
                }
                DMSound sound = DMSounds.List.Find(cue);
                Assert.IsNotNull(sound, $"{cue} is in the list");
                Assert.IsNotEmpty(sound.clips, $"{cue} has a recording");
                Assert.IsFalse(sound.clips.Contains(null), $"{cue} has no lost recording");
            }
        }

        [Test]
        public void SoundsAreLimited()
        {
            DMSoundPlayer player = DMSounds.Player;
            DMSound sound = MakeSound();
            sound.atOnce = 3;
            int before = player.Started;
            for (int i = 0; i < 10; i++)
            {
                player.Play(sound, Vector3.zero, 1f);
            }
            Assert.AreEqual(3, player.Started - before, "no more than its limit at once");

            DMSound spaced = MakeSound();
            spaced.gapSeconds = 1f;
            before = player.Started;
            player.Play(spaced, Vector3.zero, 1f);
            player.Play(spaced, Vector3.zero, 1f);
            Assert.AreEqual(1, player.Started - before, "a second one right after is left out");

            DMSound far = MakeSound();
            before = player.Started;
            player.Play(far, Vector3.right * (far.silentFrom + 1f), 1f);
            Assert.AreEqual(0, player.Started - before, "too far away to be heard");
            far.flat = true;
            player.Play(far, Vector3.right * (far.silentFrom + 1f), 1f);
            Assert.AreEqual(1, player.Started - before, "a flat sound has no distance");
        }

        [Test]
        public void VolumeFollowsTheSettings()
        {
            DMSettings settings = DMSettings.Current;
            (float effects, float music) before = (settings.effectsVolume, settings.musicVolume);
            var holder = new GameObject("Source");
            try
            {
                settings.effectsVolume = 0.5f;
                settings.musicVolume = 0.25f;
                DMSound sound = MakeSound();
                sound.volume = 0.8f;
                var source = holder.AddComponent<AudioSource>();
                DMSoundPlayer.Prepare(source, sound);
                Assert.AreEqual(0.4f, source.volume, 0.001f, "effects volume");
                sound.music = true;
                DMSoundPlayer.Prepare(source, sound);
                Assert.AreEqual(0.2f, source.volume, 0.001f, "music volume");
            }
            finally
            {
                (settings.effectsVolume, settings.musicVolume) = before;
                Object.DestroyImmediate(holder);
            }
        }

        [Test]
        public void TheShakeSettingKeepsThePictureNearlyStill()
        {
            float Farthest(bool reduced)
            {
                var shake = new DMCameraShake();
                shake.Add(1f, new DMShakeSettings());
                float farthest = 0f;
                for (int i = 0; i < 60; i++)
                {
                    shake.Step(1f / 60f, reduced, out _, out Quaternion turn);
                    farthest = Mathf.Max(farthest, Quaternion.Angle(Quaternion.identity, turn));
                }
                return farthest;
            }
            float full = Farthest(false);
            Assert.Greater(full, 0.1f, "it shakes");
            Assert.Less(Farthest(true), full * 0.25f, "and barely, once the player asks");
        }

        [Test]
        public void StepsComeFromWalking()
        {
            var stride = new DMStride(1f);
            int steps = 0;
            Vector3 at = Vector3.zero;
            for (int i = 0; i < 100; i++)
            {
                at += Vector3.forward * 0.05f;
                steps += stride.Step(at, 0.02f) ? 1 : 0;
            }
            Assert.That(steps, Is.InRange(4, 5), "about one a metre");
            Assert.AreEqual(2.5f, stride.Speed, 0.1f);
            Assert.IsFalse(stride.Step(at + Vector3.forward * 30f, 0.02f), "a teleport is not a step");
            Assert.AreEqual(0f, stride.Speed);
        }

        [UnityTest]
        public IEnumerator MusicStaysQuietInAnUnknownScene()
        {
            // Tests before this one may end in the dream, whose music fades out first.
            Scene before = SceneManager.GetActiveScene();
            Scene unknown = SceneManager.CreateScene("NoMusicHere");
            SceneManager.SetActiveScene(unknown);
            DMMusic music = DMSounds.Player.GetComponent<DMMusic>();
            float until = Time.realtimeSinceStartup + 5f;
            while (music.Playing != null && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }
            yield return null;
            Assert.IsNull(music.Playing);
            SceneManager.SetActiveScene(before);
            yield return SceneManager.UnloadSceneAsync(unknown);
        }
    }
}
