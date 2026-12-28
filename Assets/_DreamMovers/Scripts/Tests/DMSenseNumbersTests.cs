#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Tests
{
    /// <summary>What the numbers of the two monsters come to on open floor. The game and the map of the senses (editor) both ask these.</summary>
    public class DMSenseNumbersTests
    {
        const string Data = "Assets/_DreamMovers/Data/Monsters/";

        [Test]
        public void TheHorseTurnsToStepsAndRunsToRunning()
        {
            var ears = AssetDatabase.LoadAssetAtPath<DMHearingSettings>(Data + "DMHearing_BellHorse.asset");
            const float walk = 4f;
            const float sprint = 8f;
            Assert.AreEqual(DMLoudness.Faint, ears.InTheOpen(DMNoiseKind.Footstep, walk, 3f));
            Assert.AreEqual(DMLoudness.Unheard, ears.InTheOpen(DMNoiseKind.Footstep, walk, 4.5f));
            Assert.AreEqual(DMLoudness.Loud, ears.InTheOpen(DMNoiseKind.Footstep, sprint, 7f));
            Assert.AreEqual(DMLoudness.Faint, ears.InTheOpen(DMNoiseKind.Footstep, walk, 1f), "a doll is heard right beside it, too");
            Assert.AreEqual(DMLoudness.Unheard, ears.InTheOpen(DMNoiseKind.Bump, walk, 1f), "what it knocked over itself is not");
        }

        /// <summary>Steps heard from so far, half a second apart, until it goes there (99: never).</summary>
        static int StepsUntilItComes(DMHearingSettings ears, float from)
        {
            var memory = new DMSoundMemory();
            for (int step = 1; step < 30; step++)
            {
                if (memory.Add(Vector3.forward * from, ears.FaintStrength(DMNoiseKind.Footstep, from, 4f), step * 0.5f, ears))
                {
                    return step;
                }
            }
            return 99;
        }

        [Test]
        public void FaintSoundsAddUpSoonerNearByAndOnlyInOnePlace()
        {
            var ears = AssetDatabase.LoadAssetAtPath<DMHearingSettings>(Data + "DMHearing_BellHorse.asset");
            Assert.Greater(StepsUntilItComes(ears, 1.2f), 2, "time to stop, even just out of its reach");
            Assert.Greater(StepsUntilItComes(ears, 3.9f), StepsUntilItComes(ears, 1.2f), "sooner near by");
            Assert.Less(StepsUntilItComes(ears, 3.9f), 8, "but nobody strolls around it");

            var memory = new DMSoundMemory();
            float bump = ears.FaintStrength(DMNoiseKind.Bump, 3f, 6f);
            Assert.IsFalse(memory.Add(Vector3.zero, bump, 0f, ears));
            Assert.IsFalse(memory.Add(Vector3.right * (ears.samePlaceMetres + 1f), bump, 0.3f, ears), "another corner of the room");
            Assert.Greater(memory.LevelAt(Vector3.zero, 0.3f, ears), 0.3f, "and the first one is not forgotten");
            Assert.IsTrue(memory.Add(Vector3.zero, bump, 0.6f, ears), "twice in one place");
            Assert.AreEqual(0f, memory.LevelAt(Vector3.zero, 0.6f, ears), "gone there: from the start");
            Assert.IsFalse(memory.Add(Vector3.zero, bump, 10f, ears));
            Assert.IsFalse(memory.Add(Vector3.zero, bump, 10f + ears.forgetSeconds, ears), "faded");
        }

        [Test]
        public void TheButlerNoticesWhatIsNearAndInFront()
        {
            var eyes = AssetDatabase.LoadAssetAtPath<DMSightSettings>(Data + "DMSight_Butler.asset");
            var exposure = AssetDatabase.LoadAssetAtPath<DMExposureSettings>(Data + "DMExposure_Doll.asset");
            Assert.IsTrue(eyes.IsWithin(3f, 0f, out float ahead));
            Assert.IsTrue(eyes.IsWithin(3f, 60f, out float aside));
            Assert.IsFalse(eyes.IsWithin(3f, 170f, out _), "behind it is safe");
            float Rate(float distance, float edge, float visible) => eyes.Rate(distance, eyes.edgeRate.Evaluate(edge), visible);
            Assert.Greater(Rate(3f, ahead, 1f), Rate(3f, aside, 1f));
            Assert.Greater(Rate(3f, ahead, 1f), Rate(8f, ahead, 1f));
            Assert.Greater(Rate(3f, ahead, 1f), Rate(3f, ahead, 0.4f), "half hidden");

            float walking = exposure.Spot(3.3f, 1f, false, 1f);
            Assert.AreEqual(1f, walking, 0.01f, "what the others are measured by");
            Assert.Greater(exposure.Spot(5.2f, 1f, false, 1f), walking);
            Assert.Greater(exposure.Spot(3.3f, 1f, true, 1f), walking, "carrying something big");
            Assert.Less(exposure.Spot(1.5f, exposure.crouchedSpot, false, 1f), walking);
            Assert.Less(exposure.Spot(3.3f, 1f, false, 0f), walking, "in the dark");
        }
    }
}
#endif
