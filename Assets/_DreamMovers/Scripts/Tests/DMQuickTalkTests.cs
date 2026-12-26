#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>Saying set things with the wheel: picked, shown, over after a while, not too often, and still possible when caught.</summary>
    public class DMQuickTalkTests
    {
        static DMQuickTalk Talk => DMQuickTalk.Instance;

        string settingsPath;

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_talk_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return LeaveRoom();
            File.Delete(settingsPath);
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SaidWithTheWheelAlsoWhenCaught()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/ProcGen.unity", LoadSceneMode.Single);
            yield return null;
            NetworkManager.Singleton.StartHost();
            yield return Until(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null, 60f, "the dream");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            var view = Object.FindFirstObjectByType<DMTalkView>();
            VisualElement corner = view.GetComponent<UIDocument>().rootVisualElement.Q("talk-lines");
            DMPhraseSet set = Talk.Set;
            Assert.AreEqual(8, set.phrases.Count);
            Assert.AreEqual(8, set.phrases.Distinct().Count());

            yield return Pick(new Vector2(80f, 0f));
            yield return Until(() => Talk.Said.Count == 1, 3f, "said");
            Assert.AreEqual(set.At(2), Talk.Said[0].Words, "the third from the top");
            Assert.IsNull(DMDoll.Local.Emote.Current, "no emote with it");
            yield return null;
            yield return null;
            Assert.That(corner.Query<Label>().ToList().Single().text, Does.EndWith(set.At(2)));
            Assert.AreEqual(0, view.BubbleCount, "not over the head it looks out of");
            Assert.IsFalse(Talk.Say(0), "too soon");
            Assert.IsFalse(Talk.Say(set.phrases.Count), "no such slot");
            yield return new WaitForSeconds(set.cooldown + 0.1f);
            Assert.IsTrue(Talk.Say(0));
            yield return null;
            yield return null;
            Assert.AreEqual(1, Talk.Said.Count, "one a player");
            Assert.AreEqual(set.At(0), Talk.Said[0].Words);
            yield return Until(() => Talk.Said.Count == 0, set.seconds + 1f, "over");
            yield return null;
            Assert.AreEqual(0, corner.childCount);

            // Let go in the middle: nothing.
            yield return Pick(Vector2.zero);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0, Talk.Said.Count);

            // Caught: no body, but the wheel still talks, and the words stand over the ball.
            DMDoll.Local.Down(new DMCaughtCause(DMMonster.All[0], DMDoll.Local));
            yield return Until(() => DMViewCamera.Instance.FollowedBall != null, 5f, "caught");
            yield return null;
            yield return Pick(new Vector2(0f, 80f));
            yield return Until(() => Talk.Said.Count == 1, 3f, "said while caught");
            yield return null;
            Assert.IsTrue(Talk.Said[0].TryGetHead(out Vector3 head));
            Assert.Less(Vector3.Distance(head, DMViewCamera.Instance.FollowedBall.transform.position), 1f);
            Assert.AreEqual(1, view.BubbleCount, "over the ball");
        }

        static IEnumerator Pick(Vector2 push)
        {
            DMWheel wheel = DMWheel.Instance;
            wheel.ScriptedPage = 1;
            wheel.Scripted = push;
            yield return null;
            yield return null;
            Assert.IsTrue(DMWheel.IsOpen);
            wheel.Scripted = null;
            yield return null;
            Assert.IsFalse(DMWheel.IsOpen);
            wheel.ScriptedPage = 0;
        }
    }
}
#endif
