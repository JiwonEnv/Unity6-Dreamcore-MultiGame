#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>A crouching doll walks in under what it is meant to hide under, without stopping at the edge, and out again.</summary>
    public class DMLowPlacesTests
    {
        static DMDoll Doll => DMDoll.Local;

        [UnityTearDown]
        public IEnumerator TearDown() => LeaveRoom();

        /// <summary>From one place in the room to another (cm in its plan), straight ahead.</summary>
        static IEnumerator Creep(Pose room, Vector2 from, Vector2 to, string what)
        {
            Vector3 start = room.position + room.rotation * PLGSpace.ToUnity(from);
            Vector3 end = room.position + room.rotation * PLGSpace.ToUnity(to);
            Vector3 way = end - start;
            Doll.ScriptedInput = new DMDollInput { Crouch = true };
            Doll.OwnerTeleport(start + Vector3.up * 0.05f, Quaternion.LookRotation(way).eulerAngles.y);
            Doll.OwnerSetPitch(0f);
            yield return new WaitForSeconds(0.3f);
            Doll.ScriptedInput = new DMDollInput { Crouch = true, Move = Vector2.up };
            float needs = way.magnitude / 1.5f;
            float until = Time.time + needs * 1.3f + 0.2f;
            float Along() => Vector3.Dot(Doll.transform.position - start, way.normalized);
            while (Time.time < until && Along() < way.magnitude)
            {
                yield return null;
            }
            float got = Along();
            Doll.ScriptedInput = new DMDollInput { Crouch = true };
            Assert.GreaterOrEqual(got, way.magnitude - 0.05f, $"{what}: stopped after {got:0.00} of {way.magnitude:0.00} m");
            yield return null;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator CrouchingItGoesUnderDesksAndTheBigChair()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/ProcGen.unity", LoadSceneMode.Single);
            yield return null;
            NetworkManager.Singleton.StartHost();
            yield return Until(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && Doll != null, 60f, "the dream");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            foreach (DMValuable thing in DMValuable.All.ToList())
            {
                // Nothing in the way.
                thing.NetworkObject.Despawn(true);
            }
            DMGameMode.Instance.IgnoreAllDown = true;
            PLGGenerator map = DMLevelSync.Map;
            Assert.GreaterOrEqual(map.Desk.ClothBottom, DMDoll.CrouchedHeight * 100f + 10f, "room over its head");
            Assert.Less(map.Desk.Clearance, DMDoll.StandingHeight * 100f, "standing it stays outside");
            int desks = 0;
            bool chair = false;
            for (int i = 0; i < map.Layout.Modules.Count; i++)
            {
                PLGPlacedModule placed = map.Layout.Modules[i];
                if (placed.Removed)
                {
                    continue;
                }
                PLGModuleDef def = map.Modules[placed.Def];
                Pose room = map.GetModulePose(i);
                foreach (PLGDesk desk in def.Desks)
                {
                    desks++;
                    // Its open side is the one towards the middle of the room; also along it, and from its short side.
                    var front = new Vector2(desk.Center.x, desk.Center.y + desk.Size.y * 0.5f + 60f);
                    yield return Creep(room, front, desk.Center, $"{def.Name}, desk from the front");
                    Assert.IsTrue(Doll.IsCrouched);
                    Doll.ScriptedInput = new DMDollInput();
                    yield return new WaitForSeconds(0.3f);
                    Assert.IsTrue(Doll.IsCrouched, "no room to stand up under it");
                    yield return Creep(room, desk.Center, front, $"{def.Name}, out again");
                    yield return Creep(room, new Vector2(desk.Center.x + desk.Size.x * 0.5f + 60f, desk.Center.y), desk.Center, $"{def.Name}, desk from the side");
                    yield return Creep(room, front + Vector2.right * 45f, desk.Center + Vector2.right * 45f, $"{def.Name}, close to a leg");
                }
                if (placed.Theme >= 0 && placed.Theme < map.Themes.Count && map.Themes[placed.Theme].Name == "TeacupParlor" && def.Role == PLGRole.Room)
                {
                    chair = true;
                    PLGPropBox seat = map.Themes[placed.Theme].Props.Where(p => p.Module == def.Name).Select(p => p.Box).First(b => Mathf.Abs(b.Size.z - 8f) < 0.1f);
                    var middle = new Vector2(seat.Center.x, seat.Center.y);
                    yield return Creep(room, middle + Vector2.right * 110f, middle, $"{def.Name}, the big chair");
                }
            }
            Assert.Greater(desks, 0);
            Assert.IsTrue(chair, "a tea parlor in this dream");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator CrouchingItStillClimbsSteps()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_Sandbox/CleaningTest/CleaningTest.unity", LoadSceneMode.Single);
            yield return Until(() => Doll != null && DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing, 40f, "the sandbox starts");
            for (int i = 0; i < 4; i++)
            {
                var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                step.transform.localScale = new Vector3(2f, 0.15f * (i + 1), 0.3f + (i == 3 ? 2f : 0f));
                step.transform.position = new Vector3(0f, 0.075f * (i + 1), 1f + 0.3f * i + (i == 3 ? 1f : 0f));
            }
            Physics.SyncTransforms();
            yield return Creep(new Pose(Vector3.zero, Quaternion.identity), new Vector2(0f, 0f), new Vector2(230f, 0f), "up the stairs");
            Assert.Greater(Doll.transform.position.y, 0.55f);
        }
    }
}
#endif
