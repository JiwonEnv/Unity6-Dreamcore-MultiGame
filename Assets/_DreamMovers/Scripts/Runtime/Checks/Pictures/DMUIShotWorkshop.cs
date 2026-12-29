using System.Collections;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Pictures of the workshop's screens.</summary>
    public class DMUIShotWorkshop : DMUIShotPart
    {
        public DMUIShotWorkshop(DMUIShots uishots) : base(uishots)
        {
        }

        /// <summary>The balls of yarn on their tray, and the basket with a record over it.</summary>
        public IEnumerator Toys()
        {
            var shelf = Object.FindAnyObjectByType<DMToyShelf>();
            var basket = Object.FindAnyObjectByType<DMToyBasket>();
            DMToy toy = DMValuable.All.OfType<DMToy>().FirstOrDefault();
            if (shelf == null || basket == null || toy == null)
            {
                yield break;
            }
            DMDoll doll = DMDoll.Local;
            Vector3 before = doll.transform.position;
            float facing = doll.transform.eulerAngles.y;
            doll.OwnerTeleport(new Vector3(shelf.transform.position.x, before.y, shelf.transform.position.z + 1.4f), 180f);
            yield return Capture("10b_toys");
            DMTossBoard.Instance.ServerScore(doll.OwnerClientId, 5.2f, toy.Settings);
            doll.OwnerTeleport(new Vector3(basket.transform.position.x - 3f, before.y, basket.transform.position.z - 1f), 75f);
            yield return Capture("10b_basket");
            toy.ServerPlace(doll.EyePosition + doll.transform.forward, Quaternion.identity);
            doll.Grab.ServerHold(toy);
            yield return Capture("10b_toy_held");
            doll.Grab.ServerDropHeld();
            doll.OwnerTeleport(before, facing);
        }

        /// <summary>The quilt bare, and mostly full with every patch there is.</summary>
        public IEnumerator Quilt()
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            var wall = Object.FindAnyObjectByType<DMPatchworkWall>();
            DMPatchworkSettings settings = workshop.Rules.Quilt;
            if (wall == null || settings == null)
            {
                yield break;
            }
            DMDoll doll = DMDoll.Local;
            Vector3 before = doll.transform.position;
            float facing = doll.transform.eulerAngles.y;
            Vector3 middle = wall.transform.position;
            doll.OwnerTeleport(new Vector3(middle.x, before.y, middle.z - 3.6f), 0f);
            doll.OwnerSetPitch(-20f);
            yield return Capture("10b_quilt_bare");
            var quests = workshop.Rules.questBoard.Quests;
            var strengths = workshop.Rules.strengths.strengths;
            for (int i = 0; i < settings.Most * 2 / 3; i++)
            {
                workshop.DebugBook.Save.patches.Add(new DMSavedPatch { quest = quests[i * 7 % 11 % quests.Count].name, strength = strengths[i * 5 % 7 % strengths.Count].name });
            }
            workshop.DebugCommit();
            yield return Capture("10b_quilt");
            workshop.DebugBook.Save.patches.Clear();
            doll.OwnerSetPitch(0f);
            workshop.DebugCommit();
            doll.OwnerTeleport(before, facing);
        }

        /// <summary>Both facilities, broken and at every level. The levels are put back.</summary>
        public IEnumerator Repairs()
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            DMDoll doll = DMDoll.Local;
            Vector3 before = doll.transform.position;
            float facing = doll.transform.eulerAngles.y;
            foreach (DMFacilityData facility in workshop.Rules.facilities)
            {
                DMWorkshopStation station = Object.FindObjectsByType<DMWorkshopStation>(FindObjectsSortMode.None).First(s => s.Facility == facility);
                // The workbench and the wall beside it; the dispatch machine whole, from the hall.
                bool bench = facility == workshop.Rules.facilities[0];
                Vector3 look = station.transform.forward;
                doll.OwnerTeleport(new Vector3(station.transform.position.x, before.y, station.transform.position.z) + look * (bench ? 3.4f : 5.5f), Quaternion.LookRotation(-look).eulerAngles.y + (bench ? 35f : 0f));
                for (int level = 0; level <= facility.levels.Count; level++)
                {
                    if (level > 0)
                    {
                        workshop.DebugBook.Save.money = facility.levels[level - 1].cost;
                        workshop.DebugBook.Repair(facility);
                        workshop.DebugCommit();
                        yield return new WaitForSecondsRealtime(0.6f);
                    }
                    yield return Capture($"10b_{facility.name}_{level}");
                }
            }
            workshop.DebugBook.Save.facilities.Clear();
            workshop.DebugBook.Save.money = 0;
            workshop.DebugCommit();
            doll.OwnerTeleport(before, facing);
        }

        /// <summary>The workshop's screens, with everything on them the first days bring.</summary>
        public IEnumerator Stations()
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            DMStationScreens screens = DMStationScreens.Instance;
            DMDreamWeatherSet.Forced = LongestWeather.name;
            DMFavorSet.Forced = LongestFavor.name;
            workshop.NextStrength();
            yield return Page(new DMQuestBoardPage(workshop), "10c_quests");
            yield return Wishes(workshop);
            DMDreamWeatherSet.Forced = "none";
            // Not only zeros in the records.
            foreach (DMTally tally in System.Enum.GetValues(typeof(DMTally)))
            {
                DMCollection.Save.Count(tally, 128);
            }
            DMCollection.Save.mostBrought = 12400;
            DMCollection.Save.longestStreak = 12;
            DMCollection.Save.furthestToss = 7.4f;
            yield return Page(new DMLedgerPage(workshop, () => { }, () => { }), "10d_ledger");
            DMAntiqueBook.Brought(workshop.Rules, DMAntiqueBook.All(workshop.Rules).Where((_, i) => i % 3 != 2)
                .Select(a => new DMMerchantItem(0, a.displayName, a.value, a.value, 0, 3)));
            yield return Page(new DMAntiquePage(workshop, () => { }), "10d_antiques");
            if (workshop.Rules.equipment != null)
            {
                yield return Page(new DMEquipmentPage(workshop), "10e_equipment");
            }
            DMWorkshopStation facility = Object.FindObjectsByType<DMWorkshopStation>(FindObjectsSortMode.None).FirstOrDefault(s => s.Facility != null);
            if (facility != null)
            {
                // Too little money, but enough in the store room.
                DMWorkshopSave kept = workshop.DebugBook.Save;
                for (int i = 0; i < 3; i++)
                {
                    kept.items.Add(new DMStoredItem { id = kept.nextItemId++, name = i % 2 == 0 ? "크리스탈 쿠페 잔" : "도자기 광대 인형", size = Vector3.one * 0.3f, massKg = 1f, fullValue = 1200, remaining = 780, cracks = 1, maxCracks = 3 });
                }
                workshop.DebugCommit();
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Page(new DMFacilityPage(workshop, facility.Facility), "10f_facility");
                kept.items.Clear();
                workshop.DebugCommit();
            }
            yield return Collection();
            yield return Notebook();
            var pad = new DMPadCheck();
            screens.Panel.Open(new DMQuestBoardPage(workshop));
            yield return pad.Station();
            Report(pad.Problems);
            // The dealer's carriage with all it can hold.
            DMCosmeticExchange.Luck = 100f;
            DMWorkshopSave save = workshop.DebugBook.Save;
            save.money = 1000;
            save.merchantDay = true;
            for (int i = 0; i < 9; i++)
            {
                save.items.Add(new DMStoredItem { id = save.nextItemId++, name = i % 2 == 0 ? "크리스탈 쿠페 잔" : "도자기 광대 인형", size = Vector3.one * 0.3f, massKg = 1f, fullValue = 1200, remaining = i % 3 == 0 ? 1200 : 780, cracks = i % 3, maxCracks = 3 });
            }
            workshop.DebugCommit();
            yield return new WaitForSecondsRealtime(0.5f);
            screens.Merchant.Open(workshop, workshop);
            yield return Capture("10g_merchant");
            screens.Merchant.Close();
            DMCosmeticExchange.Luck = 0f;
            save.items.Clear();
            save.merchantDay = false;
            workshop.DebugCommit();
        }

        /// <summary>The mirror with some things owned and worn, the challenges, and the note for a new one.</summary>
        IEnumerator Collection()
        {
            var mirror = Object.FindAnyObjectByType<DMCollectionMirror>();
            var note = Object.FindAnyObjectByType<DMCollectionNote>();
            DMCosmeticDatabase all = DMCosmeticDatabase.Current;
            DMCollection.Add(all.cosmetics[0], DMCosmeticWay.Dream);
            yield return new WaitUntil(() => note.IsShowing);
            yield return new WaitForSecondsRealtime(0.2f);
            yield return Capture("10k_new_cosmetic");
            // The others quietly, without a note for each.
            for (int i = 2; i < all.cosmetics.Count; i += 2)
            {
                DMCollection.Save.owned.Add(all.cosmetics[i].name);
            }
            yield return new WaitUntil(() => !note.IsShowing);
            DMStationScreens.Instance.Open(mirror);
            foreach (DMCosmetic cosmetic in all.cosmetics.Where(DMCollection.Has))
            {
                mirror.Page.Press(cosmetic);
            }
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("10l_collection");
            mirror.Page.ShowTab(all.slots.Count);
            yield return Capture("10m_challenges");
            DMStationScreens.Instance.Close();
        }

        /// <summary>The monster notebook: nothing met, then everything it can hold on one page and a shadow beside it.</summary>
        IEnumerator Notebook()
        {
            var stand = Object.FindAnyObjectByType<DMMonsterStand>();
            DMStationScreens.Instance.Open(stand);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("10p_notebook_empty");
            DMStationScreens.Instance.Close();
            DMMonsterPage page = DMMonsterPages.Current.pages[0];
            DMMonsterBook.CaughtBy(page, DMCaughtWhy.SeenCarrying);
            DMMonsterBook.CaughtBy(page, DMCaughtWhy.TooClose);
            DMMonsterBook.DroveOff(page);
            DMStationScreens.Instance.Open(stand);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("10q_notebook");
            DMStationScreens.Instance.Close();
        }

        /// <summary>Three friends with the longest names, all for the same quest.</summary>
        IEnumerator Wishes(DMWorkshop workshop)
        {
            var players = DMGameState.Instance.Players;
            for (ulong friend = 901; friend <= 903; friend++)
            {
                players.Add(new DMPlayerEntry { ClientId = friend, Name = "이름이열두글자나되는친구" });
                DMQuestWishes.Instance.ServerToggle(friend, workshop.Offers[0]);
            }
            yield return Page(new DMQuestBoardPage(workshop), "10c_wishes");
            DMQuestChoice.Instance.Choose(0);
            yield return Page(new DMQuestBoardPage(workshop), "10c_chosen");
            yield return Capture("10c_chosen_hud");
            DMDeparture.Instance.Begin(0);
            yield return Capture("10c_leaving");
            DMDeparture.Instance.Cancel();
            DMQuestChoice.Instance.Clear();
            while (players.Count > 1)
            {
                players.RemoveAt(players.Count - 1);
            }
        }

        IEnumerator Page(IDMStationPage page, string name)
        {
            DMStationScreens.Instance.Panel.Open(page);
            yield return Capture(name);
            DMStationScreens.Instance.Panel.Close();
        }
    }
}
