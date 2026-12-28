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
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>Frightened antiques: calmed with the lullaby box, or broken too early, in a real dream with one player.</summary>
    public class DMPurifyTests
    {
        const int Seed = 535117761;
        const string ScenePath = "Assets/_DreamMovers/Scenes/ProcGen.unity";

        static NetworkManager Net => NetworkManager.Singleton;
        static DMGameState State => DMGameState.Instance;
        static DMDoll Doll => DMDoll.Local;
        static Transform Hall => DMGameMode.Instance.Generator.transform;
        static DMPurifier Box => DMValuable.All.OfType<DMPurifier>().First();

        string settingsPath;

        [SetUp]
        public void SetUp()
        {
            settingsPath = System.IO.Path.Combine(Application.temporaryCachePath, $"settings_purify_{System.Guid.NewGuid():N}.json");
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
            Scene empty = SceneManager.CreateScene($"DMPurify Empty {System.Guid.NewGuid():N}");
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; --i)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene != empty && scene.isLoaded)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
            }
            Assert.AreEqual(0, DMFear.Scared.Count, "nothing is left on the list");
            DMSettings.PathOverride = null;
            DMSettings.Reload();
            System.IO.File.Delete(settingsPath);
        }

        static FieldInfo Field(System.Type type, string name) =>
            type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic) ?? (type.BaseType != null ? Field(type.BaseType, name) : null);

        /// <summary>A dream that asks for this many frightened antiques, and for clean floors if so.</summary>
        static IEnumerator StartDream(int things, bool clean)
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            PLGGenerator generator = DMGameMode.Instance.Generator;
            Field(typeof(PLGGenerator), "seed").SetValue(generator, Seed);
            Field(typeof(PLGGenerator), "newSeedEachRun").SetValue(generator, false);
            object tasks = Field(typeof(DMGameMode), "objectiveSet").GetValue(DMGameMode.Instance);
            object purify = Field(typeof(DMObjectiveSet), "purify").GetValue(tasks);
            Field(typeof(DMObjective), "weight").SetValue(purify, 1);
            Field(typeof(DMObjective), "always").SetValue(purify, true);
            Field(typeof(DMPurifyObjective), "things").SetValue(purify, new Vector2Int(things, things));
            object cleaning = Field(typeof(DMObjectiveSet), "clean").GetValue(tasks);
            Field(typeof(DMObjective), "weight").SetValue(cleaning, clean ? 1 : 0);
            Field(typeof(DMObjective), "always").SetValue(cleaning, clean);
            Assert.IsTrue(Net.StartHost(), "host started");
            yield return Until(() => State != null && State.RoundState == DMRoundState.Playing && Doll != null, 40f, "the dream starts");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            DMGameMode.Instance.IgnoreAllDown = true;
            Doll.ScriptedInput = new DMDollInput();
        }

        static DMObjectiveProgress Line(DMObjectiveKind kind)
        {
            Assert.IsTrue(State.TryGetObjective(kind, out DMObjectiveProgress line), $"the list has {kind}");
            return line;
        }

        static IEnumerator Press(DMDollInput input)
        {
            Doll.ScriptedInput = input;
            yield return null;
            Doll.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(0.15f);
        }

        /// <summary>In the hall, one step ahead at eye height, so it stays where it is.</summary>
        static IEnumerator StandBefore(DMValuable item)
        {
            Doll.OwnerTeleport(Hall.TransformPoint(new Vector3(0f, 0.05f, 0f)), Hall.eulerAngles.y);
            Doll.OwnerSetPitch(0f);
            yield return new WaitForSeconds(0.3f);
            item.Body.isKinematic = true;
            item.ServerPlace(Doll.EyePosition + Hall.forward * 1.5f, Quaternion.identity);
            yield return null;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator TheLullabyCalmsWhatIsFrightened()
        {
            yield return StartDream(2, false);
            Assert.AreEqual(2, DMFear.Scared.Count);
            Assert.AreEqual("겁먹은 물건 정화 0 / 2", Line(DMObjectiveKind.Purify).Label.ToString());
            yield return new WaitForSeconds(1f);
            Vector3 lies = Hall.InverseTransformPoint(Box.transform.position);
            Assert.That(lies.y, Is.InRange(-0.05f, 0.5f), $"the box lies on the floor ({lies})");
            Assert.Less(new Vector2(lies.x + 2.6f, lies.z + 1.5f).magnitude, 1.5f, $"beside the starts ({lies})");

            // Frightened, it is good for nothing else.
            DMFear fear = DMFear.Scared[0];
            DMValuable item = fear.Item;
            Assert.IsTrue(State.Wants(item));
            StringAssert.StartsWith("겁먹은 ", item.Title);
            Assert.IsFalse(item.CanExtract);
            Assert.IsFalse(Doll.Pocket.Settings.Fits(item));
            Assert.IsFalse(item.IsSturdy, "it can break");

            yield return StandBefore(item);
            Box.ServerPlace(Doll.EyePosition + Hall.forward * 0.7f, Hall.rotation);
            yield return Press(new DMDollInput { GrabPressed = true });
            yield return Press(new DMDollInput { GrabReleased = true });
            Assert.AreSame(Box, Doll.Grab.HeldTool, "taken like any tool");
            int heard = 0;
            void Listen(Vector3 at, float radius, GameObject source, DMNoiseKind kind) => heard += kind == DMNoiseKind.Lullaby ? 1 : 0;
            DMNoise.Heard += Listen;
            try
            {
                yield return new WaitForSeconds(0.5f);
                Assert.AreEqual(0f, fear.Calm, "nothing happens by itself");

                // The button down: it grows calmer. Let go: that stays for a moment and slips away.
                yield return Press(new DMDollInput { GrabPressed = true });
                yield return new WaitForSeconds(2.5f);
                float calm = fear.Calm;
                Assert.That(calm, Is.InRange(0.2f, 0.5f));
                Assert.That(heard, Is.InRange(1, 3), "monsters can hear it");
                Assert.AreEqual(calm, Box.HudState.Charge, 0.05f, "on the ring");
                GameObject notes = GameObject.Find("Calming Notes");
                Assert.IsNotNull(notes, "light flies into it");
                Assert.Less(notes.transform.Cast<Transform>().Min(note => Vector3.Distance(note.position, item.transform.position)), 0.6f, "all the way");
                yield return Press(new DMDollInput { GrabReleased = true });
                yield return new WaitForSeconds(1f);
                Assert.GreaterOrEqual(fear.Calm, calm, "not at once");
                Assert.IsFalse(notes.activeSelf, "no music, no light");
                yield return new WaitForSeconds(3f);
                Assert.Less(fear.Calm, calm);
                Assert.Greater(fear.Calm, 0f);

                // Looking away, the music plays for nobody.
                Doll.OwnerTeleport(Doll.transform.position, Hall.eulerAngles.y + 180f);
                yield return Press(new DMDollInput { GrabPressed = true });
                calm = fear.Calm;
                yield return new WaitForSeconds(1f);
                Assert.LessOrEqual(fear.Calm, calm);
                Assert.IsNotNull(Box.HudState.Blocked, "the screen says why");
                Doll.OwnerTeleport(Doll.transform.position, Hall.eulerAngles.y);
                yield return Until(() => !fear.IsScared, 12f, "calm at last");
                yield return Press(new DMDollInput { GrabReleased = true });
            }
            finally
            {
                DMNoise.Heard -= Listen;
            }
            Assert.AreEqual("겁먹은 물건 정화 1 / 2", Line(DMObjectiveKind.Purify).Label.ToString());
            Assert.AreEqual(1, DMFear.Scared.Count);
            Assert.IsTrue(item.CanExtract, "an antique like any other now");
            Assert.AreEqual(item.DisplayName, item.Title);
            Assert.IsFalse(State.Wants(item));

            // Two at it are faster than one, but not twice as fast.
            DMFear second = DMFear.Scared[0];
            second.ServerSoothe(0.1f);
            second.ServerSoothe(0.1f);
            Assert.AreEqual(0.16f, second.Calm, 0.011f);
            yield return null;
            second.ServerSoothe(1f);
            yield return null;
            yield return null;
            Assert.IsTrue(Line(DMObjectiveKind.Purify).IsComplete);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator FearBurstsWhenItBreaks()
        {
            yield return StartDream(1, true);
            DMStainField field = DMStainField.Instance;
            int stains = field.Count;
            int toClean = Line(DMObjectiveKind.Clean).Target;
            DMFear fear = DMFear.Scared[0];
            DMValuable item = fear.Item;
            string name = item.DisplayName;
            DMMonster monster = DMMonster.All.First();
            yield return new WaitForSeconds(1.2f);
            item.Body.isKinematic = true;
            // Away from the safe hall, near the monster.
            Vector3 at = monster.transform.position + monster.transform.forward * 3f + Vector3.up * 0.8f;
            item.ServerPlace(at, Quaternion.identity);
            monster.ThinkPaused = false;
            var breakable = item.GetComponent<DMBreakable>();
            for (int i = breakable.MaxCracks; i > 0; i--)
            {
                Assert.IsTrue(item.IsSpawned);
                breakable.ServerCrack(9f);
            }
            Assert.AreEqual(0, DMFear.Scared.Count);
            Assert.That(field.Count - stains, Is.InRange(1, 6), "stains around it");
            for (int i = stains; i < field.Count; i++)
            {
                Assert.Less(Vector3.Distance(field[i].Position, at), 4f);
            }
            Assert.AreNotEqual(DMMonsterState.Idle, monster.State, "it comes to look");
            monster.ThinkPaused = true;
            yield return null;
            yield return null;
            Assert.GreaterOrEqual(Line(DMObjectiveKind.Clean).Target, toClean, "more to clean");
            DMObjectiveProgress line = Line(DMObjectiveKind.Purify);
            Assert.AreEqual("겁먹은 물건 정화 0 / 1", line.Label.ToString(), "still to be done");

            yield return new WaitForSeconds(3f);
            Assert.AreEqual(0, DMFear.Scared.Count, "not yet");
            yield return Until(() => DMFear.Scared.Count == 1, 10f, "it turns up again");
            DMFear again = DMFear.Scared[0];
            Assert.AreEqual(name, again.Item.DisplayName);
            Assert.Greater(Vector3.Distance(again.transform.position, at), 5f, "somewhere else");
            Assert.AreEqual(0f, again.Calm);
            again.ServerSoothe(1f);
            yield return null;
            yield return null;
            Assert.IsTrue(Line(DMObjectiveKind.Purify).IsComplete);
        }
    }
}
#endif
