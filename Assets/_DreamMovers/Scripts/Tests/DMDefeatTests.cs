#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using static DreamMovers.Tests.DMTestKit;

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
        static DMWeapon Needle => DMHandTool.All<DMWeapon>().First(w => w is DMMeleeWeapon);
        static DMWeapon Slingshot => DMHandTool.All<DMWeapon>().First(w => w is DMRangedWeapon);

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
            Assert.AreEqual(2, DMHandTool.All<DMWeapon>().Count(), "one of each beside the starts");
            yield return new WaitForSeconds(1f);
            foreach (DMWeapon weapon in DMHandTool.All<DMWeapon>())
            {
                Vector3 at = Hall.InverseTransformPoint(weapon.transform.position);
                Assert.That(at.y, Is.InRange(-0.05f, 0.6f), $"{weapon.Tool.DisplayName} lies on the floor ({at})");
                Assert.Less(new Vector2(at.x + 3.6f, at.z).magnitude, 2.5f, $"{weapon.Tool.DisplayName} is where it was put ({at})");
            }

            // One press takes it, letting go of the button does not drop it, its own key does.
            Doll.OwnerTeleport(Hall.TransformPoint(new Vector3(0f, 0.05f, 0.5f)), Hall.eulerAngles.y);
            Doll.OwnerSetPitch(0f);
            yield return new WaitForSeconds(0.3f);
            DMWeapon needle = Needle;
            needle.transform.SetPositionAndRotation(Doll.EyePosition + Hall.forward * 1.2f, Hall.rotation);
            needle.Tool.Body.position = needle.transform.position;
            Physics.SyncTransforms();
            yield return Input(new DMDollInput { GrabPressed = true });
            yield return Input(new DMDollInput { GrabReleased = true });
            Assert.AreSame(needle, Doll.Grab.HeldWork);
            Assert.IsTrue(needle.Tool.Body.isKinematic);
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
            yield return Land(needle);
            Assert.AreEqual(butler.Health.Max, butler.Health.Left, "not from the safe room");
            butler.transform.position = home;
            yield return Input(new DMDollInput { Drop = true });
            Assert.IsNull(Doll.Grab.HeldValuable, "put down");
            Assert.IsFalse(needle.Tool.Body.isKinematic);
            yield return new WaitForSeconds(1f);
            Assert.Greater(Hall.InverseTransformPoint(needle.transform.position).y, -0.1f, "it lies on the floor again");

            // The butler: hit, it reels, then goes looking for whoever did that.
            yield return DMFightCheck.StandBefore(Doll, butler, 1.5f);
            Assert.IsTrue(DMFightCheck.Take(Doll, needle));
            butler.ThinkPaused = false;
            Vector3 before = butler.transform.position;
            Doll.Grab.ServerUseTool(DMFightCheck.AimAt(Doll, butler));
            Assert.AreEqual(butler.Health.Max, butler.Health.Left, "the needle has not got there yet");
            yield return Land(needle);
            Assert.AreEqual(butler.Health.Max - 2, butler.Health.Left, "once a swing");
            Assert.IsTrue(butler.Health.IsStaggered);
            Doll.Grab.ServerUseTool(DMFightCheck.AimAt(Doll, butler));
            Assert.AreEqual(butler.Health.Max - 2, butler.Health.Left, "not again before the swing is over");
            yield return new WaitForSeconds(0.4f);
            Vector3 stood = butler.transform.position;
            float shoved = Vector3.Dot(stood - before, (before - Doll.transform.position).normalized);
            Assert.That(shoved, Is.InRange(needle.Data.knockback * 0.5f, needle.Data.knockback * 1.1f), "shoved away from the blow");
            yield return new WaitForSeconds(0.25f);
            Assert.Less(Vector3.Distance(stood, butler.transform.position), 0.05f, "it stands while it reels");
            Assert.IsFalse(butler.IsReachingFor(0));
            Doll.OwnerTeleport(Hall.TransformPoint(new Vector3(0f, 0.05f, 0.5f)), Hall.eulerAngles.y);
            yield return Until(() => !butler.Health.IsStaggered, 3f, "steady again");
            yield return Until(() => butler.State == DMMonsterState.Search || butler.State == DMMonsterState.Chase, 2f, "it goes looking");
            butler.ThinkPaused = true;
            butler.GetComponent<NavMeshAgent>().ResetPath();
            yield return DMFightCheck.StandBefore(Doll, butler, 1.5f);
            butler.Health.ServerHit(new DMDefeatHit(1, 1f, Doll.transform.position));
            Assert.IsFalse(butler.Health.IsStaggered, "it cannot be kept reeling");

            // Behind its back or out of reach the needle finds nothing.
            int left = butler.Health.Left;
            float facing = Doll.transform.eulerAngles.y;
            Doll.OwnerTeleport(Doll.transform.position, facing + 180f);
            yield return null;
            Doll.Grab.ServerUseTool(Doll.transform.forward);
            yield return new WaitForSeconds(needle.Data.cooldown);
            Assert.AreEqual(left, butler.Health.Left, "the other way");
            Doll.OwnerTeleport(Doll.transform.position, facing);
            yield return null;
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
            int buttons = State.ShotsLeft;
            Assert.AreEqual(State.Settings.shots, buttons);
            Assert.AreEqual(buttons, State.ShotsTotal);
            // Up, not back: off a wall behind it a button can still come back and hit the horse.
            Doll.Grab.ServerUseTool(Vector3.up);
            Assert.AreEqual(buttons - 1, State.ShotsLeft, "a miss costs one too");
            yield return new WaitForSeconds(slingshot.Data.cooldown);
            Assert.AreEqual(horse.Health.Max, horse.Health.Left);
            yield return DMFightCheck.StrikeUntilGone(Doll, horse);
            Assert.IsTrue(horse.Health.IsDefeated);
            Assert.AreEqual(buttons - 1 - horse.Health.Max, State.ShotsLeft, "every shot on its way arrived");
            Assert.AreEqual("몬스터 퇴치 2 / 2", Line().Label);
            Assert.IsTrue(Line().IsComplete);
            while (State.ShotsLeft > 0)
            {
                Doll.Grab.ServerUseTool(Vector3.up);
                yield return null;
            }
            yield return new WaitForSeconds(slingshot.Data.cooldown);
            int flying = Object.FindObjectsByType<DMWeaponShot>(FindObjectsSortMode.None).Length;
            Doll.Grab.ServerUseTool(Vector3.up);
            Assert.AreEqual(0, State.ShotsLeft);
            Assert.AreEqual(flying, Object.FindObjectsByType<DMWeaponShot>(FindObjectsSortMode.None).Length, "nothing left, nothing flies");
        }

        static object Land(DMWeapon weapon) => new WaitForSeconds(DMFightCheck.SecondsToLand(weapon));

        static DMWeaponShot OnlyShot() => Object.FindObjectsByType<DMWeaponShot>(FindObjectsSortMode.None).Single();

        /// <summary>The button really drawn, let go, dropping, bouncing and shoving, and the needle really passing through things.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator WeaponsAreRealThings()
        {
            yield return StartDream();
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.transform.position += Vector3.down * 50f;
            }
            Doll.OwnerTeleport(Hall.TransformPoint(new Vector3(0f, 0.05f, -2f)), Hall.eulerAngles.y);
            Doll.OwnerSetPitch(0f);
            yield return new WaitForSeconds(0.4f);
            DMWeapon slingshot = Slingshot;
            var data = (DMRangedWeaponData)slingshot.Data;
            Assert.IsTrue(DMFightCheck.Take(Doll, slingshot));
            yield return new WaitForSeconds(0.1f);
            DMToolHud hud = Object.FindFirstObjectByType<DMToolHud>();
            Assert.IsTrue(hud.IsShown, "in the hand it says what it has");
            Assert.AreEqual(State.ShotsLeft.ToString(), Object.FindFirstObjectByType<DMHotbar>().Pocket(0).Count);

            // That it is nearly empty is said for a moment only; the number on the pocket stays.
            var supply = (NetworkVariable<byte>)typeof(DMGameState).GetField("shotsLeft", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(State);
            byte before = supply.Value;
            supply.Value = (byte)data.hud.lowAt;
            yield return null;
            yield return null;
            Assert.AreEqual(data.hud.lowText, hud.Root.Q<Label>("tool-hint").text);
            yield return new WaitForSeconds(data.hud.countNoteSeconds + 0.1f);
            Assert.AreEqual(string.Empty, hud.Root.Q<Label>("tool-hint").text);
            supply.Value = before;

            // A tap is not a shot; a menu in between is not one either.
            int shots = State.ShotsLeft;
            yield return Input(new DMDollInput { GrabPressed = true });
            yield return Input(new DMDollInput { GrabReleased = true, GrabCancelled = true });
            Doll.ScriptedInput = new DMDollInput { GrabPressed = true };
            yield return null;
            Doll.ScriptedInput = new DMDollInput { GrabReleased = true };
            yield return null;
            Doll.ScriptedInput = null;
            yield return null;
            Assert.AreEqual(shots, State.ShotsLeft, "hardly drawn: nothing shot");

            // Held for the whole draw: the ring is full, the shot fast.
            Doll.ScriptedInput = new DMDollInput { GrabPressed = true };
            yield return null;
            Doll.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(data.drawSeconds * 0.5f);
            float half = ((DMRangedWeapon)slingshot).Draw;
            Assert.That(half, Is.InRange(0.3f, 0.75f), "half drawn");
            Assert.AreEqual(Visibility.Visible, hud.Root.Q("tool-ring").resolvedStyle.visibility);
            yield return new WaitForSeconds(data.drawSeconds * 0.7f);
            Assert.AreEqual(1f, ((DMRangedWeapon)slingshot).Draw);
            Assert.AreEqual("꽉 당김!", hud.Root.Q<Label>("tool-hint").text);
            Doll.ScriptedInput = new DMDollInput { GrabReleased = true };
            yield return null;
            Doll.ScriptedInput = null;
            Assert.AreEqual(shots - 1, State.ShotsLeft);
            DMWeaponShot shot = OnlyShot();
            var body = shot.GetComponent<Rigidbody>();
            Assert.That(body.linearVelocity.magnitude, Is.InRange(data.shotSpeed.y * 0.85f, data.shotSpeed.y * 1.1f), "full speed");
            float flownFrom = shot.transform.position.y;
            yield return Until(() => body.linearVelocity.magnitude < data.shotSpeed.y * 0.7f, 2f, "it meets a wall");
            Assert.Greater(Vector3.Dot(-Hall.forward, body.linearVelocity), 0.5f, "and comes back from it");
            yield return new WaitForSeconds(1f);
            Assert.Less(shot.transform.position.y, flownFrom - 0.5f, "it drops");
            Assert.Greater(Hall.InverseTransformPoint(shot.transform.position).y, -0.05f, "onto the floor, not through it");
            yield return Until(() => shot == null, data.vanishSeconds + 1f, "gone after a while, nobody picks it up");

            // The less it is drawn, the shorter it flies.
            Assert.Less(Flight(data, 0.2f), Flight(data, 1f) * 0.6f);

            // A shot shoves what it meets, and that cracks from the knock like from any other.
            DMValuable vase = DMValuable.All.First(v => !(v is DMHandTool) && v.MassKg < 3f && v.MaxCracks > 1 && !v.IsSturdy);
            yield return Before(vase, 2.2f);
            int cracks = vase.Cracks;
            Vector3 stood = vase.transform.position;
            Doll.Grab.ServerUseTool(vase.transform.position - Doll.EyePosition);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(vase == null || vase.Cracks == cracks + 1, "one crack from one button");
            Assert.IsTrue(vase == null || Vector3.Distance(stood, vase.transform.position) > 0.01f, "shoved");

            // The needle: rolls on the floor, and shoves what it passes through.
            Doll.Grab.ServerDropHeld();
            yield return null;
            yield return null;
            Assert.IsFalse(hud.IsShown, "put down, nothing on the screen");
            DMWeapon needle = Needle;
            Assert.IsInstanceOf<CapsuleCollider>(needle.GetComponentInChildren<Collider>(), "round");
            // Away from the slingshot, which lies right in front now.
            Doll.OwnerTeleport(Hall.TransformPoint(new Vector3(0f, 0.05f, 1f)), Hall.eulerAngles.y);
            yield return null;
            Assert.IsTrue(DMFightCheck.Take(Doll, needle));
            DMValuable box = DMValuable.All.First(v => v != vase && !(v is DMHandTool) && v.MassKg < 4f && v.MaxCracks > 1 && !v.IsSturdy);
            yield return Before(box, 1.3f);
            stood = box.transform.position;
            Doll.OwnerSetPitch(Mathf.Asin(Mathf.Clamp((Doll.EyePosition.y - stood.y) / 1.5f, -1f, 1f)) * Mathf.Rad2Deg);
            yield return null;
            Doll.Grab.ServerUseTool(Doll.transform.forward);
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(box == null || Vector3.Distance(stood, box.transform.position) > 0.15f, "swept aside");
        }

        /// <summary>The help for a stick: slower over a monster and toward it, nothing beside it, and off when the player says so.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator AStickIsHelpedALittleOverAMonster()
        {
            yield return StartDream();
            DMMonster monster = DMMonster.All[0];
            foreach (DMMonster other in DMMonster.All)
            {
                other.transform.position += Vector3.down * 50f;
            }
            Doll.OwnerTeleport(Hall.TransformPoint(new Vector3(0f, 0.05f, -2f)), Hall.eulerAngles.y);
            Doll.OwnerSetPitch(0f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(DMFightCheck.Take(Doll, Slingshot));
            yield return new WaitForSeconds(0.1f);
            // A little to the right of the middle, so the help leans right.
            monster.ServerPlace(Hall.TransformPoint(new Vector3(0.2f, 0f, 1.5f)), Hall.eulerAngles.y);
            Physics.SyncTransforms();
            var push = new Vector2(1f, 0f);
            const float frame = 1f / 60f;
            DMPadSettings pad = DMPadSettings.Current;
            Vector2 helped = DMAimHelp.Help(Doll, push, frame);
            Assert.Less(helped.x, push.x, "slower");
            Assert.Greater(helped.x, push.x * pad.slowdown, "and toward it");
            Assert.AreEqual(Vector2.zero, DMAimHelp.Help(Doll, Vector2.zero, frame), "never by itself");
            DMSettings.Current.aimHelp = false;
            Assert.AreEqual(push, DMAimHelp.Help(Doll, push, frame));
            DMSettings.Current.aimHelp = true;
            monster.ServerPlace(Hall.TransformPoint(new Vector3(3f, 0f, 0f)), Hall.eulerAngles.y);
            Assert.AreEqual(push, DMAimHelp.Help(Doll, push, frame), "nothing there");
        }

        /// <summary>The gamepad shakes for a break nearby and for being caught, and for nothing when the player says so.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator TheGamepadShakesForABreakNearbyAndWhenCaught()
        {
            yield return StartDream();
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.transform.position += Vector3.down * 50f;
            }
            var pad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
            DMPadSettings feel = DMPadSettings.Current;
            float most = 0f;
            IEnumerator Feel(float seconds)
            {
                most = 0f;
                for (float until = Time.unscaledTime + seconds; Time.unscaledTime < until;)
                {
                    most = Mathf.Max(most, DMPadRumble.Strength);
                    yield return null;
                }
            }
            IEnumerator Break(float away)
            {
                DMValuable cup = DMValuable.All.First(v => v.CanExtract && !(v is DMHandTool) && !v.IsSturdy && v.GetComponent<DMBreakable>() != null);
                DMBreakable breakable = cup.GetComponent<DMBreakable>();
                cup.Body.isKinematic = true;
                cup.transform.position = Doll.transform.position + Vector3.up * away;
                for (int i = cup.MaxCracks; i > 0 && breakable != null; i--)
                {
                    breakable.ServerCrack(20f);
                }
                yield return Feel(0.6f);
            }
            try
            {
                pad.MakeCurrent();
                DMLastInput.Use(true);
                yield return Break(1f);
                Assert.Greater(most, 0f, "a break nearby");
                Assert.LessOrEqual(most, feel.broke.high);
                Assert.AreEqual(0f, DMPadRumble.Strength, "and it stops");
                yield return Break(feel.brokeRange + 2f);
                Assert.AreEqual(0f, most, "too far away");
                DMSettings.Current.padRumble = false;
                yield return Break(1f);
                Assert.AreEqual(0f, most, "turned off");
                DMSettings.Current.padRumble = true;
                DMLastInput.Use(false);
                yield return Break(1f);
                Assert.AreEqual(0f, most, "played with the keyboard");
                DMLastInput.Use(true);
                Doll.Down();
                yield return Feel(0.8f);
                Assert.Greater(most, feel.broke.high, "caught is the strongest");
                Assert.AreEqual(0f, DMPadRumble.Strength, "and it stops");
            }
            finally
            {
                DMLastInput.Use(false);
                UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);
            }
        }

        /// <summary>How far a shot from the eye gets before it has dropped a metre.</summary>
        static float Flight(DMRangedWeaponData data, float power) => data.SpeedAt(power) * Mathf.Sqrt(2f / (9.81f * data.drop));

        /// <summary>The thing on the floor of the hall, this far in front of the doll.</summary>
        static IEnumerator Before(DMValuable item, float distance)
        {
            Doll.OwnerTeleport(Hall.TransformPoint(new Vector3(0f, 0.05f, -1.5f)), Hall.eulerAngles.y);
            Doll.OwnerSetPitch(0f);
            DMExtractionZone.Instance.enabled = false;
            item.transform.SetPositionAndRotation(Hall.TransformPoint(new Vector3(0f, item.Size.y * 0.5f + 0.02f, -1.5f + distance)), Hall.rotation);
            item.Body.position = item.transform.position;
            item.Body.linearVelocity = Vector3.zero;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.7f);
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
