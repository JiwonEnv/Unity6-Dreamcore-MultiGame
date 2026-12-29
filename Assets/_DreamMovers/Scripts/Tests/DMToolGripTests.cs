using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>The mop in the hand: by its handle however it was picked up, its head on the floor its holder looks at.</summary>
    public class DMToolGripTests
    {
        const string ScenePath = "Assets/_Sandbox/CleaningTest/CleaningTest.unity";

        static DMDoll Doll => DMDoll.Local;
        static DMStainField Field => DMStainField.Instance;
        DMMop mop;

        IEnumerator Begin()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return Until(() => Field != null && Field.IsSpawned && Doll != null
                && DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing, 40f, "the sandbox starts");
            mop = Object.FindFirstObjectByType<DMMop>();
            Doll.ScriptedInput = new DMDollInput();
            Doll.OwnerTeleport(new Vector3(0f, 0.05f, -0.5f), 0f);
            Doll.OwnerSetPitch(0f);
            yield return new WaitForSeconds(0.2f);
        }

        [UnityTearDown]
        public IEnumerator TearDown() => LeaveRoom();

        /// <summary>Lying on the floor in front of the doll, and taken hold of this far along it (m from its middle).</summary>
        IEnumerator PickUp(float along)
        {
            Doll.Grab.ServerDropHeld();
            Quaternion lying = Quaternion.Euler(90f, 70f, 0f);
            mop.Body.linearVelocity = mop.Body.angularVelocity = Vector3.zero;
            mop.ServerPlace(Doll.transform.position + new Vector3(0f, 0.1f, 1.2f), lying);
            Physics.SyncTransforms();
            Assert.IsTrue(Doll.Grab.ServerGrab(mop, mop.transform.TransformPoint(new Vector3(0f, along, 0f))), $"taken at {along}");
            yield return new WaitForSeconds(0.8f);
            Assert.AreSame(mop, Doll.Grab.HeldValuable, "in the hand");
        }

        static void LookAtFloor(float metresAhead) => Doll.OwnerSetPitch(Mathf.Atan2(Doll.EyePosition.y, metresAhead) * Mathf.Rad2Deg);

        [UnityTest, Timeout(120000)]
        public IEnumerator WhereverItIsPickedUpItsHeadIsOnTheFloor()
        {
            yield return Begin();
            foreach (float along in new[] { -0.55f, 0f, 0.55f })
            {
                LookAtFloor(1.1f);
                yield return PickUp(along);
                Vector3 seen = Doll.transform.position + Vector3.forward * 1.1f;
                Vector3 head = mop.HeadPosition;
                Assert.Less(Vector2.Distance(new Vector2(head.x, head.z), new Vector2(seen.x, seen.z)), 0.15f, $"taken at {along}: the head is where it looks");
                Assert.Less(head.y, 0.2f, $"taken at {along}: down on the floor");
                Assert.IsTrue(mop.Grip.IsTouching);
                Assert.Greater(mop.transform.up.y, 0.4f, $"taken at {along}: the handle is up");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ASnapTurnDoesNotCatchItOnTheBody()
        {
            yield return Begin();
            LookAtFloor(1.1f);
            yield return PickUp(0f);
            foreach (float yaw in new[] { 180f, 0f, 120f, -60f, 90f, -90f })
            {
                Doll.OwnerTeleport(Doll.transform.position, yaw);
                yield return new WaitForSeconds(0.6f);
                Vector3 seen = Doll.transform.position + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 1.1f;
                Vector3 head = mop.HeadPosition;
                Assert.Less(Vector2.Distance(new Vector2(head.x, head.z), new Vector2(seen.x, seen.z)), 0.15f, $"turned to {yaw}: the head is where it looks");
                Assert.IsTrue(mop.Grip.IsTouching, $"turned to {yaw}: on the floor");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator LookingToAndFroCleans()
        {
            yield return Begin();
            // Not with a mop that is full before the stain is gone: the others here give it dirt too.
            bool dirt = Field.Settings.dirtEnabled;
            Field.Settings.dirtEnabled = false;
            int stain = Field.ServerAdd(Doll.transform.position + new Vector3(0f, -0.03f, 1.1f), Vector3.up, 0.6f, 0, DMStainOrigin.Placed);
            LookAtFloor(1.1f);
            yield return PickUp(0f);
            float from = Time.time;
            while (Field[stain].Remaining > 0 && Time.time - from < 12f)
            {
                Doll.OwnerTeleport(Doll.transform.position, 12f * Mathf.Sin((Time.time - from) * 6f));
                yield return null;
            }
            Field.Settings.dirtEnabled = dirt;
            Assert.AreEqual(0, Field[stain].Remaining, "one stain is wiped away within twelve seconds");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator CarriedItIsOffTheFloorAndFarOffItStaysWithinReach()
        {
            yield return Begin();
            LookAtFloor(1.1f);
            yield return PickUp(0.3f);
            Doll.OwnerSetPitch(-5f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(mop.Grip.IsTouching, "looking ahead it is carried");
            Assert.Greater(mop.HeadPosition.y, mop.Grip.Settings.liftMetres, "off the floor");
            LookAtFloor(3f);
            yield return new WaitForSeconds(0.5f);
            float away = Vector3.ProjectOnPlane(mop.HeadPosition - Doll.transform.position, Vector3.up).magnitude;
            Assert.AreEqual(mop.Grip.Settings.farthest, away, 0.15f, "as far as it goes");
            Assert.IsTrue(mop.Grip.IsTouching, "and on the floor there");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WalkingWithItIsNotSlower()
        {
            yield return Begin();
            LookAtFloor(1.1f);
            yield return PickUp(0f);
            Vector3 from = Doll.transform.position;
            Doll.ScriptedInput = new DMDollInput { Move = Vector2.up };
            float farthest = 0f;
            for (float until = Time.time + 1f; Time.time < until;)
            {
                yield return null;
                farthest = Mathf.Max(farthest, Vector3.ProjectOnPlane(mop.HeadPosition - Doll.transform.position, Vector3.up).magnitude);
            }
            float with = Vector3.Distance(from, Doll.transform.position);
            Assert.Less(farthest, 1.6f, "the head keeps up");
            Doll.ScriptedInput = new DMDollInput();
            Doll.Grab.ServerDropHeld();
            mop.ServerPlace(new Vector3(4f, 1f, -4f), Quaternion.identity);
            Doll.OwnerTeleport(from, 0f);
            yield return new WaitForSeconds(0.4f);
            from = Doll.transform.position;
            Doll.ScriptedInput = new DMDollInput { Move = Vector2.up };
            yield return new WaitForSeconds(1f);
            Doll.ScriptedInput = new DMDollInput();
            Assert.AreEqual(Vector3.Distance(from, Doll.transform.position), with, 0.4f, "it does not walk into its own mop");
        }
    }
}
