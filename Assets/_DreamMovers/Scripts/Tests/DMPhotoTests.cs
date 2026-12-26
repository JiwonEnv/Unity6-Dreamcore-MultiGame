#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>Taking pictures: the camera flies, but near by and through no wall, and the game is as before afterwards.</summary>
    public class DMPhotoTests
    {
        string folder;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Application.temporaryCachePath, $"dm_photos_{Guid.NewGuid():N}");
            DMSettings.PathOverride = folder + ".json";
            DMSettings.Reload();
            DMPhotoFiles.Folder = folder;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return LeaveRoom();
            DMPhotoFiles.Folder = null;
            File.Delete(folder + ".json");
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        [Test]
        public void TwoPicturesInOneSecondAreTwoFiles()
        {
            var now = new DateTime(2026, 12, 27, 4, 5, 6);
            Assert.IsTrue(DMPhotoFiles.TrySave(new byte[] { 1 }, now, out string first));
            Assert.IsTrue(DMPhotoFiles.TrySave(new byte[] { 2 }, now, out string second));
            Assert.AreEqual("2026-12-27_04-05-06.png", Path.GetFileName(first));
            Assert.AreEqual(1, File.ReadAllBytes(first)[0]);
            Assert.AreEqual(2, File.ReadAllBytes(second)[0]);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheCameraFliesNearByAndComesBack()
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
            yield return null;
            DMOutGameUI ui = DMOutGameUI.Instance;
            DMViewCamera view = DMViewCamera.Instance;
            DMDoll doll = DMDoll.Local;
            VisualElement wheel = DMWheel.Instance.GetComponent<UIDocument>().rootVisualElement;
            Vector3 start = view.transform.position;
            ui.Show(DMOutGameScreen.Photo);
            Assert.IsFalse(view.InOwnEyes);
            Assert.IsTrue(DMOutGameUI.BlocksGameInput, "the doll stays where it is");
            Assert.AreEqual(0f, wheel.style.opacity.value, "nothing else on the picture");

            float reach = DMPhotoSettings.Current.reach;
            foreach (Vector2 way in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left })
            {
                view.Photo.Scripted = new DMPhotoInput { Move = way, Fast = true };
                for (int i = 0; i < 60; i++)
                {
                    Vector3 before = view.transform.position;
                    yield return null;
                    Assert.LessOrEqual((view.transform.position - start).magnitude, reach + 0.01f);
                    Assert.IsFalse(DMPhysics.StaticLinecast(before, view.transform.position, doll.transform), "through a wall");
                }
            }
            view.Photo.Scripted = new DMPhotoInput { Rise = 1f, Zoom = 5f };
            yield return null;
            yield return null;
            Assert.Greater(view.transform.position.y, start.y - reach);
            Assert.Less(view.Camera.fieldOfView, 80f);

            ui.Show(DMOutGameScreen.None);
            view.Photo.Scripted = null;
            yield return null;
            yield return null;
            Assert.IsTrue(view.InOwnEyes);
            Assert.Less((view.transform.position - doll.EyePosition).magnitude, 0.15f, "back in the doll's eyes");
            Assert.AreEqual(StyleKeyword.Null, wheel.style.opacity.keyword);
        }
    }
}
#endif
