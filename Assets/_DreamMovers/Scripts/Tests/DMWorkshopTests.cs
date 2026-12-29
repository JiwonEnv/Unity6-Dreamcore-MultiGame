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
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>
    /// The run between dreams: the bookkeeping by itself (money, merchant days, payment days, both kinds of game over), the
    /// save file, and one loop through the real scenes (workshop, a quest's dream, settlement, back).
    /// </summary>
    public class DMWorkshopTests
    {
        string settingsPath;
        DMWorkshopRules rules;
        DMFacilityData bench;
        DMQuestData quest;
        /// <summary>The game's own rules, while a test has put a fee into them.</summary>
        DMWorkshopRules paid;

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_workshop_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
            // Nothing lies in a dream or the carriage by chance.
            DMCosmeticExchange.Luck = 0f;
            rules = ScriptableObject.CreateInstance<DMWorkshopRules>();
            rules.startMoney = 1000;
            rules.repairFee = 800;
            rules.merchantEveryRounds = 2;
            rules.paymentEveryRounds = 3;
            rules.firstPayment = 3000;
            rules.paymentIncrease = 1500;
            bench = ScriptableObject.CreateInstance<DMFacilityData>();
            bench.name = "Bench";
            bench.levels.Add(new DMFacilityLevel { cost = 500 });
            bench.levels.Add(new DMFacilityLevel { cost = 700 });
            rules.facilities.Add(bench);
            quest = ScriptableObject.CreateInstance<DMQuestData>();
            quest.reward = 500;
            quest.reputationOnSuccess = 10;
            quest.reputationLossOnFailure = 4;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return LeaveRoom();
            if (paid != null)
            {
                paid.repairFee = 0;
                paid = null;
            }
            Object.Destroy(rules);
            Object.Destroy(bench);
            Object.Destroy(quest);
            foreach (string file in new[] { settingsPath, DMWorkshopSaveFile.FilePath, DMSafeFile.PreviousOf(DMWorkshopSaveFile.FilePath) })
            {
                File.Delete(file);
            }
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        DMWorkshopBook NewBook()
        {
            var book = new DMWorkshopBook(rules, new DMWorkshopSave());
            book.StartOver();
            return book;
        }

        static List<DMStoredItem> Loot(params int[] values) => values.Select(v => new DMStoredItem { name = "찻잔", fullValue = v * 2, remaining = v, size = Vector3.one * 0.3f }).ToList();

        [Test]
        public void SuccessStoresLootAndMerchantComesEverySecondRound()
        {
            DMWorkshopBook book = NewBook();
            DMRoundSettlement first = book.FinishRound(true, Loot(700, 300), quest);
            Assert.AreEqual(1000, first.LootValue);
            Assert.AreEqual(1500, book.Save.money, "the quest pays at once, the loot does not");
            Assert.AreEqual(10, book.Save.reputation);
            Assert.IsFalse(first.MerchantDay);
            Assert.IsFalse(book.Sell(new[] { book.Save.items[0].id }), "nobody at the window");

            Assert.IsTrue(book.FinishRound(true, Loot(200), quest).MerchantDay);
            Assert.AreEqual(3, book.Save.items.Select(i => i.id).Distinct().Count(), "every item has its own id");
            int[] ids = { book.Save.items[0].id, book.Save.items[2].id };
            Assert.IsFalse(book.Sell(new[] { ids[0], 999 }), "one is missing: nothing is sold");
            Assert.IsTrue(book.Sell(ids));
            Assert.AreEqual(2000 + 700 + 200, book.Save.money, "remaining value, not full value");
            Assert.IsFalse(book.Sell(ids), "not twice");
            Assert.AreEqual(1, book.Save.items.Count);
        }

        /// <summary>What the quest board warns about before leaving is what the book does afterwards, for any amount of money on any day.</summary>
        [Test]
        public void ForecastSaysWhatTheBookWillDo()
        {
            for (int played = 0; played < 6; played++)
            {
                for (int money = 0; money <= 6000; money += 100)
                {
                    foreach (int spend in new[] { 0, 300 })
                    {
                        foreach (bool success in new[] { true, false })
                        {
                            DMWorkshopBook book = NewBook();
                            book.Save.roundsPlayed = played;
                            book.Save.paymentsMade = played / rules.paymentEveryRounds;
                            book.Save.money = money;
                            var forecast = new DMRunForecast(rules, book.Status(true), quest.reward, spend);
                            book.Save.money -= spend;
                            bool ends = book.FinishRound(success, Loot(900), quest).GameOver != DMGameOverReason.None;
                            Assert.AreEqual(ends, success ? forecast.BillMissingAfterSuccess : forecast.FailureEndsTheRun, $"after {played} rounds with {money} - {spend}, success {success}");
                        }
                    }
                }
            }
        }

        [Test]
        public void FailureCostsLootFeeAndReputation()
        {
            DMWorkshopBook book = NewBook();
            book.Save.reputation = 3;
            DMRoundSettlement result = book.FinishRound(false, Loot(900), quest);
            Assert.AreEqual(DMGameOverReason.None, result.GameOver);
            Assert.AreEqual(0, book.Save.items.Count, "the loot is gone");
            Assert.AreEqual(200, book.Save.money);
            Assert.AreEqual(0, book.Save.reputation, "never below zero");
            Assert.AreEqual(-3, result.ReputationChange);
        }

        [Test]
        public void WhatCannotBePaidEndsTheRunEvenWithTheMerchantHere()
        {
            DMWorkshopBook broke = NewBook();
            broke.Save.money = 100;
            Assert.AreEqual(DMGameOverReason.RepairFee, broke.FinishRound(false, Loot(), quest).GameOver);

            DMWorkshopBook saved = NewBook();
            saved.FinishRound(true, Loot(900), null);
            saved.Save.money = 100;
            DMRoundSettlement second = saved.FinishRound(false, Loot(), quest);
            Assert.IsTrue(saved.MerchantHere);
            Assert.AreEqual(DMGameOverReason.RepairFee, second.GameOver, "unsold stock does not count");
        }

        /// <summary>The rules as they are now: nothing to pay back, a failure costs only what was not delivered, and it never ends.</summary>
        [Test]
        public void WithoutPaymentsAndFeeNothingEndsTheRun()
        {
            rules.startMoney = 0;
            rules.paymentsOn = false;
            rules.repairFee = 0;
            rules.keepsDeliveredOnFailure = true;
            DMWorkshopBook book = NewBook();
            for (int i = 0; i < 7; i++)
            {
                DMRoundSettlement lost = book.FinishRound(false, Loot(900), quest);
                Assert.AreEqual(DMGameOverReason.None, lost.GameOver);
                Assert.IsFalse(lost.PaymentDay);
                Assert.AreEqual(0, lost.Reward);
                Assert.AreEqual(0, book.Save.money);
                Assert.IsFalse(new DMRunForecast(rules, book.Status(true), 500, 0).FailureEndsTheRun);
            }
            Assert.AreEqual(7, book.Save.items.Count, "what was delivered stays");
            Assert.AreEqual(0, book.Status(true).RoundsToPayment);
            // A save from before, with a bill lying open.
            Assert.IsTrue(new DMWorkshopBook(rules, new DMWorkshopSave { started = true, money = 500, bill = 3000, paymentDay = true }).CanSpend(500));
        }

        [Test]
        public void FreeToolsForTheFirstDreamsOnly()
        {
            var old = ScriptableObject.CreateInstance<DMEquipmentData>();
            old.name = "Old";
            rules.startEquipment.Add(new DMStartEquipment { item = old, count = 1 });
            rules.freeDreams = 3;
            DMWorkshopBook book = NewBook();
            Assert.AreEqual(1, book.CountOf(old), "one for the whole team");
            for (int dream = 1; dream <= 3; dream++)
            {
                book.Lose(old);
                Assert.AreEqual(0, book.CountOf(old));
                book.FinishRound(false, Loot(), quest);
                book.GiveFree();
                Assert.AreEqual(dream < 3 ? 1 : 0, book.CountOf(old), $"after dream {dream}");
            }
            book.Give(old);
            book.Give(old);
            book.GiveFree();
            Assert.AreEqual(2, book.CountOf(old), "what was taken home stays");
            book.StartOver();
            Assert.AreEqual(1, book.CountOf(old), "a fresh one with a fresh run");
        }

        [Test]
        public void SavesFromWhenThingsWoreOutStillLoad()
        {
            var old = ScriptableObject.CreateInstance<DMEquipmentData>();
            old.name = "Old";
            var save = JsonUtility.FromJson<DMWorkshopSave>("{\"started\":true,\"roundsPlayed\":5,\"equipment\":[{\"key\":\"Old\",\"count\":2,\"dreamsLeft\":[1,2]}]}");
            Assert.AreEqual(2, new DMWorkshopBook(rules, save).CountOf(old));
        }

        [Test]
        public void MerchantComesAndGoesByTheClock()
        {
            rules.merchantArrivesAt = 30f;
            rules.merchantLeavesAt = 90f;
            DMWorkshopBook book = NewBook();
            book.FinishRound(true, Loot(500), null);
            Assert.IsFalse(book.PassTime(40f), "not his round");
            Assert.IsFalse(book.MerchantHere || book.MerchantOnHisWay);
            book.FinishRound(true, Loot(), null);
            int[] all = { book.Save.items[0].id };
            Assert.IsFalse(book.PassTime(20f));
            Assert.IsTrue(book.MerchantOnHisWay);
            Assert.AreEqual(10f, book.MerchantSeconds, 0.01f, "until he comes");
            Assert.IsFalse(book.Sell(all), "the window is still empty");
            Assert.IsTrue(book.PassTime(10f), "he comes");
            Assert.AreEqual(60f, book.MerchantSeconds, 0.01f, "until he goes");
            Assert.IsFalse(book.PassTime(59f));
            Assert.IsTrue(book.MerchantHere);
            Assert.IsTrue(book.PassTime(2f), "his time is up");
            Assert.IsFalse(book.MerchantOnHisWay);
            Assert.IsFalse(book.Sell(all), "too late to sell");

            rules.merchantArrivesAt = 0f;
            rules.merchantLeavesAt = 0f;
            DMWorkshopBook patient = NewBook();
            patient.FinishRound(true, Loot(500), null);
            patient.FinishRound(true, Loot(), null);
            Assert.IsFalse(patient.PassTime(10000f), "0: in no hurry");
            Assert.IsTrue(patient.MerchantHere);
        }

        [Test]
        public void MerchantLeavesWhenNothingIsTraded()
        {
            DMWorkshopBook book = NewBook();
            book.FinishRound(true, Loot(500), null);
            Assert.IsTrue(book.FinishRound(true, Loot(), null).MerchantDay);
            book.Save.money = 5000;
            Assert.IsFalse(book.FinishRound(true, Loot(), null).MerchantDay);
            Assert.AreEqual(1, book.Save.items.Count, "the stock waits for the next visit");
        }

        [Test]
        public void PaymentDayComesEveryThirdRoundAndRises()
        {
            DMWorkshopBook book = NewBook();
            book.Save.money = 20000;
            for (int day = 0; day < 2; day++)
            {
                Assert.IsFalse(book.FinishRound(true, Loot(), null).PaymentDay);
                Assert.IsFalse(book.FinishRound(true, Loot(), null).PaymentDay);
                DMRoundSettlement due = book.FinishRound(true, Loot(), null);
                Assert.IsTrue(due.PaymentDay);
                Assert.AreEqual(3000 + 1500 * day, due.Bill);
                Assert.IsFalse(book.Repair(bench), "the bill comes first");
                Assert.IsTrue(book.PayBill());
            }
            Assert.AreEqual(20000 - 3000 - 4500, book.Save.money);

            DMWorkshopBook poor = NewBook();
            poor.FinishRound(true, Loot(9000), null);
            poor.FinishRound(true, Loot(), null);
            Assert.AreEqual(DMGameOverReason.Payment, poor.FinishRound(true, Loot(), null).GameOver, "unsold stock does not count");
        }

        [Test]
        public void RepairsGoStepByStep()
        {
            DMWorkshopBook book = NewBook();
            Assert.IsTrue(book.Repair(bench));
            Assert.AreEqual(1, book.LevelOf(bench));
            Assert.IsFalse(book.Repair(bench), "500 left, 700 needed");
            book.Save.money = 700;
            Assert.IsTrue(book.Repair(bench));
            Assert.IsFalse(book.Repair(bench), "all repaired");
            Assert.AreEqual(0, book.Save.money);
            book.StartOver();
            Assert.AreEqual(0, book.LevelOf(bench));
            Assert.AreEqual(1000, book.Save.money);
        }

        [Test]
        public void AntiquesCanBeBuiltInInsteadOfMoney()
        {
            DMWorkshopBook book = NewBook();
            DMMerchantItem[] stock =
            {
                new DMMerchantItem(1, "온전한 잔", 1000, 1000, 0, 3),
                new DMMerchantItem(2, "금 간 잔", 400, 200, 1, 3),
                new DMMerchantItem(3, "금 간 인형", 700, 200, 2, 3)
            };
            // 80% of what they were worth whole: 560 for the doll alone is enough for 500.
            CollectionAssert.AreEqual(new[] { 3 }, DMGoodsForWork.Pick(rules, stock, 500).Select(i => i.Id), "cracked ones go first, and no more than it takes");
            CollectionAssert.AreEquivalent(new[] { 2, 3 }, DMGoodsForWork.Pick(rules, stock, 800).Select(i => i.Id));
            Assert.IsNull(DMGoodsForWork.Pick(rules, stock, 5000), "not enough");

            book.Save.items.AddRange(stock.Select(i => new DMStoredItem { id = i.Id, name = i.Name, fullValue = i.FullValue, remaining = i.RemainingValue }));
            Assert.IsFalse(book.RepairWith(bench, new[] { 2 }), "too little");
            Assert.IsFalse(book.RepairWith(bench, new[] { 3, 9 }), "one is gone");
            Assert.AreEqual(3, book.Save.items.Count, "nothing is taken when it does not work out");
            Assert.IsTrue(book.RepairWith(bench, new[] { 3 }));
            Assert.AreEqual(1, book.LevelOf(bench));
            Assert.AreEqual(1000, book.Save.money, "no money");
            CollectionAssert.AreEqual(new[] { 1, 2 }, book.Save.items.Select(i => i.id));
            rules.goodsWorth = 0f;
            Assert.IsNull(DMGoodsForWork.Pick(rules, stock, 500), "switched off");
        }

        [Test]
        public void SaveComesBackAndABrokenOneIsSetAside()
        {
            DMWorkshopBook book = NewBook();
            book.FinishRound(true, Loot(700), quest);
            book.Repair(bench);
            DMWorkshopSaveFile.Write(book.Save);
            DMWorkshopSaveFile.Write(book.Save);
            var again = new DMWorkshopBook(rules, DMWorkshopSaveFile.Load());
            Assert.AreEqual(book.Save.money, again.Save.money);
            Assert.AreEqual("찻잔", again.Save.items.Single().name);
            Assert.AreEqual(1, again.LevelOf(bench));

            string path = DMWorkshopSaveFile.FilePath;
            File.WriteAllText(path, "{ \"version\": 99 }");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("could not be read"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("the one before"));
            Assert.AreEqual(book.Save.money, DMWorkshopSaveFile.Load().money, "the one before takes its place");
            Assert.IsTrue(DMSafeFile.TakeNotice(out _), "the player is told");
            string[] kept = Directory.GetFiles(Path.GetDirectoryName(path), Path.GetFileName(path) + ".*.bak");
            Assert.AreEqual(1, kept.Length, "the unreadable file is kept");
            File.Delete(kept[0]);
        }

        class Standing : IDMQuestContext
        {
            public int Reputation { get; set; }
            public int PlayerCount { get; set; } = 1;
            public int Level;
            public int LevelOf(DMFacilityData facility) => Level;
            public DMWorkshopBook Book;
            public int CountOf(DMEquipmentData equipment) => Book != null ? Book.CountOf(equipment) : 0;
        }

        static T Condition<T>(params (string Field, object Value)[] values) where T : DMQuestCondition
        {
            T condition = ScriptableObject.CreateInstance<T>();
            foreach ((string field, object value) in values)
            {
                typeof(T).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(condition, value);
            }
            return condition;
        }

        [Test]
        public void ShelfSellsWhatIsOpenAndPaidFor()
        {
            var lamp = ScriptableObject.CreateInstance<DMEquipmentData>();
            lamp.name = "Lamp";
            lamp.price = 300;
            lamp.most = 2;
            lamp.conditions.Add(Condition<DMFacilityCondition>(("facility", bench), ("level", 1)));
            rules.equipment = ScriptableObject.CreateInstance<DMEquipmentCatalog>();
            rules.equipment.items.Add(lamp);
            var book = new DMWorkshopBook(rules, new DMWorkshopSave());
            book.StartOver();
            var standing = new Standing { Book = book };
            quest.conditions.Add(Condition<DMEquipmentCondition>(("equipment", lamp), ("count", 2)));

            Assert.IsFalse(book.Buy(lamp, standing), "the workbench is still broken");
            standing.Level = 1;
            book.Save.bill = 1;
            Assert.IsFalse(book.Buy(lamp, standing), "not while a bill is open");
            book.Save.bill = 0;
            lamp.forSale = false;
            Assert.IsFalse(book.Buy(lamp, standing), "switched off");
            lamp.forSale = true;
            Assert.IsTrue(book.Buy(lamp, standing));
            Assert.AreEqual(700, book.Save.money);
            Assert.IsFalse(quest.IsOpenTo(standing), "the quest asks for two");
            Assert.IsTrue(book.Buy(lamp, standing));
            Assert.IsTrue(quest.IsOpenTo(standing));
            Assert.IsFalse(book.Buy(lamp, standing), "no more than fit");
            Assert.AreEqual(400, book.Save.money);
            Assert.IsFalse(book.Buy(ScriptableObject.CreateInstance<DMEquipmentData>(), standing), "not from this shelf");

            var loaded = JsonUtility.FromJson<DMWorkshopSave>(JsonUtility.ToJson(book.Save));
            Assert.AreEqual(2, new DMWorkshopBook(rules, loaded).CountOf(lamp), "kept in the save file");
            var old = JsonUtility.FromJson<DMWorkshopSave>("{\"version\":1,\"started\":true}");
            Assert.AreEqual(0, new DMWorkshopBook(rules, old).CountOf(lamp), "a save from before the shelf");
            book.StartOver();
            Assert.AreEqual(0, book.CountOf(lamp), "gone with a full game over");
        }

        [Test]
        public void BoardAlwaysHasAQuestThePlayersCanTake()
        {
            var board = AssetDatabase.LoadAssetAtPath<DMQuestBoardSettings>("Assets/_DreamMovers/Data/Workshop/DMQuestBoard_Default.asset");
            var standing = new Standing();
            var offers = new List<DMSavedOffer>();
            var random = new System.Random(3);
            for (int i = 0; i < 200; i++)
            {
                board.Roll(standing, random, offers);
                Assert.That(offers.Count, Is.InRange(2, 3));
                Assert.AreEqual(offers.Count, offers.Select(o => o.quest).Distinct().Count(), "no two alike");
                Assert.IsTrue(offers.Any(o => board.Find(o.quest).IsOpenTo(standing)));
            }
            DMQuestData deepest = board.Find("DMQuest_DeepestManor");
            Assert.IsFalse(deepest.IsOpenTo(standing));
            standing.Level = 2;
            Assert.IsFalse(deepest.IsOpenTo(standing), "reputation is still missing");
            standing.Reputation = 20;
            Assert.IsTrue(deepest.IsOpenTo(standing));
        }

        static IEnumerator Use(DMStationKind kind, DMFacilityData facility = null)
        {
            DMWorkshopStation station = Object.FindObjectsByType<DMWorkshopStation>(FindObjectsSortMode.None).Single(s => s.Kind == kind && s.Facility == facility);
            yield return Use(station.Interactable);
        }

        static IEnumerator Use(DMInteractable spot)
        {
            Vector3 to = spot.transform.position - spot.Front;
            DMDoll.Local.OwnerTeleport(spot.Front + Vector3.up * 0.05f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            yield return new WaitForSeconds(0.3f);
            Assert.AreSame(spot, DMInteractable.InReach(DMDoll.Local), $"{spot.name} is in reach from its spot");
            DMDoll.Local.ScriptedInput = new DMDollInput { Interact = true };
            yield return null;
            if (DMDoll.Local != null)
            {
                // Not already on the way.
                DMDoll.Local.ScriptedInput = null;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator OneRunThroughTheScenes()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/Workshop.unity", LoadSceneMode.Single);
            yield return null;
            NetworkManager.Singleton.StartHost();
            yield return Until(() => DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null, 30f, "the workshop opens");
            yield return null;
            DMWorkshop workshop = DMWorkshop.Instance;
            DMStationScreens screens = DMStationScreens.Instance;
            Assert.AreEqual(workshop.Rules.startMoney, workshop.Money);
            Assert.That(workshop.Offers.Count, Is.InRange(2, 3));

            // No merchant yet: the window opens nothing.
            yield return Use(DMStationKind.Merchant);
            Assert.IsFalse(DMStationScreens.IsAnyOpen);

            // Bring two antiques, let the merchant come and a bill lie there.
            workshop.DebugBook.FinishRound(true, Loot(4000, 2000), null);
            workshop.DebugBook.Save.merchantDay = true;
            workshop.DebugBook.Save.workshopSeconds = workshop.Rules.merchantArrivesAt;
            workshop.DebugBook.Save.bill = 3000;
            workshop.DebugBook.Save.money = 1000;
            workshop.DebugCommit();
            yield return null;
            Assert.AreEqual(2, Object.FindFirstObjectByType<DMStorageDisplay>().ShownCount, "both lie in the store room");
            Assert.IsFalse(workshop.Depart(0), "the bill comes first");

            yield return Use(DMStationKind.Merchant);
            Assert.IsTrue(screens.Merchant.IsOpen);
            Assert.IsTrue(DMOutGameUI.BlocksGameInput, "the doll waits");
            screens.Merchant.SetSelected(workshop.Items[0].Id, true);
            Assert.IsTrue(screens.Merchant.SellSelected());
            yield return null;
            Assert.AreEqual(5000, workshop.Money);
            Assert.AreEqual(1, workshop.Items.Count);
            screens.Close();
            Assert.IsFalse(DMOutGameUI.BlocksGameInput);

            // Time stands still in a solo pause, then runs out with the window open: it closes by itself.
            System.Reflection.PropertyInfo solo = typeof(DMSession).GetProperty(nameof(DMSession.IsSolo));
            solo.SetValue(null, true);
            DMOutGameUI.Instance.OpenPause();
            yield return null;
            yield return null;
            float clock = workshop.DebugBook.Save.workshopSeconds;
            Assert.Greater(clock, workshop.Rules.merchantArrivesAt, "the clock runs in the workshop");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(clock, workshop.DebugBook.Save.workshopSeconds, "but not while paused alone");
            DMOutGameUI.Instance.Resume();
            // The rest is a room with others in it (an earlier test may have left it solo).
            solo.SetValue(null, false);
            yield return null;
            yield return Use(DMStationKind.Merchant);
            Assert.IsTrue(screens.Merchant.IsOpen);
            workshop.DebugBook.Save.workshopSeconds = workshop.Rules.merchantLeavesAt - 0.1f;
            yield return Until(() => !screens.Merchant.IsOpen, 5f, "the window closes when he leaves");
            Assert.IsFalse(workshop.Status.MerchantHere);

            yield return Use(DMStationKind.Ledger);
            Assert.IsTrue(screens.Panel.Cards[0].Enabled);
            screens.Panel.Page.Press(0);
            yield return null;
            Assert.AreEqual(2000, workshop.Money);
            Assert.AreEqual(0, workshop.Status.Bill);
            screens.Close();

            DMFacilityData workbench = workshop.Rules.facilities[0];
            yield return Use(DMStationKind.Facility, workbench);
            screens.Panel.Page.Press(0);
            yield return null;
            Assert.AreEqual(1, workshop.LevelOf(workbench));
            Assert.AreEqual(2000 - workbench.levels[0].cost, workshop.Money);
            screens.Close();
            yield return Use(DMStationKind.Facility, workshop.Rules.facilities[1]);
            Assert.IsTrue(screens.Panel.IsOpen);
            screens.Close();

            // The people board, and the workshop without it.
            var people = Object.FindAnyObjectByType<DMPeopleBoard>();
            yield return Use(people.Interactable);
            Assert.IsTrue(people.IsOpen && DMStationScreens.IsAnyOpen);
            Object.Destroy(people.gameObject);
            yield return null;
            Assert.IsFalse(DMStationScreens.IsAnyOpen, "taken away while open: nothing is left blocking");

            // The shelf: one thing bought, the best ones still locked behind the workbench.
            List<DMEquipmentData> goods = workshop.Rules.equipment.items;
            // Enough for it, whatever the workbench cost.
            workshop.DebugBook.Save.money = goods[0].price + 100;
            workshop.DebugCommit();
            yield return null;
            int moneyBefore = workshop.Money;
            yield return Use(DMStationKind.Equipment);
            int oldNeedle = goods.FindIndex(g => g.name == "DMEquipment_OldNeedle");
            Assert.AreEqual(1, workshop.CountOf(goods[oldNeedle]), "one old thing of each kind to begin with");
            int Shelf(int item) => ((DMEquipmentPage)screens.Panel.Page).CardOf(item);
            Assert.AreEqual(0, Shelf(oldNeedle), "what they have to begin with is the first thing on it");
            Assert.IsNull(screens.Panel.Cards[Shelf(oldNeedle)].Button, "not for sale");
            Assert.AreEqual(goods.Count(g => g.forSale || workshop.CountOf(g) > 0), screens.Panel.Cards.Count, "everything for sale, and what they have");
            Assert.IsTrue(screens.Panel.Cards.Any(c => !c.Enabled && c.Notes.Any(n => n.StartsWith("!작업장"))), "something needs a better workbench");
            screens.Panel.Page.Press(Shelf(0));
            yield return null;
            Assert.AreEqual(1, workshop.CountOf(goods[0]));
            Assert.AreEqual(moneyBefore - goods[0].price, workshop.Money);

            // Taken along: the first thing (wrapping) and the old needle.
            DMLoadouts loadouts = DMLoadouts.Instance;
            screens.Panel.Page.PressSecond(Shelf(0));
            yield return null;
            Assert.IsTrue(loadouts.Carries(0, 0));
            Assert.AreEqual("내려놓기", screens.Panel.Cards[Shelf(0)].Second);
            screens.Panel.Page.PressSecond(Shelf(0));
            yield return null;
            Assert.IsFalse(loadouts.Carries(0, 0), "put back");
            screens.Panel.Page.PressSecond(Shelf(0));
            screens.Panel.Page.PressSecond(Shelf(oldNeedle));
            screens.Panel.Page.PressSecond(Shelf(goods.FindIndex(g => workshop.CountOf(g) == 0)));
            yield return null;
            Assert.IsTrue(loadouts.Carries(0, 0) && loadouts.Carries(0, oldNeedle) && !loadouts.HasFreeSlot(0));
            Assert.AreEqual(1, loadouts.TakenOf(0));
            screens.Close();

            // Only a quest for two hangs there and one player is left: something else has to turn up.
            workshop.DebugBook.Save.offers.Clear();
            workshop.DebugBook.Save.offers.Add(new DMSavedOffer { quest = "DMQuest_HeavyManor", seed = 1 });
            workshop.DebugCommit();
            Assert.IsFalse(workshop.Depart(0), "not alone");
            workshop.EnterWorkshop();
            Assert.IsTrue(workshop.QuestOf(workshop.Offers[0]).IsOpenTo(workshop));

            // Off to the stained manor: its own tasks and seed.
            int seed = DMTaskSeed.With(workshop.Rules.questBoard.Quests.First(q => q.name == "DMQuest_StainedManor"), DMObjectiveKind.Carry, DMObjectiveKind.Clean);
            workshop.DebugBook.Save.offers[0] = new DMSavedOffer { quest = "DMQuest_StainedManor", seed = seed };
            workshop.DebugCommit();
            yield return Use(DMStationKind.QuestBoard);
            Assert.IsTrue(screens.Panel.Cards[0].Lines.Any(line => line.Value.EndsWith("개")) && screens.Panel.Cards[0].Lines.Any(line => line.Text == "얼룩 지우기" && line.Value.EndsWith("%")), "the board lists the tasks");
            screens.Panel.Page.Press(0);
            yield return null;
            Assert.IsTrue(screens.Panel.Cards[0].IsChosen && !DMRoomFlow.IsChangingScene, "the board only chooses");
            screens.Close();
            yield return Use(Object.FindAnyObjectByType<DMDreamGate>().Interactable);
            yield return Until(() => DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null, 60f, "the quest's dream starts");
            DMQuestData stained = workshop.Rules.questBoard.Find("DMQuest_StainedManor");
            Assert.AreSame(stained, workshop.ActiveQuest);
            Assert.AreEqual(seed, DMGameState.Instance.LevelSeed);
            // The same list the board showed.
            List<DMDreamTask> promised = stained.DrawTasks(seed);
            Assert.AreEqual(promised.Count, DMGameState.Instance.Objectives.Count);
            for (int i = 0; i < promised.Count; i++)
            {
                DMObjectiveProgress line = DMGameState.Instance.Objectives[i];
                Assert.AreEqual(promised[i].Objective.Kind, line.Kind);
                if (promised[i].Item != null)
                {
                    Assert.AreEqual((promised[i].Item.displayName, promised[i].AmountFor(1)), (line.Name.ToString(), line.Target));
                }
            }
            Assert.Greater(DMStainField.Instance.Count, 0);
            Assert.IsTrue(DMValuable.All.Any(v => v is DMMop), "a mop to clean with");
            Assert.IsNotNull(Object.FindFirstObjectByType<DMCleanStation>(), "and a bucket");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }

            // One antique handed over, then the dream wakes: it stays, and the old needle is lost.
            DMValuable item = DMValuable.All.Where(v => v.CanExtract && !(v is DMCottonBall) && !(v is DMMop)).OrderBy(v => v.MassKg).First();
            item.Body.position = DMExtractionZone.Instance.transform.position;
            item.transform.position = item.Body.position;
            yield return Until(() => DMGameState.Instance.CollectedValue > 0, 5f, "it is banked");
            workshop.DebugBook.Save.money = 5000;
            int before = 5000;
            DMGameMode.Instance.SoloGetUp.Left = 0;
            DMDoll.Local.Down();
            yield return Until(() => workshop.LastRound.IsSet, 5f, "the round is settled");
            Assert.IsFalse(workshop.LastRound.Success);
            Assert.AreEqual(1, workshop.LastRound.LootCount);
            Assert.AreEqual(2, workshop.Items.Count, "what was delivered is in the store");
            Assert.AreEqual(1, workshop.CountOf(goods[0]), "what they took comes back");
            Assert.AreEqual(0, workshop.CountOf(goods[oldNeedle]), "a failure costs the tools");
            Assert.AreEqual(1u << oldNeedle, workshop.LastRound.ToolsLost);
            yield return null;
            yield return null;
            Assert.IsTrue(DMResultView.IsShowing);
            Assert.AreEqual(before, workshop.Money, "nothing to pay");
            yield return Until(() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null, 40f, "back in the workshop");
            Assert.AreEqual(1, workshop.CountOf(goods[oldNeedle]), "a free one again: the second dream is ahead");
            Assert.IsFalse(loadouts.Carries(0, oldNeedle), "but nobody has it yet");

            // With a repair fee in the rules, not a coin left and another failure: the run is over, everyone back to the waiting room.
            paid = workshop.Rules;
            paid.repairFee = 800;
            workshop.DebugBook.Save.money = 0;
            workshop.DebugBook.Save.bill = 0;
            workshop.DebugBook.Save.items.Clear();
            workshop.DebugBook.Save.offers[0] = new DMSavedOffer { quest = "DMQuest_QuietManor", seed = 535117761 };
            workshop.DebugCommit();
            yield return null;
            Assert.IsTrue(workshop.Depart(0));
            yield return Until(() => DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null, 60f, "the next dream starts");
            DMGameMode.Instance.SoloGetUp.Left = 0;
            DMDoll.Local.Down();
            yield return Until(() => workshop.LastRound.IsSet, 5f, "settled again");
            Assert.AreEqual(DMGameOverReason.RepairFee, workshop.LastRound.GameOver);
            yield return Until(() => SceneManager.GetActiveScene().name == DMRoomFlow.WaitingRoomScene && DMRoomFlow.InWaitingRoom && DMDoll.Local != null, 40f, "back in the waiting room");
            Assert.IsFalse(workshop.IsOpen);
            Assert.IsFalse(DMWorkshopSaveFile.Load().started, "a new run begins next time");
        }
    }
}
#endif
