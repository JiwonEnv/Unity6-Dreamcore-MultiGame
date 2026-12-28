using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Part: before the first dream, a mark on the equipment shelf where the old tools wait, until this player took something
    /// along. Sits next to a UIDocument with a "rescue-marks" layer (UI_Friends.uxml); without this component there is no
    /// mark. Switch: <see cref="DMWorkshopRules.pointsToOldTools"/>.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class DMOldToolsGuide : MonoBehaviour
    {
        DMSpotMark mark;
        DMWorkshopStation shelf;

        public static DMOldToolsGuide Instance { get; private set; }

        public bool IsShown { get; private set; }

        void OnEnable()
        {
            Instance = this;
            mark = new DMSpotMark();
            mark.AddToClassList("point--rescue");
            mark.Hide();
            GetComponent<UIDocument>().rootVisualElement.Q("rescue-marks").Add(mark);
        }

        void OnDisable()
        {
            mark.RemoveFromHierarchy();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // After the camera has moved.
        void LateUpdate()
        {
            Camera view = DMViewCamera.Instance != null ? DMViewCamera.Instance.Camera : null;
            IsShown = NeedsTools() && IsFree() && view != null && view.enabled && mark.panel != null && FindShelf() && DMInteractable.InReach(DMDoll.Local) != shelf.Interactable;
            if (IsShown)
            {
                mark.Show(DMText.Of("장비 선반"), DMText.Of("낡은 도구"), shelf.transform.position, view);
            }
            else
            {
                mark.Hide();
            }
        }

        /// <summary>The first dream is still ahead, something lies there to take, and this player has nothing yet.</summary>
        static bool NeedsTools()
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            if (workshop == null || !workshop.IsOpen || !DMRoomFlow.InWorkshop || !workshop.Rules.pointsToOldTools || workshop.Status.RoundsPlayed > 0
                || workshop.Rules.equipment == null || DMLoadouts.Instance == null || DMDoll.Local == null)
            {
                return false;
            }
            ulong me = DMDoll.Local.OwnerClientId;
            bool any = false;
            for (int i = 0; i < workshop.Rules.equipment.items.Count; i++)
            {
                if (DMLoadouts.Instance.Carries(me, i))
                {
                    return false;
                }
                any |= DMLoadouts.Instance.CanTake(me, i);
            }
            return any;
        }

        /// <summary>Nothing is in front of the workshop, and no message stands where the mark may be: that one is read first.</summary>
        static bool IsFree() => !DMStationScreens.IsAnyOpen && !DMPrompts.IsMessageUp && !DMOutGameUI.CoversScreen
            && (DMOutGameUI.Instance == null || DMOutGameUI.Instance.Current == DMOutGameScreen.None);

        bool FindShelf()
        {
            if (shelf == null)
            {
                foreach (DMWorkshopStation station in FindObjectsByType<DMWorkshopStation>(FindObjectsSortMode.None))
                {
                    if (station.Kind == DMStationKind.Equipment)
                    {
                        shelf = station;
                    }
                }
            }
            return shelf != null;
        }
    }
}
