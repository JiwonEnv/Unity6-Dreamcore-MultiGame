using System.Collections;
using System.Linq;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The workshop: every station and its screen, the store, the shelf, the dealer and a facility.</summary>
    public class DMPlaythroughWorkshop : DMPlaythroughPart
    {
        public DMPlaythroughWorkshop(DMPlaythrough playthrough) : base(playthrough)
        {
        }

        /// <summary>The dream that was just won is sewn on the quilt while the doll looks on.</summary>
        public IEnumerator NewPatch()
        {
            var wall = Object.FindAnyObjectByType<DMPatchworkWall>();
            Vector3 middle = wall.transform.position;
            DMDoll.Local.OwnerTeleport(new Vector3(middle.x - 1f, DMDoll.Local.transform.position.y, middle.z - 3f), 0f);
            DMDoll.Local.OwnerSetPitch(-24f);
            Check(wall.ShownCount == 0, "the_new_patch_is_not_sewn_yet");
            yield return new WaitForSeconds(DMWorkshop.Instance.Rules.Quilt.waitSeconds + DMWorkshop.Instance.Rules.Quilt.sewSeconds * 0.2f);
            yield return Capture("patch_half_sewn");
            yield return WaitFor(() => wall.ShownCount == 1, 10f);
            Check(wall.ShownCount == 1, "the_new_patch_is_sewn");
            yield return Capture("patch_sewn");
            DMDoll.Local.OwnerSetPitch(0f);
        }

        public IEnumerator EnterWorkshop()
        {
            yield return WaitFor(() => DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null, 60f);
            Check(DMDoll.Local != null && DMRoomFlow.InWorkshop == DMRoomFlowSettings.Current.soloSkipsWaitingRoom, "first_place");
            if (DMDoll.Local == null)
            {
                yield break;
            }
            if (!DMRoomFlow.InWorkshop)
            {
                yield return new WaitForSecondsRealtime(1f);
                yield return Capture("waiting_room");
                DMDoll.Local.ServerInteract();
            }
            yield return WaitFor(WorkshopReady, 60f);
            Check(WorkshopReady(), "workshop");
        }

        public IEnumerator BackToWorkshop(string name)
        {
            yield return WaitFor(WorkshopReady, 40f);
            Check(WorkshopReady(), "back_in_workshop_" + name);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("workshop_" + name);
        }

        /// <summary>Every station of the workshop: its prompt from the spot in front of it, then its screen.</summary>
        public IEnumerator LookAround()
        {
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("workshop");
            yield return WaitFor(() => DMOldToolsGuide.Instance.IsShown, 15f);
            Check(DMOldToolsGuide.Instance.IsShown, "old_tools_are_pointed_out");
            yield return Capture("old_tools_mark");
            foreach (DMWorkshopStation station in Object.FindObjectsByType<DMWorkshopStation>(FindObjectsSortMode.InstanceID))
            {
                string name = station.Facility != null ? station.Facility.name : station.Kind.ToString();
                yield return StandAt(station);
                yield return Capture("at_" + name);
                if (station.Kind == DMStationKind.Merchant)
                {
                    continue;
                }
                yield return Press();
                Check(DMStationScreens.Instance.Panel.IsOpen, "opens_" + name);
                yield return Capture("screen_" + name);
                DMStationScreens.Instance.Close();
            }
            yield return StandAt(Object.FindAnyObjectByType<DMDreamGate>().Interactable);
            yield return Capture("at_gate");
            var mirror = Object.FindAnyObjectByType<DMCollectionMirror>();
            yield return StandAt(mirror.Interactable);
            yield return Capture("at_mirror");
            // Up at its sign: the line around it goes around it alone, not over the wall.
            DMDoll.Local.OwnerSetPitch(-30f);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("up_at_mirror");
            DMDoll.Local.OwnerSetPitch(0f);
            yield return Press();
            Check(mirror.IsOpen, "opens_mirror");
            yield return Capture("screen_mirror");
            DMStationScreens.Instance.Close();
            var notebook = Object.FindAnyObjectByType<DMMonsterStand>();
            yield return StandAt(notebook.Interactable);
            yield return Capture("at_notebook");
            yield return Press();
            Check(notebook.IsOpen, "opens_notebook");
            yield return Capture("screen_notebook");
            DMStationScreens.Instance.Close();
        }

        public IEnumerator CaptureStore()
        {
            DMStorageDisplay store = Object.FindFirstObjectByType<DMStorageDisplay>();
            Check(store.ShownCount == DMWorkshop.Instance.Items.Count, "store_shows_every_item");
            DMDoll.Local.OwnerTeleport(store.transform.position + new Vector3(0.6f, 0.05f, -2.4f), -10f);
            DMDoll.Local.OwnerSetPitch(25f);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("store_room");
        }

        /// <summary>A lamp and a cart from the shelf, with its own buttons.</summary>
        public IEnumerator TakeAlong()
        {
            AddToStock(Gear<DMLampEffect>());
            AddToStock(Gear<DMCartEffect>());
            yield return StandAt(Object.FindObjectsByType<DMWorkshopStation>(FindObjectsSortMode.InstanceID).First(s => s.Kind == DMStationKind.Equipment));
            yield return Press();
            DMStationScreens.Instance.Panel.Page.PressSecond(Shelf(Gear<DMLampEffect>()));
            DMStationScreens.Instance.Panel.Page.PressSecond(Shelf(Gear<DMCartEffect>()));
            yield return new WaitForSecondsRealtime(0.3f);
            Check(DMDoll.Local.Equipment.Find<DMLampEffect>() != null && DMDoll.Local.Equipment.Find<DMCartEffect>() != null, "take_equipment_along");
            yield return Capture("equipment_taken");
            DMStationScreens.Instance.Close();
        }

        static int Shelf(int item) => ((DMEquipmentPage)DMStationScreens.Instance.Panel.Page).CardOf(item);

        public IEnumerator SellAndRepair()
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            Check(workshop.Status.MerchantHere, "merchant_comes_after_two_rounds");
            DMWorkshopStation[] stations = Object.FindObjectsByType<DMWorkshopStation>(FindObjectsSortMode.InstanceID);
            DMWorkshopStation window = stations.First(s => s.Kind == DMStationKind.Merchant);
            yield return StandAt(window);
            yield return Capture("merchant_at_the_window");
            yield return Press();
            DMMerchantView view = DMStationScreens.Instance.Merchant;
            Check(view.IsOpen, "merchant_screen");
            foreach (DMMerchantItem item in workshop.Items)
            {
                view.SetSelected(item.Id, true);
            }
            yield return null;
            yield return Capture("merchant_screen");
            int before = workshop.Money;
            int price = view.SelectedTotal;
            view.SellSelected();
            yield return new WaitForSecondsRealtime(0.3f);
            Check(workshop.Money == before + price && workshop.Items.Count == 0, "sell_everything", $"{before} + {price} = {workshop.Money}");
            yield return Capture("merchant_sold");
            DMStationScreens.Instance.Close();

            // Enough for one repair and the bill, whatever the antiques brought.
            workshop.DebugBook.Save.money = Mathf.Max(workshop.Money, 6000);
            workshop.DebugCommit();
            DMWorkshopStation dispatch = stations.First(s => s.Kind == DMStationKind.Facility && s.Facility == workshop.Rules.facilities[1]);
            yield return StandAt(dispatch);
            yield return Press();
            DMStationScreens.Instance.Panel.Page.Press(0);
            yield return new WaitForSecondsRealtime(0.3f);
            Check(workshop.LevelOf(dispatch.Facility) == 1, "repair");
            yield return Capture("repaired");
            DMStationScreens.Instance.Close();
        }
    }
}
