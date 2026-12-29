#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>The part that limits how often a tool can be used, put onto each kind of tool.</summary>
    public class DMUsesTests
    {
        const string ScenePath = "Assets/_Sandbox/CleaningTest/CleaningTest.unity";

        static DMDoll Doll => DMDoll.Local;
        static DMStainField Field => DMStainField.Instance;

        readonly List<Object> made = new List<Object>();
        int lullabies;
        float scrub;

        [SetUp]
        public void SetUp() => DMNoise.Heard += OnNoise;

        void OnNoise(Vector3 at, float radius, GameObject source, DMNoiseKind kind) => lullabies += kind == DMNoiseKind.Lullaby ? 1 : 0;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DMNoise.Heard -= OnNoise;
            if (scrub > 0f && Field != null)
            {
                Field.Settings.scrubPerSecond = scrub;
            }
            yield return LeaveRoom();
            made.ForEach(Object.Destroy);
            made.Clear();
        }

        /// <summary>A tool with so many uses, in front of the doll.</summary>
        DMUses Make(string prefab, int uses, DMUsedUp after)
        {
            var numbers = ScriptableObject.CreateInstance<DMUseSettings>();
            numbers.uses = uses;
            numbers.whenUsedUp = after;
            numbers.goneAfter = 0.3f;
            made.Add(numbers);
            GameObject tool = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_DreamMovers/Gameplay/{prefab}.prefab"),
                Doll.EyePosition + Doll.ViewRotation * Vector3.forward * 1f, Quaternion.identity);
            var part = tool.AddComponent<DMUses>();
            var serialized = new SerializedObject(part);
            serialized.FindProperty("settings").objectReferenceValue = numbers;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            tool.GetComponent<NetworkObject>().Spawn(true);
            Assert.AreEqual(uses, part.Left);
            return part;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator EveryKindOfToolRunsOut()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return Until(() => Field != null && Field.IsSpawned && Doll != null && DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing, 40f, "the sandbox starts");
            Doll.ScriptedInput = new DMDollInput();
            Doll.OwnerTeleport(new Vector3(0f, 0.05f, -0.5f), 0f);
            yield return new WaitForSeconds(0.3f);

            // A needle for two blows: then it is gone, out of the hand and out of the dream.
            DMUses uses = Make("KnittingNeedle", 2, DMUsedUp.Gone);
            var needle = uses.GetComponent<DMWeapon>();
            Doll.Grab.ServerHold(needle.Tool);
            yield return null;
            Doll.Grab.ServerUseTool(Vector3.forward);
            Assert.AreEqual(1, uses.Left);
            StringAssert.Contains("1", uses.CardNote);
            yield return new WaitForSeconds(needle.Data.cooldown + 0.1f);
            Doll.Grab.ServerUseTool(Vector3.forward);
            Assert.AreEqual(0, uses.Left);
            Assert.IsTrue(uses.IsCardNoteUrgent);
            yield return Until(() => uses == null, 2f, "it is gone");
            yield return null;
            Assert.IsNull(Doll.Grab.HeldValuable);

            // A slingshot for one shot: it stays, takes no more of the shared buttons, and shows nothing left.
            uses = Make("Slingshot", 1, DMUsedUp.Stays);
            var sling = uses.GetComponent<DMWeapon>();
            Doll.Grab.ServerHold(sling.Tool);
            int shots = DMGameState.Instance.ShotsLeft;
            sling.ServerUse(Doll, Vector3.forward, 1f);
            Assert.AreEqual((shots - 1, 0), (DMGameState.Instance.ShotsLeft, uses.Left));
            yield return new WaitForSeconds(sling.Data.cooldown + 0.1f);
            sling.ServerUse(Doll, Vector3.forward, 1f);
            Assert.AreEqual(shots - 1, DMGameState.Instance.ShotsLeft, "it does not shoot any more");
            Assert.IsTrue(sling != null && Doll.Grab.HeldWork == sling, "but it is still there");
            Doll.Grab.ServerDropHeld();
            sling.NetworkObject.Despawn(true);
            yield return null;

            // A purifier plays while it has uses left.
            uses = Make("LullabyBox", 1, DMUsedUp.Stays);
            var box = uses.GetComponent<DMPurifier>();
            Doll.Grab.ServerHold(box.Tool);
            yield return null;
            lullabies = 0;
            box.ServerHold(true);
            yield return Until(() => lullabies > 0, 2f, "it plays");
            uses.ServerTake();
            yield return null;
            lullabies = 0;
            box.ServerHold(true);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0, lullabies, "used up: silent");
            Doll.Grab.ServerDropHeld();
            box.NetworkObject.Despawn(true);
            yield return null;

            // A mop for one stain leaves the second one alone.
            scrub = Field.Settings.scrubPerSecond;
            Field.Settings.scrubPerSecond = 250f;
            uses = Make("Mop", 1, DMUsedUp.Stays);
            var mop = uses.GetComponent<DMMop>();
            mop.Body.constraints = RigidbodyConstraints.FreezeAll;
            mop.ServerPlace(new Vector3(0f, 0.8f, 0.7f), Quaternion.identity);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(Doll.Grab.ServerGrab(mop, mop.transform.position));
            Doll.OwnerSetPitch(35f);
            var floor = new Vector3(0f, 0.02f, 1f);
            int first = Field.ServerAdd(floor, Vector3.up, 0.6f, 0, DMStainOrigin.Placed);
            for (float until = Time.time + 6f; Field[first].Remaining > 0;)
            {
                Assert.Less(Time.time, until, $"the first stain is wiped away; left {Field[first].Remaining}%, uses {uses.Left}");
                yield return Wipe(mop, floor);
            }
            Assert.AreEqual(0, uses.Left);
            int second = Field.ServerAdd(floor, Vector3.up, 0.6f, 0, DMStainOrigin.Placed);
            int whole = Field[second].Remaining;
            for (int i = 0; i < 30; i++)
            {
                yield return Wipe(mop, floor);
            }
            Assert.AreEqual(whole, Field[second].Remaining);
        }

        bool side;

        IEnumerator Wipe(DMMop mop, Vector3 floor)
        {
            side = !side;
            Vector3 position = mop.transform.position + floor + Vector3.up * 0.08f + Vector3.right * (side ? 0.12f : -0.12f) - mop.HeadPosition;
            mop.Body.position = position;
            mop.transform.position = position;
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
        }
    }
}
#endif
