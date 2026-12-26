using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DreamMovers.Tests
{
    /// <summary>The doll's jump on its own: a capsule and a floor, no room and no round.</summary>
    public class DMDollMoverTests
    {
        const float FarAway = 500f;

        GameObject floor;
        GameObject body;
        DMDollSettings settings;
        DMDollMover mover;

        float Height => body.transform.position.y - FarAway;

        [SetUp]
        public void Build()
        {
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, FarAway - 0.5f, 0f);
            floor.transform.localScale = new Vector3(20f, 1f, 20f);
            body = new GameObject("Jumper");
            body.transform.position = new Vector3(0f, FarAway + 1f, 0f);
            settings = ScriptableObject.CreateInstance<DMDollSettings>();
            mover = new DMDollMover(body.AddComponent<CharacterController>(), settings);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void Clear()
        {
            Object.Destroy(floor);
            Object.Destroy(body);
            Object.Destroy(settings);
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator PressedJustBeforeLandingStillJumps()
        {
            bool pressed = false;
            float highest = 0f;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                bool now = !pressed && Height < 0.2f;
                pressed |= now;
                mover.Move(new DMDollInput { Jump = now }, false);
                if (pressed && Height > highest && t > 0.6f)
                {
                    highest = Height;
                }
                yield return null;
            }
            Assert.IsTrue(pressed);
            Assert.Greater(highest, 0.4f, "jumped as soon as it landed");
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator PressedFarTooEarlyDoesNothing()
        {
            settings.jumpEarlySeconds = 0f;
            bool pressed = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                bool now = !pressed && Height < 0.2f && Height > 0.1f;
                pressed |= now;
                mover.Move(new DMDollInput { Jump = now }, false);
                yield return null;
            }
            Assert.Less(Height, 0.1f, "the asset's number decides how early counts");
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator JustOffTheEdgeStillJumpsButOnlyOnce()
        {
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                mover.Move(default, false);
                yield return null;
            }
            Assert.Less(Height, 0.1f, "stands");
            floor.SetActive(false);
            Physics.SyncTransforms();
            mover.Move(default, false);
            yield return null;
            mover.Move(default, false);
            yield return null;
            mover.Move(new DMDollInput { Jump = true }, false);
            yield return null;
            float highest = Height;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                // Hammering the key in the air does not fly.
                mover.Move(new DMDollInput { Jump = true }, false);
                highest = Mathf.Max(highest, Height);
                yield return null;
            }
            Assert.Greater(highest, 0.4f, "jumped off the edge");
            Assert.Less(highest, 1.2f, "one jump high, not two");
            Assert.Less(Height, 0f, "and fell");
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator ALoadSlowsTheWalkButNotTheCrouch()
        {
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                mover.Move(default, false);
                yield return null;
            }
            float free = 0f, loaded = 0f, crouched = 0f;
            var forward = new DMDollInput { Move = Vector2.up };
            yield return Walk(forward, false, 1f, speed => free = speed);
            yield return Walk(forward, false, 0.75f, speed => loaded = speed);
            yield return Walk(forward, true, 0.75f, speed => crouched = speed);
            Assert.AreEqual(settings.walkSpeed, free, 0.15f);
            Assert.AreEqual(settings.walkSpeed * 0.75f, loaded, 0.15f);
            Assert.AreEqual(settings.crouchSpeed, crouched, 0.15f, "slow enough already");
        }

        /// <summary>Half a second to get going, then how fast it is.</summary>
        IEnumerator Walk(DMDollInput input, bool low, float load, System.Action<float> speed)
        {
            float from = 0f, since = 0f;
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                if (since == 0f && t >= 0.5f)
                {
                    from = body.transform.position.z;
                    since = Time.time;
                }
                mover.Move(input, low, load);
                yield return null;
            }
            speed((body.transform.position.z - from) / (Time.time - since));
        }
    }
}
