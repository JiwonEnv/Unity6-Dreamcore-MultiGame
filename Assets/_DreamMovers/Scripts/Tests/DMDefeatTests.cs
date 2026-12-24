#if UNITY_EDITOR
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
    /// <summary>Weapons in the hand, monsters that reel and go, and the task that asks for it, in a real dream with one player.</summary>
    public class DMDefeatTests
    {
        const int Seed = 535117761;
        const string ScenePath = "Assets/_DreamMovers/Scenes/ProcGen.unity";

        static NetworkManager Net => NetworkManager.Singleton;
        static DMGameState State => DMGameState.Instance;
        static DMDoll Doll => DMDoll.Local;
        static Transform Hall => DMGameMode.Instance.Generator.transform;
        static DMButler Butler => DMMonster.All.OfType<DMButler>().First();
        static DMBellHorse Horse => DMMonster.All.OfType<DMBellHorse>().First();
        static DMWeapon Needle => DMValuable.All.OfType<DMWeapon>().First(w => w.Data is DMMeleeWeaponData);
        static DMWeapon Slingshot => DMValuable.All.OfType<DMWeapon>().First(w => w.Data is DMRangedWeaponData);

        string settingsPath;

        [SetUp]
        public void SetUp()
        {
            settingsPath = System.IO.Path.Combine(Application.temporaryCachePath, $"settings_defeat_{System.Guid.NewGuid():N}.json");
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
            Scene empty = SceneManager.CreateScene($"DMDefeat Empty {System.Guid.NewGuid():N}");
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
            System.IO.File.Delete(settingsPath);
        }

        static FieldInfo Field(System.Type type, string name) =>
            type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic) ?? (type.BaseType != null ? Field(type.BaseType, name) : null);

        static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup, until, $"timed out: {what}");
                yield return null;
            }
        }

        /// <summary>A dream that asks for both monsters.</summary>
        static IEnumerator StartDream()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            PLGGenerator generator = DMGameMode.Instance.Generator;
            Field(typeof(PLGGenerator), "seed").SetValue(generator, Seed);
            Field(typeof(PLGGenerator), "newSeedEachRun").SetValue(generator, false);
            var tasks = (DMObjectiveSet)Field(typeof(DMGameMode), "objectiveSet").GetValue(DMGameMode.Instance);
            Field(typeof(DMObjective), "weight").SetValue(tasks.Defeat, 1);
            Field(typeof(DMObjective), "always").SetValue(tasks.Defeat, true);
            Field(typeof(DMDefeatObjective), "monsters").SetValue(tasks.Defeat, new Vector2Int(2, 2));
            Assert.IsTrue(Net.StartHost(), "host started");
            yield return Until(() => State != null && State.RoundState == DMRoundState.Playing && Doll != null, 40f, "the dream starts");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            DMGameMode.Instance.IgnoreAllDown = true;
        }

        static IEnumerator Input(DMDollInput input)
        {
            Doll.ScriptedInput = input;
            yield return null;
            Doll.ScriptedInput = null;
            yield return new WaitForSeconds(0.15f);
        }

        static DMObjectiveProgress Line()
        {
            Assert.IsTrue(State.TryGetObjective(DMObjectiveKind.Defeat, out DMObjectiveProgress line), "the list asks for monsters");
            return line;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator WeaponsDriveMonstersOff()
        {
            yield return StartDream();
            Assert.AreEqual("몬스터 퇴치 0 / 2", Line().Label);
            Assert.AreEqual(2, DMValuable.All.OfType<DMWeapon>().Count(), "one of each beside the starts");
            yield return new WaitForSeconds(1f);
            foreach (DMWeapon weapon in DMValuable.All.OfType<DMWeapon>())
            {
                Vector3 at = Hall.InverseTransformPoint(weapon.transform.position);
                Assert.That(at.y, Is.InRange(-0.05f, 0.6f), $"{weapon.DisplayName} lies on the floor ({at})");
                Assert.Less(new Vector2(at.x + 3.6f, at.z).magnitude, 2.5f, $"{weapon.DisplayName} is where it was put ({at})");
            }

            // One press takes it, letting go of the button does not drop it, the interact key does.
            Doll.OwnerTeleport(Hall.TransformPoint(new Vector3(0f, 0.05f, 0.5f)), Hall.eulerAngles.y);
            Doll.OwnerSetPitch(0f);
            yield return new WaitForSeconds(0.3f);
            DMWeapon needle = Needle;
            needle.transform.SetPositionAndRotation(Doll.EyePosition + Hall.forward * 1.2f, Hall.rotation);
            needle.Body.position = needle.transform.position;
            Physics.SyncTransforms();
            yield return Input(new DMDollInput { GrabPressed = true });
            yield return Input(new DMDollInput { GrabReleased = true });
            Assert.AreSame(needle, Doll.Grab.HeldTool);
            Assert.IsTrue(needle.Body.isKinematic);
            Assert.IsFalse(needle.GetComponentInChildren<Collider>().enabled, "nothing bumps into it");
            yield return new WaitForSeconds(0.3f);
            Assert.Less(Vector3.Distance(needle.transform.position, Doll.EyePosition), 1f, "in the hand");

            // From inside the safe room nothing reaches a monster.
            DMButler butler = Butler;
            Vector3 home = butler.transform.position;
            DMDefeatHit none = default;
            Assert.IsFalse(butler.Health.ServerHit(none), "a blow without damage is none");
            butler.transform.position = Doll.transform.position + Hall.forward * 1.3f;
            Doll.Grab.ServerUseTool(Hall.forward);
            Assert.AreEqual(butler.Health.Max, butler.Health.Left, "not from the safe room");
            butler.transform.position = home;
            yield return Input(new DMDollInput { Interact = true });
            Assert.IsNull(Doll.Grab.HeldValuable, "put down");
            Assert.IsFalse(needle.Body.isKinematic);
            yield return new WaitForSeconds(1f);
            Assert.Greater(Hall.InverseTransformPoint(needle.transform.position).y, -0.1f, "it lies on the floor again");

            // The butler: hit, it reels, then goes looking for whoever did that.
            yield return DMFightCheck.StandBefore(Doll, butler, 1.5f);
            Assert.IsTrue(DMFightCheck.Take(Doll, needle));
            butler.ThinkPaused = false;
            Doll.Grab.ServerUseTool(DMFightCheck.AimAt(Doll, butler));
            Assert.AreEqual(butler.Health.Max - 2, butler.Health.Left);
            Assert.IsTrue(butler.Health.IsStaggered);
            Doll.Grab.ServerUseTool(DMFightCheck.AimAt(Doll, butler));
            Assert.AreEqual(butler.Health.Max - 2, butler.Health.Left, "not again before the swing is over");
            Vector3 stood = butler.transform.position;
            yield return new WaitForSeconds(0.7f);
            Assert.Less(Vector3.Distance(stood, butler.transform.position), 0.05f, "it stands while it reels");
            Assert.IsFalse(butler.IsReachingFor(0));
            Doll.OwnerTeleport(Hall.TransformPoint(new Vector3(0f, 0.05f, 0.5f)), Hall.eulerAngles.y);
            yield return Until(() => !butler.Health.IsStaggered, 3f, "steady again");
            yield return Until(() => butler.State == DMMonsterState.Search || butler.State == DMMonsterState.Chase, 2f, "it goes looking");
            butler.ThinkPaused = true;
            yield return DMFightCheck.StandBefore(Doll, butler, 1.5f);
            butler.Health.ServerHit(new DMDefeatHit(1, 1f, Doll.transform.position));
            Assert.IsFalse(butler.Health.IsStaggered, "it cannot be kept reeling");

            // Behind its back or out of reach the needle finds nothing.
            int left = butler.Health.Left;
            Doll.Grab.ServerUseTool(-DMFightCheck.AimAt(Doll, butler));
            Assert.AreEqual(left, butler.Health.Left, "the other way");
            yield return new WaitForSeconds(needle.Data.cooldown);
            yield return DMFightCheck.StrikeUntilGone(Doll, butler);
            Assert.IsTrue(butler.Health.IsDefeated);
            Assert.AreEqual("몬스터 퇴치 1 / 2", Line().Label);
            Assert.IsFalse(butler.GetComponent<CapsuleCollider>().enabled);
            butler.ThinkPaused = false;
            Assert.IsFalse(butler.Health.ServerHit(new DMDefeatHit(5, 1f, Vector3.zero)), "gone is gone");
            yield return Until(() => !butler.BodyRoot.gameObject.activeSelf, 3f, "it fades");
            stood = butler.transform.position;
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(DMMonsterState.Idle, butler.State);
            Assert.Less(Vector3.Distance(stood, butler.transform.position), 0.05f, "nothing walks on");
            Assert.IsNotNull(Doll, "and nobody is caught");

            // The horse from afar: buttons run out one by one.
            DMBellHorse horse = Horse;
            DMWeapon slingshot = Slingshot;
            Doll.Grab.ServerDropHeld();
            yield return DMFightCheck.StandBefore(Doll, horse, 4f);
            Assert.IsTrue(DMFightCheck.Take(Doll, slingshot));
            int buttons = slingshot.UsesLeft;
            Assert.AreEqual(12, buttons);
            Doll.Grab.ServerUseTool(Vector3.up);
            Assert.AreEqual(buttons - 1, slingshot.UsesLeft, "a miss costs one too");
            Assert.AreEqual(horse.Health.Max, horse.Health.Left);
            yield return new WaitForSeconds(slingshot.Data.cooldown);
            yield return DMFightCheck.StrikeUntilGone(Doll, horse);
            Assert.IsTrue(horse.Health.IsDefeated);
            Assert.AreEqual(buttons - 1 - horse.Health.Max, slingshot.UsesLeft);
            Assert.AreEqual("몬스터 퇴치 2 / 2", Line().Label);
            Assert.IsTrue(Line().IsComplete);
            while (!slingshot.IsEmpty)
            {
                Doll.Grab.ServerUseTool(Vector3.up);
                yield return null;
            }
            yield return new WaitForSeconds(slingshot.Data.cooldown);
            Doll.Grab.ServerUseTool(Vector3.up);
            Assert.AreEqual(0, slingshot.UsesLeft);
        }

        /// <summary>A health asset that says so brings the monster back; the task has counted it all the same.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator AMonsterMayComeBack()
        {
            yield return StartDream();
            DMButler butler = Butler;
            DMHealthSettings again = Object.Instantiate(butler.Health.Settings);
            again.returnAfterSeconds = 2f;
            Field(typeof(DMMonsterHealth), "settings").SetValue(butler.Health, again);
            Vector3 home = butler.transform.position;
            Assert.IsTrue(butler.Health.ServerHit(new DMDefeatHit(100, 0f, home)));
            Assert.IsTrue(butler.Health.IsDefeated);
            yield return new WaitForSeconds(1.4f);
            Assert.IsFalse(butler.BodyRoot.gameObject.activeSelf);
            yield return Until(() => !butler.Health.IsDefeated, 3f, "it is back");
            yield return null;
            yield return null;
            Assert.AreEqual(again.health, butler.Health.Left);
            Assert.IsTrue(butler.BodyRoot.gameObject.activeSelf);
            Assert.AreEqual(Vector3.one, butler.BodyRoot.localScale);
            Assert.Less(butler.BodyRoot.localPosition.magnitude, 0.01f);
            Assert.IsTrue(butler.GetComponent<CapsuleCollider>().enabled);
            Assert.Less(Vector3.Distance(home, butler.transform.position), 0.5f);
            Assert.AreEqual(1, Line().Current);
        }
    }
}
#endif
