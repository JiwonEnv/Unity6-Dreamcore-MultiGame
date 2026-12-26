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
    /// <summary>Monsters catch on to a trick used too often, tell everyone, act on it, and forget it with the dream.</summary>
    public class DMLearningTests
    {
        const int Seed = 535117761;

        static DMGameState State => DMGameState.Instance;
        static DMDoll Doll => DMDoll.Local;
        static DMButler Butler => DMMonster.All.OfType<DMButler>().First();
        static DMBellHorse Horse => DMMonster.All.OfType<DMBellHorse>().First();
        static DMLearningSettings Settings => DMLearning.Instance.Settings;

        /// <summary>The asset's own rests, put back afterwards: a test does not wait them out.</summary>
        float[] rests;
        DMLearningSettings changed;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int i = 0; changed != null && i < rests.Length; i++)
            {
                changed.lessons[i].restSeconds = rests[i];
            }
            changed = null;
            yield return LeaveRoom();
        }

        IEnumerator StartDream()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/ProcGen.unity", LoadSceneMode.Single);
            yield return null;
            PLGGenerator generator = DMGameMode.Instance.Generator;
            typeof(PLGGenerator).GetField("seed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, Seed);
            typeof(PLGGenerator).GetField("newSeedEachRun", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, false);
            Assert.IsTrue(NetworkManager.Singleton.StartHost(), "host started");
            yield return Until(() => State != null && State.RoundState == DMRoundState.Playing && Doll != null, 40f, "the dream starts");
            DMGameMode.Instance.IgnoreAllDown = true;
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            changed = Settings;
            rests = changed.lessons.Select(l => l.restSeconds).ToArray();
        }

        void NoRests()
        {
            foreach (DMLesson lesson in changed.lessons)
            {
                lesson.restSeconds = 0f;
            }
        }

        static int TimesFor(DMTrick trick, int level) => Settings.Of(trick).steps[level - 1].times;

        static void Learn(DMTrick trick, int level, Vector3 where)
        {
            for (int i = 0; DMLearning.Level(trick) < level && i < TimesFor(trick, level); i++)
            {
                DMLearning.Saw(trick, where);
            }
            Assert.AreEqual(level, DMLearning.Level(trick), $"{trick} learned");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator CountsAndForgets()
        {
            yield return StartDream();
            Vector3 here = Doll.transform.position;
            foreach (DMLesson lesson in Settings.lessons)
            {
                Assert.AreEqual(0, DMLearning.Level(lesson.trick), $"{lesson.trick} at first");
                Assert.AreEqual(7f, DMLearning.Amount(lesson.trick, 7f), "nothing changes before it is learned");
            }

            // One hiding counts once, however often it is reported.
            DMLesson hiding = Settings.Of(DMTrick.Hiding);
            for (int i = 0; i < hiding.steps[0].times * 2; i++)
            {
                DMLearning.Saw(DMTrick.Hiding, here);
            }
            Assert.AreEqual(0, DMLearning.Level(DMTrick.Hiding), "the same time is not counted twice");

            NoRests();
            foreach (DMLesson lesson in Settings.lessons)
            {
                for (int level = 1; level <= lesson.steps.Count; level++)
                {
                    Learn(lesson.trick, level, here);
                    Assert.AreEqual(lesson.steps[level - 1].amount, DMLearning.Amount(lesson.trick, -1f));
                }
            }

            // Places far apart are not the same place.
            State.StartRound();
            Assert.IsTrue(Settings.lessons.All(l => DMLearning.Level(l.trick) == 0), "a new dream knows nothing");
            float far = Settings.Of(DMTrick.Losing).samePlace * 2f;
            for (int i = 0; i < 6; i++)
            {
                DMLearning.Saw(DMTrick.Losing, here + Vector3.right * far * i);
            }
            Assert.AreEqual(0, DMLearning.Level(DMTrick.Losing), "six different places");
            Learn(DMTrick.Losing, 1, here + Vector3.right * far * 2f);
            Assert.IsTrue(DMLearning.TryGetFavorite(DMTrick.Losing, out Vector3 favorite) && (favorite - here - Vector3.right * far * 2f).magnitude < 0.1f, "where it was repeated");

            Settings.enabled = false;
            State.StartRound();
            DMLearning.Saw(DMTrick.Striking, here);
            DMLearning.Saw(DMTrick.Striking, here);
            Settings.enabled = true;
            Assert.AreEqual(0, DMLearning.Level(DMTrick.Striking), "switched off");
        }

        /// <summary>Left alone, a trick slips their minds a level at a time; what they wear for it comes and goes with it.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator ForgetsWhatIsLeftAlone()
        {
            yield return StartDream();
            NoRests();
            float before = Settings.forgetSeconds;
            Vector3 here = Doll.transform.position;
            DMShowWhenLearned[] worn = DMMonster.All.SelectMany(m => m.GetComponentsInChildren<DMShowWhenLearned>()).ToArray();
            Assert.IsTrue(Settings.lessons.All(l => worn.Any(w => w.Trick == l.trick)), "something to see for every trick");
            Assert.IsFalse(worn.Any(w => w.IsShown), "nothing at first");
            try
            {
                Learn(DMTrick.Hiding, 2, here);
                Learn(DMTrick.Losing, 1, here);
                yield return null;
                yield return null;
                Assert.IsTrue(worn.All(w => w.IsShown == (DMLearning.Level(w.Trick) > 0)), "worn once known");
                var list = new UnityEngine.UIElements.VisualElement();
                foreach (string name in new[] { "learned", "learned-lines" })
                {
                    list.Add(new UnityEngine.UIElements.VisualElement { name = name });
                }
                list.Add(new UnityEngine.UIElements.Label { name = "learned-note" });
                var learned = new DMLearnedList(list);
                learned.Refresh();
                Assert.AreEqual(2, UnityEngine.UIElements.UQueryExtensions.Q(list, "learned-lines").childCount, "to read again on the pause screen");
                Settings.showsOnBody = false;
                yield return null;
                yield return null;
                Assert.IsFalse(worn.Any(w => w.IsShown), "or not, as the asset says");
                Settings.showsOnBody = true;
                yield return new WaitForSeconds(1.2f);
                Assert.AreEqual(2, DMLearning.Level(DMTrick.Hiding), "not so soon");
                Settings.forgetSeconds = 2f;
                yield return Until(() => DMLearning.Level(DMTrick.Hiding) == 1, 5f, "one level less");
                yield return Until(() => DMLearning.Level(DMTrick.Hiding) == 0 && DMLearning.Level(DMTrick.Losing) == 0, 6f, "all gone");
                yield return null;
                yield return null;
                Assert.IsFalse(worn.Any(w => w.IsShown), "taken off");
                DMLearning.Saw(DMTrick.Hiding, here);
                Assert.AreEqual(1, DMLearning.Level(DMTrick.Hiding), "used again, soon known again");
            }
            finally
            {
                Settings.forgetSeconds = before;
                Settings.showsOnBody = true;
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator LooksIntoTheFavoriteWardrobe()
        {
            yield return StartDream();
            NoRests();
            DMHidingSpot spot = DMHidingSpot.All.First();
            Vector3 front = spot.transform.TransformPoint(new Vector3(0f, 0f, spot.Size.z * 0.5f + 2.5f));

            // Not knowing about wardrobes it searches and goes, and the doll inside is safe.
            Assert.IsTrue(spot.TryEnter(Doll), "climbs in");
            Assert.AreEqual(0, DMLearning.Level(DMTrick.Hiding), "nobody was after it");
            Butler.ServerPlace(front, spot.transform.eulerAngles.y + 180f);
            Butler.ThinkPaused = false;
            Butler.ServerSearchFrom(Butler.transform.position, Vector3.zero);
            yield return Until(() => Butler.State != DMMonsterState.Search, 40f, "the search ends");
            Assert.IsTrue(Doll.IsHiding, "still safe");

            Learn(DMTrick.Hiding, 1, spot.transform.position);
            Butler.ServerPlace(front, spot.transform.eulerAngles.y + 180f);
            Butler.ServerSearchFrom(Butler.transform.position, Vector3.zero);
            yield return Until(() => Butler.IsInspecting, 40f, "it goes to look into the wardrobe");
            yield return Until(() => !Doll.IsHiding, 15f, "the doors open");
            Assert.AreEqual(DMMonsterState.Chase, Butler.State);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator TricksWorkLess()
        {
            yield return StartDream();
            NoRests();

            // Keeping low helps less, but never makes it worse than standing.
            var exposure = Doll.GetComponent<DMDollExposure>();
            float standing = exposure.SpotScale;
            Doll.OwnerSetCrouched(true);
            yield return Until(() => Doll.IsCrouched, 3f, "crouches");
            yield return new WaitForSeconds(0.3f);
            float low = exposure.SpotScale;
            Learn(DMTrick.Sneaking, 1, Doll.transform.position);
            Assert.Greater(exposure.SpotScale, low);
            Learn(DMTrick.Sneaking, 2, Doll.transform.position);
            Assert.LessOrEqual(exposure.SpotScale, standing + 0.001f);
            Doll.OwnerSetCrouched(false);

            // The horse runs after one decoy; knowing them, the next only turns its head.
            Horse.ServerPark();
            Horse.ThinkPaused = false;
            Vector3 decoy = Horse.transform.position + Horse.transform.forward * 4f;
            DMNoise.Report(decoy, 40f, null, DMNoiseKind.Decoy);
            Assert.AreEqual(DMMonsterState.Charge, Horse.State, "the first one fools it");
            Horse.ServerPark();
            Learn(DMTrick.Decoy, 1, decoy);
            yield return new WaitForSeconds(0.2f);
            DMNoise.Report(decoy, 40f, null, DMNoiseKind.Decoy);
            Assert.AreEqual(DMMonsterState.Charge, Horse.State, "one now and then still does");
            Horse.ServerPark();
            yield return new WaitForSeconds(0.2f);
            DMNoise.Report(decoy, 40f, null, DMNoiseKind.Decoy);
            Assert.AreEqual(DMMonsterState.Alert, Horse.State, "the next only turns its head");
            DMNoise.Report(decoy, 40f, null, DMNoiseKind.Bump);
            Assert.AreEqual(DMMonsterState.Charge, Horse.State, "any other sound still sends it");
        }
    }
}
#endif
