#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>Bringing friends back: who is the last one up, and the marks that lead to a cotton ball and to the music box.</summary>
    public class DMRescueTests
    {
        const ulong Friend = 77;

        string settingsPath;

        static DMDoll Doll => DMDoll.Local;
        static DMRescueMarks Marks => DMRescueMarks.Instance;
        static DMRescueSettings Settings => DMGameState.Instance.Settings.rescue;

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_rescue_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DMLastStanding.Forced = false;
            yield return LeaveRoom();
            File.Delete(settingsPath);
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        [Test]
        public void LastOnlyWhenEveryFriendIsCaught()
        {
            var room = new List<ulong> { 0, 1, 2 };
            bool Last(ulong me, params ulong[] caught) => DMLastStanding.IsLast(me, room, id => System.Array.IndexOf(caught, id) >= 0);
            Assert.IsFalse(Last(0));
            Assert.IsFalse(Last(0, 1));
            Assert.IsTrue(Last(0, 1, 2));
            Assert.IsTrue(Last(2, 0, 1));
            Assert.IsFalse(Last(1, 1, 2), "caught oneself");
            Assert.IsFalse(Last(0, 0, 1, 2), "everyone");
            Assert.IsFalse(DMLastStanding.IsLast(0, new List<ulong> { 0 }, _ => false), "alone from the start");
        }

        [Test]
        public void TheMusicBoxIsShownWhenItIsNeeded()
        {
            var settings = ScriptableObject.CreateInstance<DMRescueSettings>();
            var guide = new DMMusicBoxGuide();
            string Note(bool friend = false, bool item = false, bool knows = false, bool open = false, float now = 0f) => guide.Note(friend, item, knows, open, now, settings);
            Assert.IsNull(Note());
            Assert.AreEqual(string.Empty, Note(friend: true));
            Assert.AreEqual("납품하는 곳", Note(item: true));
            Assert.IsNull(Note(item: true, knows: true), "only until the first delivery");
            Assert.AreEqual("나가는 곳", Note(open: true, now: 100f));
            Assert.AreEqual("나가는 곳", Note(open: true, now: 100f + settings.wayOutSeconds - 0.1f));
            Assert.IsNull(Note(open: true, now: 100f + settings.wayOutSeconds + 0.1f), "for a moment");
            Assert.IsNull(Note(now: 200f));
            Assert.AreEqual("나가는 곳", Note(open: true, now: 201f), "again in the next dream");
            settings.showUntilFirstDelivery = false;
            settings.wayOutSeconds = 0f;
            Assert.IsNull(Note(item: true));
            Assert.IsNull(Note(item: true, open: true, now: 202f));
            Object.DestroyImmediate(settings);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator MarksLeadToTheFriendAndToTheMusicBox()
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
            yield return null;
            Assert.AreEqual(0, Marks.ShownCount, "nobody is caught");
            Assert.IsNull(DMPrompts.Instance.WordsAt("headline"));

            // Beside the music box, not on it.
            Vector3 box = DMExtractionZone.Instance.transform.position;
            Transform hall = DMGameMode.Instance.Generator.transform;
            Doll.OwnerTeleport(box + hall.right * (Settings.hideNearer + 3f), hall.eulerAngles.y);
            yield return new WaitForSeconds(0.3f);
            DMGameMode.Instance.Dolls.SpawnCottonBall(Friend, Doll.EyePosition + hall.forward * (Settings.hideNearer + 1.5f), 0f, default);
            DMCottonBall ball = DMCottonBall.ForClient(Friend);
            ball.Body.isKinematic = true;
            DMLastStanding.Forced = true;
            yield return null;
            yield return null;
            Assert.AreEqual(1, Marks.ShownCount);
            Assert.AreEqual(ball.DisplayName, Marks.TitleOf(0));
            Assert.AreEqual("혼자 남았다!", DMPrompts.Instance.WordsAt("headline"));
            DMLastStanding.Forced = false;

            // In the hand it needs no mark; the way to go does.
            ball.Body.isKinematic = false;
            ball.ServerPlace(Doll.EyePosition + Doll.ViewRotation * Vector3.forward * 1.2f, Quaternion.identity);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Assert.AreEqual(0, Marks.ShownCount, "right in front of the eyes");
            Assert.IsTrue(Doll.Grab.ServerGrab(ball, ball.transform.position));
            yield return null;
            yield return null;
            Assert.AreEqual(1, Marks.ShownCount);
            Assert.AreEqual("오르골", Marks.TitleOf(0));

            bool was = Settings.showMusicBox;
            Settings.showMusicBox = false;
            yield return null;
            yield return null;
            int off = Marks.ShownCount;
            Settings.showMusicBox = was;
            Assert.AreEqual(0, off, "switched off");
        }
    }
}
#endif
