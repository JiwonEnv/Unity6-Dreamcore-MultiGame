#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DreamMovers.Tests
{
    /// <summary>What is written down about a dream: the titles at its end and the monster notebook.</summary>
    public class DMDreamNotesTests
    {
        static List<DMMonsterPage> Pages => DMMonsterPages.Current.pages;
        static DMWorkshop Workshop => DMWorkshop.Instance;

        string settingsPath;
        readonly List<DMTitle> made = new List<DMTitle>();

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_notes_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
            DMCosmeticExchange.Luck = 0f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.Shutdown();
                Object.Destroy(NetworkManager.Singleton.gameObject);
                yield return null;
                Scene played = SceneManager.GetActiveScene();
                SceneManager.SetActiveScene(SceneManager.CreateScene($"After {played.name}"));
                yield return SceneManager.UnloadSceneAsync(played);
            }
            made.ForEach(Object.Destroy);
            made.Clear();
            DMDeeds.Clear();
            foreach (string file in new[] { settingsPath, DMWorkshopSaveFile.FilePath, DMCollection.FilePath, DMSafeFile.PreviousOf(DMCollection.FilePath), DMMonsterBook.FilePath, DMSafeFile.PreviousOf(DMMonsterBook.FilePath) })
            {
                File.Delete(file);
            }
            DMCosmeticExchange.Luck = 1f;
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup, until, $"timed out: {what}");
                yield return null;
            }
        }

        // ---- Titles by themselves ----

        DMTitle Title(DMDeed deed, int least = 1)
        {
            var title = ScriptableObject.CreateInstance<DMTitle>();
            title.deed = deed;
            title.least = least;
            made.Add(title);
            return title;
        }

        static string Pick(DMTitle[] titles, int people, params (ulong who, DMDeed deed, int amount)[] done) =>
            string.Join(" ", DMTitlePicker.Pick(Enumerable.Range(0, people).Select(i => (ulong)i).ToList(), titles,
                (who, deed) => done.Where(d => d.who == who && d.deed == deed).Sum(d => d.amount)).Select(a => $"{a.ClientId}:{a.Title}x{a.Amount}"));

        [Test]
        public void EveryoneGetsOneTitleForWhatTheyDidMost()
        {
            DMTitle[] titles = { Title(DMDeed.Broke), Title(DMDeed.Hit, 3), Title(DMDeed.None), Title(DMDeed.Walked), Title(DMDeed.None) };
            Assert.AreEqual("0:0x2 1:3x9 2:2x0", Pick(titles, 3, (0, DMDeed.Broke, 2), (1, DMDeed.Broke, 1), (1, DMDeed.Walked, 9), (2, DMDeed.Walked, 5)), "the most, and the first spare one");
            Assert.AreEqual("0:0x4 1:2x0", Pick(titles, 2, (0, DMDeed.Broke, 4), (0, DMDeed.Walked, 9), (1, DMDeed.Walked, 5)), "a second best is not the best");
            Assert.AreEqual("0:0x1 1:3x7", Pick(titles, 2, (0, DMDeed.Broke, 1), (0, DMDeed.Walked, 7), (1, DMDeed.Walked, 7)), "of two equals the one without a title");
            Assert.AreEqual("0:2x0", Pick(titles, 1, (0, DMDeed.Hit, 2)), "too few blows");
            Assert.AreEqual("0:2x0 1:4x0 2:2x0", Pick(titles, 3), "nobody did anything: spare ones, around again");
        }

        [Test]
        public void TheListNeverRunsOutOfTitles()
        {
            var set = AssetDatabase.LoadAssetAtPath<DMTitleSet>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:DMTitleSet").Single()));
            Assert.GreaterOrEqual(set.titles.Count(t => t.deed == DMDeed.None), DMSession.MaxRoomSize, "four quiet people, four titles");
            foreach (DMDeed deed in System.Enum.GetValues(typeof(DMDeed)))
            {
                Assert.IsTrue(set.titles.Any(t => t.deed == deed), $"nobody is named for {deed}, which is counted");
            }
            Assert.AreEqual(set.titles.Count, set.titles.Select(t => t.displayName).Distinct().Count());
            DMTitle walked = set.titles.First(t => t.deed == DMDeed.Walked);
            StringAssert.Contains("1,234", walked.Note(1234));
        }

        // ---- The notebook by itself ----

        [Test]
        public void TheNotebookRemembers()
        {
            Assert.AreEqual(0, DMMonsterBook.MetCount);
            DMMonsterBook.Meet(Pages[0]);
            DMMonsterBook.Meet(Pages[0]);
            Assert.AreEqual((1, 1), (DMMonsterBook.MetCount, DMMonsterBook.FreshCount));
            Assert.AreEqual(Pages[0], DMMonsterBook.LatestMet);
            DMMonsterBook.CaughtBy(Pages[1], DMCaughtWhy.HeardSteps);
            DMMonsterBook.CaughtBy(Pages[1], DMCaughtWhy.HeardSteps);
            DMMonsterBook.CaughtBy(Pages[1], DMCaughtWhy.TooClose);
            DMMonsterBook.DroveOff(Pages[1]);
            DMMonsterBook.MarkSeen(Pages[0]);
            DMMonsterBook.Meet(null);

            string path = settingsPath;
            DMSettings.PathOverride = path + ".other.json";
            Assert.AreEqual(0, DMMonsterBook.MetCount, "everyone has their own");
            DMSettings.PathOverride = path;
            DMMonsterRecord record = DMMonsterBook.Of(Pages[1]);
            Assert.AreEqual((3, 1, true), (record.caught, record.drivenOff, record.fresh));
            CollectionAssert.AreEqual(new[] { DMCaughtWhy.HeardSteps, DMCaughtWhy.TooClose }, record.reasons, "each reason once");
            Assert.IsFalse(DMMonsterBook.Of(Pages[0]).fresh);
        }

        [Test]
        public void MonstersFindTheirPage()
        {
            foreach (DMMonsterPage page in Pages)
            {
                Assert.AreEqual(page, DMMonsterPages.Current.Of(page.monster));
                Assert.AreEqual(page, DMMonsterPages.Current.Called(page.monster.DisplayName));
            }
        }

        // ---- In a run ----

        static bool InWorkshop() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null
            && Workshop != null && Workshop.IsOpen;

        [UnityTest, Timeout(180000)]
        public IEnumerator ADreamIsWrittenDown()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/Workshop.unity", LoadSceneMode.Single);
            yield return null;
            NetworkManager.Singleton.StartHost();
            yield return Until(InWorkshop, 40f, "the workshop");

            // Nothing met: a shadow without a name.
            var stand = Object.FindAnyObjectByType<DMMonsterStand>();
            stand.Interactable.Use();
            Assert.IsTrue(stand.IsOpen && DMStationScreens.IsAnyOpen);
            VisualElement screen = stand.GetComponent<UIDocument>().rootVisualElement;
            Assert.AreEqual("???", screen.Q<Label>("book-name").text);
            Assert.AreEqual(Pages.Count, screen.Query("tile-photo", "tile-photo--missing").ToList().Count);
            Assert.AreEqual(0, screen.Q<ScrollView>("book-text").childCount, "nothing is given away");
            DMStationScreens.Instance.Close();
            Assert.IsFalse(stand.IsOpen);

            Workshop.DebugBook.Save.offers[0] = new DMSavedOffer { quest = "DMQuest_QuietManor", seed = 535117761 };
            Workshop.DebugCommit();
            yield return null;
            Assert.IsTrue(Workshop.Depart(0));
            yield return Until(() => DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null, 60f, "the dream starts");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            DMDoll doll = DMDoll.Local;
            ulong me = doll.OwnerClientId;
            DMButler butler = DMMonster.All.OfType<DMButler>().First();
            DMMonsterPage page = DMMonsterPages.Current.Of(butler);
            // Out of the start room's door, looking away from it. (Not into the room: that is a safe one.)
            Vector3 start = doll.transform.position;
            float outward = doll.transform.eulerAngles.y;
            doll.OwnerTeleport(start, outward + 180f);
            // The door is somewhere to the side.
            Vector3 beyond = Enumerable.Range(-12, 25).OrderBy(Mathf.Abs).Select(i => start + Quaternion.Euler(0f, outward, 0f) * new Vector3(i * 0.2f, 0f, 3.5f))
                .First(spot => !DMPhysics.StaticLinecast(start + Vector3.up * 0.9f, spot + Vector3.up * butler.Height * 0.7f, doll.transform, butler.transform));
            butler.ServerPlace(beyond, 0f);
            yield return new WaitForSeconds(1.5f);
            Assert.IsNull(DMMonsterBook.Of(page), "behind the back it is not met");
            doll.OwnerTeleport(start, outward);
            yield return Until(() => DMMonsterBook.Of(page) != null, 4f, "met in front of the eyes");
            Assert.AreEqual(page, DMMonsterBook.LatestMet);

            // Held and broken: that was them. Broken by itself in a corner: nobody.
            DMValuable[] antiques = DMValuable.All.Where(v => v.ShowsPrice && v.GetComponent<DMBreakable>() is { IsSturdy: false } && !v.IsScared).Take(2).ToArray();
            DMValuable held = antiques[0];
            held.ServerPlace(doll.EyePosition + doll.ViewRotation * Vector3.forward, Quaternion.identity);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(doll.Grab.ServerGrab(held, held.transform.position));
            yield return null;
            Break(antiques[1]);
            Assert.AreEqual(0, DMDeeds.Of(me, DMDeed.Broke), "not their doing");
            Break(held);
            Assert.AreEqual(1, DMDeeds.Of(me, DMDeed.Broke));

            // Caught with it: written down with the reason, and named at the end for what they broke.
            DMGameMode.Instance.SoloGetUp.Left = 0;
            doll.Down(new DMCaughtCause(butler, doll));
            Assert.AreEqual(1, DMDeeds.Of(me, DMDeed.Caught));
            yield return Until(() => DMResultView.IsShowing, 10f, "the result");
            var titles = DMGameState.Instance.GetComponent<DMTitles>();
            Assert.IsTrue(titles.TryGet(me, out DMTitle title, out int amount));
            Assert.AreEqual((DMDeed.Broke, 1), (title.deed, amount));
            yield return null;
            Label honor = Object.FindAnyObjectByType<DMResultView>().GetComponent<UIDocument>().rootVisualElement.Q<Label>(className: "result-honor");
            Assert.AreEqual(title.displayName, honor.text);
            yield return Until(() => DMMonsterBook.Of(page).caught == 1, 3f, "the catch is written down");

            // Home again: its page is open to read.
            yield return Until(() => InWorkshop(), 40f, "back in the workshop");
            stand = Object.FindAnyObjectByType<DMMonsterStand>();
            StringAssert.Contains("새로", stand.Prompt);
            stand.Interactable.Use();
            screen = stand.GetComponent<UIDocument>().rootVisualElement;
            Assert.AreEqual(butler.DisplayName, screen.Q<Label>("book-name").text);
            Assert.AreEqual(1, screen.Query(className: "book-line--mine").ToList().Count, "why they were caught");
            Assert.IsFalse(DMMonsterBook.Of(page).fresh, "it has been read");
            DMStationScreens.Instance.Close();
        }

        static void Break(DMValuable antique)
        {
            var breakable = antique.GetComponent<DMBreakable>();
            for (int i = breakable.Padding + breakable.MaxCracks; i > 0 && antique.IsSpawned; i--)
            {
                breakable.ServerCrack(20f);
            }
        }
    }
}
#endif
