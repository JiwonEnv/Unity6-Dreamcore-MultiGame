#if UNITY_EDITOR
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
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>What is kept of a voice, who said yes, and a monster speaking with it.</summary>
    public class DMMimicTests
    {
        DMVoiceMemorySettings settings;

        [SetUp]
        public void SetUp() => settings = ScriptableObject.CreateInstance<DMVoiceMemorySettings>();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(settings);
            yield return LeaveRoom();
        }

        /// <summary>Someone talks for that long, 20 ms a piece. Returns when they stop.</summary>
        static float Say(DMVoiceMemory memory, ulong who, float from, float seconds, float level = 0.1f, DMVoiceMoment moment = DMVoiceMoment.None)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / 0.02f); i++)
            {
                memory.Add(who, new byte[] { 1, 2, 3 }, 2, 100, from + i * 0.02f, 0.02f, level, moment);
            }
            return from + seconds;
        }

        [Test]
        public void KeepsShortClipsAndNoMore()
        {
            var memory = new DMVoiceMemory(settings);
            float now = Say(memory, 7, 10f, 1.5f);
            Assert.AreEqual(0, memory.CountOf(7), "still talking");
            memory.Tick(now + settings.pauseSeconds + 0.1f);
            Assert.AreEqual(1, memory.CountOf(7), "a pause ends it");

            now = Say(memory, 7, now + 5f, settings.shortest * 0.5f);
            now = Say(memory, 7, now + 5f, 1.5f, settings.quietest * 0.5f);
            memory.Tick(now + 5f);
            Assert.AreEqual(1, memory.CountOf(7), "a cough and a hum are not words");

            Say(memory, 7, now + 10f, settings.longest * (settings.eachPerson + 4));
            Assert.AreEqual(settings.eachPerson, memory.CountOf(7), "only the last few");
            for (int i = 0; i < settings.eachPerson; i++)
            {
                DMVoiceClip clip = memory.Take(7, 1f);
                Assert.LessOrEqual(clip.Seconds, settings.longest + 0.05f);
                Assert.AreEqual(2, clip.Pieces[0].Packed.Length);
                Assert.IsTrue(clip.Pieces.Zip(clip.Pieces.Skip(1), (a, b) => b.At > a.At).All(later => later), "in the order it was said");
            }
            Assert.IsNull(memory.Take(7, 0f), "nothing is said twice");

            now = Say(memory, 7, now + 200f, 1.5f);
            Say(memory, 8, now, 1.5f);
            memory.Tick(now + 10f);
            memory.Forget(7);
            Assert.AreEqual(0, memory.CountOf(7));
            Assert.AreEqual(1, memory.CountOf(8));
            memory.Clear();
            Assert.IsTrue(memory.IsEmpty);
        }

        [Test]
        public void SaysWhatFitsTheMoment()
        {
            var memory = new DMVoiceMemory(settings);
            float now = Say(memory, 7, 10f, 1f, moment: DMVoiceMoment.Hunted);
            now = Say(memory, 7, now + 5f, 1f, moment: DMVoiceMoment.Alone);
            now = Say(memory, 7, now + 5f, 1f, moment: DMVoiceMoment.Carrying);
            memory.Tick(now + 5f);
            Assert.AreEqual(DMVoiceMoment.Carrying, memory.TakeFitting(7, DMVoiceMoment.Carrying, 0f).Moment, "said while carrying, to someone who carries");
            Assert.AreEqual(DMVoiceMoment.Alone, memory.TakeFitting(7, DMVoiceMoment.Alone | DMVoiceMoment.Carrying, 0.9f).Moment, "the closest there is");
            Assert.AreEqual(DMVoiceMoment.Hunted, memory.TakeFitting(7, DMVoiceMoment.Alone, 0.5f).Moment, "the last one left");
            Assert.IsNull(memory.TakeFitting(7, DMVoiceMoment.None, 0f), "nothing is said twice");
        }

        [Test]
        public void NobodyIsKeptUnasked()
        {
            var options = new DMSettings();
            Assert.IsFalse(options.LetsVoiceBeMimicked, "not before they were asked");
            options.voiceMimicAsked = true;
            options.voiceMimic = false;
            options.ResetOptions();
            Assert.IsFalse(options.LetsVoiceBeMimicked, "a no stays a no after resetting the options");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator SpeaksAndForgets()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/ProcGen.unity", LoadSceneMode.Single);
            yield return null;
            PLGGenerator generator = DMGameMode.Instance.Generator;
            typeof(PLGGenerator).GetField("seed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, 535117761);
            typeof(PLGGenerator).GetField("newSeedEachRun", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, false);
            Assert.IsTrue(NetworkManager.Singleton.StartHost(), "host started");
            yield return Until(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null, 40f, "the dream starts");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            DMVoiceKeeper keeper = DMVoiceKeeper.Instance;
            DMSettings options = DMSettings.Current;
            bool asked = options.voiceMimicAsked;
            bool may = options.voiceMimic;
            try
            {
                Assert.IsTrue(keeper.IsOn);
                options.voiceMimicAsked = false;
                options.Apply();
                yield return new WaitForSeconds(0.2f);
                Assert.IsFalse(keeper.Keeps(0), "not asked yet");
                options.voiceMimicAsked = options.voiceMimic = true;
                options.Apply();
                yield return Until(() => keeper.Keeps(0), 3f, "said yes");

                Say(keeper.Memory, 0, Time.time - 10f, 1.5f);
                yield return Until(() => keeper.Memory.CountOf(0) == 1, 3f, "kept");
                options.voiceMimic = false;
                options.Apply();
                yield return Until(() => keeper.Memory.IsEmpty, 3f, "taken back: gone at once");
                options.voiceMimic = true;
                options.Apply();
                yield return Until(() => keeper.Keeps(0), 3f, "yes again");
                Say(keeper.Memory, 0, Time.time - 10f, 1.5f);
                yield return Until(() => !keeper.Memory.IsEmpty, 3f, "kept again");
                DMGameState.Instance.EndRound(DMRoundState.Failed);
                yield return Until(() => keeper.Memory.IsEmpty, 3f, "gone with the dream");
            }
            finally
            {
                options.voiceMimicAsked = asked;
                options.voiceMimic = may;
                options.Apply();
            }
        }
    }
}
#endif
