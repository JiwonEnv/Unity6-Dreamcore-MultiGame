#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamMovers.Tests
{
    /// <summary>
    /// The collection of cosmetics: the save by itself, wearing, and the three ways to get one in a real run with one player
    /// (a wrapped one carried out of a dream, the dealer's carriage, a challenge).
    /// </summary>
    public class DMCollectionTests
    {
        static DMCosmeticDatabase All => DMCosmeticDatabase.Current;
        static DMWorkshop Workshop => DMWorkshop.Instance;

        string settingsPath;

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_collection_{System.Guid.NewGuid():N}.json");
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
            foreach (string file in new[] { settingsPath, DMWorkshopSaveFile.FilePath, DMCollection.FilePath, DMSafeFile.PreviousOf(DMCollection.FilePath) })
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

        // ---- By itself ----

        [Test]
        public void WornNumbersStayInTheirSlots()
        {
            DMWornCosmetics worn = default;
            worn = worn.With(0, 7).With(3, 255).With(7, 1);
            Assert.AreEqual((7, 0, 255, 1), ((int)worn[0], (int)worn[1], (int)worn[3], (int)worn[7]));
            worn = worn.With(3, 0);
            Assert.AreEqual((7, 0, 1), ((int)worn[0], (int)worn[3], (int)worn[7]));
            Assert.AreEqual(worn, worn.With(8, 5), "there is no ninth slot");

            var look = new DMLook(1, 2, 0, worn);
            Assert.AreEqual(look, DMJoinRequest.Read(DMJoinRequest.Payload("0.1", "곰", 5ul, look)).Look, "they come along when knocking on a room");
            Assert.AreNotEqual(look, new DMLook(1, 2, 0));
            Assert.LessOrEqual(DMJoinRequest.Payload("0.1.0-development", "가나다라마바사아자차카타", ulong.MaxValue, new DMLook(255, 255, 255, new DMWornCosmetics { packed = ulong.MaxValue })).Length, 256);
        }

        [Test]
        public void EverythingInTheListCanBeHadAndSeen()
        {
            Assert.GreaterOrEqual(All.cosmetics.Count, 8);
            foreach (DMCosmetic cosmetic in All.cosmetics)
            {
                Assert.IsTrue(cosmetic.CanBeHad, cosmetic.name);
                Assert.IsNotEmpty(cosmetic.Hint(), cosmetic.name);
                Assert.AreSame(cosmetic, All.Find(All.IdOf(cosmetic)));
                Assert.AreSame(cosmetic, All.Find(cosmetic.name));
                int bare = Dressed(default);
                Assert.AreEqual(bare + cosmetic.shapes.Count, Dressed(default(DMWornCosmetics).With(All.slots.IndexOf(cosmetic.slot), All.IdOf(cosmetic))), cosmetic.name);
            }
        }

        /// <summary>How many shapes hang on a doll in the first clothes and these.</summary>
        static int Dressed(DMWornCosmetics worn)
        {
            MeshRenderer torso = DMShapes.AddPart(null, "Torso", DMShape.Cylinder, Vector3.zero, Vector3.one, Color.white);
            MeshRenderer head = DMShapes.AddPart(null, "Head", DMShape.Sphere, Vector3.up, Vector3.one, Color.white);
            var parts = new List<Renderer>();
            DMWardrobeData.Current.Dress(new DMLook(0, 0, 0, worn), torso, head, parts);
            Object.DestroyImmediate(torso.gameObject);
            Object.DestroyImmediate(head.gameObject);
            return parts.Count;
        }

        [Test]
        public void CollectionComesBackAndABrokenOneIsSetAside()
        {
            DMCosmetic first = All.cosmetics[0];
            var gained = new List<DMCosmetic>();
            void Note(DMCosmetic cosmetic, DMCosmeticWay way) => gained.Add(cosmetic);
            DMCollection.Gained += Note;
            Assert.IsTrue(DMCollection.Add(first, DMCosmeticWay.Dream));
            Assert.IsFalse(DMCollection.Add(first, DMCosmeticWay.Trader), "only once");
            DMCollection.Gained -= Note;
            Assert.AreEqual(first, gained.Single());
            Assert.IsTrue(DMCollection.Has(first) && DMCollection.IsFresh(first));

            // Read again from the file, by way of another player's.
            string path = settingsPath;
            DMSettings.PathOverride = path + ".other.json";
            Assert.AreEqual(0, DMCollection.Count, "everyone has their own");
            DMSettings.PathOverride = path;
            Assert.IsTrue(DMCollection.Has(first));
            DMCollection.MarkSeen();
            Assert.IsFalse(DMCollection.IsFresh(first));

            DMWornCosmetics worn = default(DMWornCosmetics).With(All.slots.IndexOf(first.slot), All.IdOf(first));
            Assert.AreEqual(worn, DMCollection.OnlyOwned(worn.With(1, All.IdOf(All.cosmetics.First(c => c.slot == All.slots[1])))), "what they do not have comes off");

            DMSettings.PathOverride = path + ".other.json";
            Assert.AreEqual(0, DMCollection.Count);
            File.WriteAllText(Path.ChangeExtension(path, null) + "_collection.json", "{ broken");
            DMSettings.PathOverride = path;
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("could not be read"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("the one before"));
            Assert.IsTrue(DMCollection.Has(first), "the one before takes its place");
            Assert.IsTrue(DMSafeFile.TakeNotice(out _), "the player is told");
            string[] kept = Directory.GetFiles(Path.GetDirectoryName(path), Path.GetFileName(DMCollection.FilePath) + ".*.bak");
            Assert.AreEqual(1, kept.Length, "the unreadable file is kept");
            File.Delete(kept[0]);
        }

        [Test]
        public void ChallengesGiveOnceTheyAreMet()
        {
            DMCosmetic crown = All.cosmetics.First(c => c.challenge is DMTallyChallenge t && t.tally == DMTally.DreamsWon);
            for (int i = 1; i <= crown.challenge.Needed; i++)
            {
                Assert.IsFalse(DMCollection.Has(crown), $"after {i - 1}");
                DMCollection.Tally(new[] { DMTally.DreamsWon });
                Assert.AreEqual(i, crown.challenge.Progress(DMCollection.Save));
            }
            Assert.IsTrue(DMCollection.Has(crown));
            Assert.AreEqual(1, DMCollection.Count, "nothing else for it");
        }

        // ---- In a run ----

        [Test]
        public void RecordsKeepTheBest()
        {
            DMCollectionSave save = DMCollection.Save;
            DMCollection.Tally(new[] { DMTally.DreamsWon, DMTally.FavorsKept }, 900);
            DMCollection.Tally(new[] { DMTally.DreamsWon }, 400);
            DMCollection.EndStreak();
            DMCollection.Tally(new[] { DMTally.DreamsWon }, 700);
            Assert.AreEqual(900, save.mostBrought);
            Assert.IsTrue(DMCollection.IsRecord(900));
            Assert.IsFalse(DMCollection.IsRecord(899));
            Assert.AreEqual(1, save.streak);
            Assert.AreEqual(2, save.longestStreak);
            Assert.AreEqual(1, save.CountOf(DMTally.FavorsKept));
            string all = string.Join("\n", DMRecordsCard.Make().Notes);
            StringAssert.Contains("3번", all);
            StringAssert.Contains("900", all);
            DMSettings.Reload();
            Assert.AreEqual(900, DMCollection.Save.mostBrought);
        }

        [Test]
        public void AntiqueBookKnowsWhatCameHome()
        {
            var rules = UnityEditor.AssetDatabase.LoadAssetAtPath<DMWorkshopRules>("Assets/_DreamMovers/Data/Workshop/DMWorkshopRules_Default.asset");
            List<DMValuableData> all = DMAntiqueBook.All(rules);
            Assert.Greater(all.Count, 5);
            CollectionAssert.AllItemsAreUnique(all.Select(antique => antique.displayName).ToList(), "the book finds them by their name");
            DMValuableData first = all[0];
            DMMerchantItem Item(string name, int worth) => new DMMerchantItem(1, name, worth, worth, 0, 3);
            DMAntiqueBook.Brought(rules, new[] { Item(first.displayName, 90), Item(first.displayName, 120), Item("없는 골동품", 5) });
            Assert.AreEqual(1, DMAntiqueBook.CountKnown(all));
            Assert.AreEqual(1, DMAntiqueBook.FreshCount);
            Assert.AreEqual(2, DMAntiqueBook.Of(first).brought);
            Assert.AreEqual(120, DMAntiqueBook.Of(first).best);
            Assert.IsNull(DMAntiqueBook.Of(all[1]));
            DMAntiqueBook.MarkSeen();
            DMSettings.Reload();
            Assert.AreEqual(0, DMAntiqueBook.FreshCount);
            Assert.AreEqual(2, DMAntiqueBook.Of(first).brought, "kept");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator FindBuyAndWear()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/Workshop.unity", LoadSceneMode.Single);
            yield return null;
            NetworkManager.Singleton.StartHost();
            yield return Until(InWorkshop, 40f, "the workshop");

            // Into a dream where everything that can lie there does, as far as the list allows.
            DMCosmeticExchange.Luck = 1000f;
            yield return StartQuest("DMQuest_QuietManor");
            DMCosmeticPickup[] lying = DMValuable.All.OfType<DMCosmeticPickup>().ToArray();
            Assert.AreEqual(All.mostInDream, lying.Length);
            DMCosmeticExchange.Luck = 0f;

            // Into the pocket, and out of the dream with it.
            DMCosmeticPickup pickup = lying[0];
            DMPocket pocket = DMDoll.Local.Pocket;
            Assert.IsTrue(pocket.Settings.Fits(pickup), "it is small enough");
            pickup.ServerPlace(DMDoll.Local.EyePosition + DMDoll.Local.ViewRotation * Vector3.forward, Quaternion.identity);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(pocket.ServerStore(pickup, pickup.transform.position));
            Assert.AreEqual(0, DMCollection.Count, "not theirs yet");
            DMGameState.Instance.EndRound(DMRoundState.Success);
            Workshop.FinishRound(true);
            yield return Until(() => DMCollection.Count > 0, 5f, "it is in the collection");
            Assert.AreEqual(1, DMCollection.Count);
            Assert.AreEqual(1, DMCollection.Save.CountOf(DMTally.DreamsWon), "the won dream counts toward the challenges");
            Assert.AreEqual(0, Workshop.Items.Count, "it is no antique for the store");
            DMCosmetic found = All.cosmetics.Single(DMCollection.Has);
            Assert.IsTrue(found.dream.on);
            yield return Until(() => Object.FindAnyObjectByType<DMCollectionNote>().IsShowing, 5f, "the note about it");
            Assert.IsTrue(DMRoomFlow.LeaveDream());
            yield return Until(InWorkshop, 40f, "back in the workshop");

            // The dealer brings things they do not have yet; one press buys, the other only looks at an empty purse.
            DMCosmeticExchange.Luck = 1000f;
            Workshop.DebugBook.Save.merchantDay = true;
            Workshop.DebugBook.Save.workshopSeconds = Workshop.Rules.merchantArrivesAt;
            Workshop.DebugBook.Save.money = 0;
            Workshop.DebugCommit();
            DMCosmeticExchange exchange = DMCosmeticExchange.Instance;
            yield return Until(() => exchange.Goods.Count > 0, 5f, "the dealer has something");
            Assert.AreEqual(All.mostAtTrader, exchange.Goods.Count);
            DMCosmetic wanted = All.Find(exchange.Goods[0]);
            exchange.BuyRpc(exchange.Goods[0]);
            yield return null;
            Assert.IsFalse(DMCollection.Has(wanted), "no money, no cosmetic");
            Workshop.DebugBook.Save.money = wanted.trader.price + 50;
            Workshop.DebugCommit();
            exchange.BuyRpc(exchange.Goods[0]);
            yield return Until(() => DMCollection.Has(wanted), 5f, "bought");
            Assert.AreEqual(50, Workshop.Money);
            Assert.AreEqual(All.mostAtTrader - 1, exchange.Goods.Count);

            // At the mirror: on, seen by the room, on the doll, and off again.
            var mirror = Object.FindAnyObjectByType<DMCollectionMirror>();
            mirror.Interactable.Use();
            Assert.IsTrue(mirror.IsOpen && DMStationScreens.IsAnyOpen);
            mirror.Page.Press(wanted);
            int slot = All.slots.IndexOf(wanted.slot);
            yield return Until(() => DMGameState.Instance.Players[0].Look.extras[slot] == All.IdOf(wanted), 5f, "the room knows");
            yield return null;
            Assert.IsTrue(DMDoll.Local.GetComponentsInChildren<Renderer>(true).Any(r => r.name == wanted.shapes[0].name), "the doll wears it");
            Assert.AreEqual(DMSettings.Current.look.extras[slot], All.IdOf(wanted), "kept for the next room");
            mirror.Page.Press(wanted);
            yield return Until(() => DMGameState.Instance.Players[0].Look.extras[slot] == 0, 5f, "off again");
            DMStationScreens.Instance.Close();
            Assert.IsFalse(mirror.IsOpen);
            Assert.AreEqual(0, DMCollection.FreshCount, "everything has been looked at");
        }

        static bool InWorkshop() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null
            && Workshop != null && Workshop.IsOpen;

        static IEnumerator StartQuest(string quest)
        {
            Workshop.DebugBook.Save.offers[0] = new DMSavedOffer { quest = quest, seed = 535117761 };
            Workshop.DebugCommit();
            yield return null;
            Assert.IsTrue(Workshop.Depart(0));
            yield return Until(() => DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null, 60f, "the dream starts");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
        }
    }
}
#endif
