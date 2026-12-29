#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>A mop cleans as many stains as its asset says before it smears, and gets clean where a method fits.</summary>
    public class DMSoilsTests
    {
        const string ScenePath = "Assets/_Sandbox/CleaningTest/CleaningTest.unity";
        const string Data = "Assets/_DreamMovers/Data/Cleaning/";

        static DMStainField Field => DMStainField.Instance;
        readonly List<Object> made = new List<Object>();
        DMMop mop;
        DMSoils soils;
        float scrub;

        IEnumerator Begin()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return Until(() => Field != null && Field.IsSpawned && DMDoll.Local != null
                && DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing, 40f, "the sandbox starts");
            scrub = Field.Settings.scrubPerSecond;
            mop = Object.FindFirstObjectByType<DMMop>();
            soils = mop.GetComponent<DMSoils>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (scrub > 0f)
            {
                Field.Settings.scrubPerSecond = scrub;
            }
            yield return LeaveRoom();
            made.ForEach(Object.Destroy);
            made.Clear();
        }

        void PlaceHead(Vector3 head)
        {
            Vector3 position = mop.transform.position + head - mop.HeadPosition;
            mop.Body.position = position;
            mop.transform.position = position;
            Physics.SyncTransforms();
        }

        int Smears() => Enumerable.Range(0, Field.Count).Count(i => Field[i].Origin == DMStainOrigin.Smear);

        IEnumerator Wipe(Vector3 floor, System.Func<bool> done, string what)
        {
            float until = Time.time + 6f;
            for (bool side = false; !done(); side = !side)
            {
                Assert.Less(Time.time, until, what);
                PlaceHead(floor + Vector3.up * 0.08f + Vector3.right * (side ? 0.12f : -0.12f));
                yield return new WaitForFixedUpdate();
            }
        }

        [Test]
        public void BothMopsCleanThreeStains()
        {
            foreach (string tool in new[] { "Mop", "OldMop" })
            {
                var numbers = AssetDatabase.LoadAssetAtPath<DMSoilSettings>($"{Data}DMSoil_{tool}.asset");
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_DreamMovers/Gameplay/{tool}.prefab");
                Assert.AreSame(numbers, prefab.GetComponent<DMSoils>().Settings, tool);
                Assert.GreaterOrEqual(numbers.stainsPerRinse, 3, tool);
                Assert.IsNotEmpty(numbers.cleanedBy, tool);
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SmearsOnlyAfterItsNumberOfStains()
        {
            yield return Begin();
            Field.Settings.scrubPerSecond = 250f;
            DMDoll doll = DMDoll.Local;
            doll.ScriptedInput = new DMDollInput();
            doll.OwnerTeleport(new Vector3(0f, 0.05f, -0.5f), 0f);
            mop.Body.constraints = RigidbodyConstraints.FreezeAll;
            mop.ServerPlace(new Vector3(0f, 0.8f, 0.7f), Quaternion.identity);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(doll.Grab.ServerGrab(mop, mop.transform.position));
            doll.OwnerSetPitch(35f);
            int most = soils.Settings.stainsPerRinse;
            Vector3 floor = new Vector3(0f, 0.02f, 1f);
            PlaceHead(floor + Vector3.up * 0.08f);
            yield return new WaitForSeconds(0.3f);
            soils.ServerClean();
            for (int i = 0; i < most; i++)
            {
                Assert.AreEqual(most - i, soils.StainsLeft);
                int stain = Field.ServerAdd(floor, Vector3.up, 0.6f, 0, DMStainOrigin.Placed);
                yield return Wipe(floor, () => Field[stain].Remaining == 0, $"stain {i + 1} is wiped away");
                Assert.IsFalse(soils.IsDirty, $"after {i + 1}");
            }
            Assert.AreEqual(0, soils.StainsLeft);
            Assert.IsTrue(soils.IsCardNoteUrgent, "told before it smears");
            Assert.AreEqual(0, Smears());
            Field.ServerAdd(floor, Vector3.up, 0.6f, 0, DMStainOrigin.Placed);
            yield return Wipe(floor, () => soils.IsDirty, "one more is too much");
            yield return Wipe(floor, () => Smears() > 0, "and it smears");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator GetsCleanWhereAMethodFits()
        {
            yield return Begin();
            var place = Object.FindFirstObjectByType<DMCleanStation>();
            DMCleanMethod water = place.Gives;
            Assert.IsNotNull(water, "the bucket gives water");
            mop.Body.constraints = RigidbodyConstraints.FreezeAll;
            Vector3 inside = place.GetComponent<Collider>().bounds.center;
            var sun = ScriptableObject.CreateInstance<DMCleanMethod>();
            sun.displayName = "햇볕";
            sun.seconds = 0.3f;
            made.Add(sun);
            var numbers = ScriptableObject.CreateInstance<DMSoilSettings>();
            made.Add(numbers);
            numbers.cleanedBy.Add(sun);
            var settings = new SerializedObject(soils);
            settings.FindProperty("settings").objectReferenceValue = numbers;
            settings.ApplyModifiedPropertiesWithoutUndo();

            // Only the sun helps: in the water it stays dirty and says what it needs.
            soils.ServerSoil(1f);
            PlaceHead(inside);
            yield return new WaitForSeconds(water.seconds + 0.3f);
            Assert.Greater(soils.Dirt01, 0f, "water does nothing for it");
            StringAssert.Contains("햇볕", soils.CardNote);

            // Two ways: either will do.
            numbers.cleanedBy.Add(water);
            yield return Until(() => soils.Dirt01 == 0f, water.seconds + 1f, "water");
            soils.ServerSoil(1f);
            place.Gives = sun;
            yield return Until(() => soils.Dirt01 == 0f, sun.seconds + 1f, "sun");

            // Not at the end that gets dirty.
            soils.ServerSoil(1f);
            PlaceHead(inside + Vector3.right * 3f);
            yield return new WaitForSeconds(sun.seconds + 0.3f);
            Assert.Greater(soils.Dirt01, 0f, "not in it");

            // Zero: it never gets dirty.
            soils.ServerClean();
            numbers.stainsPerRinse = 0;
            soils.ServerSoil(5f);
            Assert.IsFalse(soils.IsDirty);
            Assert.IsNull(soils.CardNote);
        }
    }
}
#endif
