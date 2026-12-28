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

        /// <summary>A mono 16-bit sound of the game as samples.</summary>
        static float[] Sound(string name)
        {
            byte[] file = System.IO.File.ReadAllBytes($"Assets/_DreamMovers/Audio/SFX/{name}.wav");
            const int header = 44;
            var samples = new float[(file.Length - header) / 2];
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = System.BitConverter.ToInt16(file, header + i * 2) / 32768f;
            }
            return samples;
        }

        static byte[] SpeechModel() => UnityEditor.AssetDatabase.LoadAssetAtPath<DMVoiceMemorySettings>("Assets/_DreamMovers/Data/Rules/DMVoiceMemory_Default.asset").speechModel.bytes;

        /// <summary>Against what the network's own description gives for the same samples, worked out outside the game.</summary>
        [Test]
        public void HearsWhatTheNetworkHears()
        {
            using var net = new DMSileroNet(SpeechModel());
            float[] samples = Sound("Temp_Lullaby_1");
            var sound = new float[DMSileroNet.Before + DMSileroNet.Step];
            var remembered = new float[DMSileroNet.Memory];
            float[] expected = { 0.2302f, 0.2482f, 0.1232f, 0.0635f, 0.0475f, 0.0366f };
            for (int step = 0; step < expected.Length; step++)
            {
                System.Array.Copy(sound, DMSileroNet.Step, sound, 0, DMSileroNet.Before);
                System.Array.Copy(samples, step * DMSileroNet.Step, sound, DMSileroNet.Before, DMSileroNet.Step);
                Assert.AreEqual(expected[step], net.Hear(sound, remembered), 0.001f, $"step {step}");
            }
        }

        [Test]
        public void TellsWordsFromOtherSounds()
        {
            using var detector = new DMSileroSpeech(SpeechModel(), 0.5f);
            const int rate = 44100;
            float[] doubt = Sound("Temp_MonsterDoubt");
            Assert.AreEqual(0.58f, detector.SpeechIn(1, doubt, doubt.Length, rate), 0.04f, "sounds like a voice");
            // In uneven pieces, with another speaker in between: the same.
            float inPieces = 0f;
            for (int at = 0, size = 300; at < doubt.Length; at += size, size = size % 900 + 211)
            {
                float[] piece = doubt.Skip(at).Take(size).ToArray();
                inPieces += detector.SpeechIn(2, piece, piece.Length, rate);
                detector.SpeechIn(3, new float[500], 500, rate);
            }
            Assert.AreEqual(0.58f, inPieces, 0.04f);
            float[] lullaby = Sound("Temp_Lullaby_1");
            Assert.AreEqual(0f, detector.SpeechIn(4, lullaby, lullaby.Length, rate), "a music box says nothing");

            double clock = 0d;
            var babble = new DMToneVoiceBackend(() => clock);
            babble.SetRecording(true);
            var packed = new byte[4096];
            var samples = new float[2048];
            float words = 0f;
            for (; clock < 3d; clock += 0.02d)
            {
                words += detector.SpeechIn(5, samples, babble.Unpack(packed, babble.ReadPacked(packed), samples), babble.SampleRate);
            }
            Assert.Greater(words, 1.8f, "the pretend microphone passes for a voice");
        }

        [Test]
        public void ShortWordsAreKeptAndLongNoiseIsNot()
        {
            var memory = new DMVoiceMemory(settings);
            void Hear(float from, float seconds, float share)
            {
                for (float at = 0f; at < seconds; at += 0.02f)
                {
                    memory.Add(7, new byte[2], 2, 100, from + at, 0.02f, 0.1f, DMVoiceMoment.None, 0.02f * share);
                }
                memory.Tick(from + seconds + settings.pauseSeconds + 0.1f);
            }
            Hear(10f, 2f, 0f);
            Assert.AreEqual(0, memory.CountOf(7), "two seconds of typing");
            Assert.IsTrue(float.IsPositiveInfinity(memory.SecondsQuiet(7, 13f)), "nobody said anything");
            Hear(20f, 0.5f, 1f);
            Assert.AreEqual(1, memory.CountOf(7), "\"here!\" is shorter than what counts without listening");
            Hear(30f, 2.5f, 0.2f);
            Assert.AreEqual(1, memory.CountOf(7), "a word lost in noise");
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
        public void AnswersWithAnswersAndShortOnesFirst()
        {
            var memory = new DMVoiceMemory(settings);
            Assert.IsTrue(float.IsPositiveInfinity(memory.SecondsQuiet(7, 10f)), "never heard");
            float now = Say(memory, 7, 10f, settings.believable + 0.8f);
            Assert.AreEqual(2f, memory.SecondsQuiet(7, now + 2f), 0.05f);
            now = Say(memory, 7, now + 5f, 1f);
            now = Say(memory, 7, now + 5f, settings.believable + 0.8f, moment: DMVoiceMoment.Answering);
            memory.Tick(now + 5f);
            Assert.AreEqual(DMVoiceMoment.Answering, memory.TakeFitting(7, DMVoiceMoment.Answering, 0f).Moment, "what was an answer before, however long");
            Assert.Less(memory.TakeFitting(7, DMVoiceMoment.None, 0f).Seconds, settings.believable, "of two that fit, the short one");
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

        /// <summary>Within one frame, so that nothing walks: seen it keeps quiet, behind the back it begins.</summary>
        static void SpeaksFromBehindOnly()
        {
            Assert.IsNotNull(DMVoiceChat.Instance);
            DMMimicAbility mimic = Object.FindObjectsByType<DMMimicAbility>(FindObjectsSortMode.None).First();
            typeof(DMMimicAbility).GetField("notBefore", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(mimic, -1000f);
            var own = (DMMimicSettings)mimic.Settings;
            DMDoll doll = DMDoll.Local;
            Vector3 home = mimic.transform.position;
            Vector3 ahead = Vector3.ProjectOnPlane(doll.ViewRotation * Vector3.forward, Vector3.up).normalized;
            // High over the house, where no wall is between.
            Vector3 ground = doll.transform.position;
            doll.transform.position = ground + Vector3.up * 200f;
            mimic.transform.position = doll.transform.position + ahead * (own.nearest + 2f);
            Physics.SyncTransforms();
            mimic.TrySpeak();
            Assert.IsFalse(mimic.IsBusy, "not to someone who looks at it");
            mimic.transform.position = doll.transform.position - ahead * (own.nearest - 1f);
            mimic.TrySpeak();
            Assert.IsFalse(mimic.IsBusy, "too close");
            mimic.transform.position = doll.transform.position - ahead * (own.nearest + 2f);
            mimic.TrySpeak();
            Assert.IsTrue(mimic.IsBusy, "behind the back");
            doll.transform.position = ground;
            mimic.transform.position = home;
            Physics.SyncTransforms();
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
                SpeaksFromBehindOnly();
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

        /// <summary>The whole way: a player says something, the butler answers from behind with a friend's words, and waits there.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator AnswersAndWaitsThere()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/ProcGen.unity", LoadSceneMode.Single);
            Object.FindAnyObjectByType<DMSafeZone>().gameObject.SetActive(false);
            yield return null;
            Transform hall = DMGameMode.Instance.Generator.transform;
            const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(PLGGenerator).GetField("seed", Hidden).SetValue(DMGameMode.Instance.Generator, 535117761);
            typeof(PLGGenerator).GetField("newSeedEachRun", Hidden).SetValue(DMGameMode.Instance.Generator, false);
            Assert.IsTrue(NetworkManager.Singleton.StartHost(), "host started");
            yield return Until(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null, 40f, "the dream starts");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            Vector3 Plan(float x, float y) => hall.TransformPoint(PLGSpace.ToUnity(new Vector3(x, y, 0f)));
            float Yaw(float degrees) => hall.eulerAngles.y + degrees;

            const ulong Friend = 901;
            DMGameState.Instance.Players.Add(new DMPlayerEntry { ClientId = Friend, Name = "친구" });
            GameObject prefab = NetworkManager.Singleton.NetworkConfig.Prefabs.Prefabs.First(p => p.Prefab.GetComponent<DMDoll>() != null).Prefab;
            NetworkObject friend = Object.Instantiate(prefab, Plan(300f, -300f) + Vector3.up * 0.05f, Quaternion.Euler(0f, Yaw(0f), 0f)).GetComponent<NetworkObject>();
            friend.SpawnWithOwnership(Friend, true);
            DMDoll doll = DMDoll.Local;
            doll.OwnerTeleport(Plan(300f, 0f) + Vector3.up * 0.05f, Yaw(0f));
            DMButler butler = DMMonster.All.OfType<DMButler>().First();
            // Behind a wall, so that neither sees the other.
            Transform wall = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            wall.SetPositionAndRotation(Plan(100f, 0f) + Vector3.up * 1.5f, hall.rotation);
            wall.localScale = new Vector3(6f, 3f, 6f);
            wall.localScale = Vector3.Scale(wall.localScale, Mathf.Abs(Vector3.Dot(wall.forward, (Plan(100f, 0f) - Plan(0f, 0f)).normalized)) > 0.5f ? new Vector3(1f, 1f, 0.05f) : new Vector3(0.05f, 1f, 1f));
            butler.ServerPlace(Plan(-100f, 0f), Yaw(180f));
            DMMimicAbility mimic = butler.GetComponent<DMMimicAbility>();
            DMVoiceKeeper keeper = DMVoiceKeeper.Instance;
            ((HashSet<ulong>)typeof(DMVoiceKeeper).GetField("allowed", Hidden).GetValue(keeper)).Add(Friend);
            // A room of the start's size is too small for the real distances.
            var own = Object.Instantiate((DMMimicSettings)mimic.Settings);
            own.nearest = own.apart = 2f;
            own.answerChance = 1f;
            typeof(DMMonsterAbility).GetField("settings", Hidden).SetValue(mimic, own);
            typeof(DMMimicAbility).GetField("notBefore", Hidden).SetValue(mimic, Time.time);
            Say(keeper.Memory, Friend, Time.time - 10f, 1f, moment: DMVoiceMoment.Answering);
            yield return Until(() => keeper.Memory.CountOf(Friend) == 1, 3f, "the friend's words are kept");

            butler.ThinkPaused = false;
            for (float until = Time.time + 0.3f; Time.time < until;)
            {
                keeper.Memory.Add(doll.OwnerClientId, new byte[] { 1 }, 1, 100, Time.time, Time.deltaTime, 0.1f);
                Assert.IsFalse(mimic.IsBusy, "it lets them finish");
                yield return null;
            }
            yield return Until(() => mimic.Times == 1, 3f, "it answers");
            Assert.AreEqual(Friend, mimic.Person, "with a friend's voice, not their own");
            Assert.AreEqual(0, keeper.Memory.CountOf(Friend), "said once only");
            Vector3 place = butler.transform.position;
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(mimic.IsLurking, "it stays where it spoke");
            Assert.Less(Vector3.Distance(place, butler.transform.position), 0.1f);
            Assert.Less(Vector3.Distance(mimic.LurksToward.Value, doll.EyePosition), 0.1f);
            butler.ThinkPaused = true;
            Object.Destroy(wall.gameObject);
            Object.Destroy(own);
        }
    }
}
#endif
