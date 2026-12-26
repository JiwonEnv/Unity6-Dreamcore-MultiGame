#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>The balls of yarn in the workshop and the basket that counts how far they were thrown.</summary>
    public class DMToyTests
    {
        string settingsPath;

        static DMToy[] Toys => DMValuable.All.OfType<DMToy>().ToArray();
        static DMToyBasket Basket => Object.FindFirstObjectByType<DMToyBasket>();

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_toys_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return LeaveRoom();
            File.Delete(settingsPath);
            File.Delete(DMCollection.FilePath);
            File.Delete(DMWorkshopSaveFile.FilePath);
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        static IEnumerator OpenWorkshop()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/Workshop.unity", LoadSceneMode.Single);
            yield return null;
            NetworkManager.Singleton.StartHost();
            yield return Until(() => DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.IsReady && DMDoll.Local != null && Toys.Length > 0, 40f, "toys");
        }

        /// <summary>The doll stands this far from the basket, takes the toy and throws it in a high curve that ends in it.</summary>
        static void ThrowFrom(DMToy toy, float meters)
        {
            Vector3 basket = Basket.transform.position;
            DMDoll doll = DMDoll.Local;
            doll.OwnerTeleport(new Vector3(basket.x - meters, 0.55f, basket.z), 90f);
            toy.SetLastHolder(doll.OwnerClientId);
            toy.AddHolder();
            toy.RemoveHolder();
            Vector3 from = basket + new Vector3(-0.8f, 0.6f, -0.8f);
            const float seconds = 0.7f;
            toy.ServerPlace(from, Quaternion.identity);
            toy.Body.linearVelocity = (basket - from - Physics.gravity * (0.5f * seconds * seconds)) / seconds;
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator CountsWhatLandsInTheBasketFromAfar()
        {
            yield return OpenWorkshop();
            DMToy toy = Toys[0];
            DMToySettings settings = toy.Settings;
            Assert.AreEqual(settings.toys.Count, Toys.Length);
            yield return new WaitForSeconds(1f);
            Vector3 home = toy.transform.position;
            Assert.IsTrue(Toys.All(t => t.Body.linearVelocity.magnitude < 0.2f && t.transform.position.y > 0.8f), "they lie on the tray");
            var sign = Object.FindFirstObjectByType<DMTossSign>().GetComponent<TextMesh>();
            string nobody = sign.text;

            ThrowFrom(toy, settings.leastDistance * 0.5f);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(0f, DMTossBoard.Instance.Best.Meters, "too near to count");
            yield return Until(() => Vector3.Distance(toy.transform.position, home) < 0.1f, settings.scoredSeconds + 2f, "back on the tray");

            ThrowFrom(toy, 4f);
            yield return Until(() => DMTossBoard.Instance.Best.Meters > 0f, 3f, "it counts");
            Assert.AreEqual(4f, DMTossBoard.Instance.Best.Meters, 0.3f);
            yield return null;
            Assert.AreNotEqual(nobody, sign.text);
            Assert.AreEqual(4f, DMCollection.Save.furthestToss, 0.3f, "kept for this player");
            string record = sign.text;
            yield return Until(() => sign.text != record, settings.shownSeconds + 1f, "from the last hit to the furthest");

            ThrowFrom(Toys[1], 2f);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(4f, DMTossBoard.Instance.Best.Meters, 0.3f, "nearer is no record");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator ComesBackAndCannotBeKept()
        {
            yield return OpenWorkshop();
            DMToy toy = Toys[0];
            Assert.IsFalse(toy.CanExtract || toy.ShowsPrice);
            Assert.IsFalse(DMDoll.Local.GetComponent<DMPocket>().Settings.Fits(toy), "stays in the workshop");
            yield return new WaitForSeconds(0.5f);
            Vector3 home = toy.transform.position;
            toy.ServerPlace(new Vector3(-30f, toy.Settings.lostBelow - 1f, 0f), Quaternion.identity);
            yield return Until(() => Vector3.Distance(toy.transform.position, home) < 0.2f, 2f, "fell off the island");
        }
    }
}
#endif
