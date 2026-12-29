using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>"3초 뒤 출발" at the top of every screen in the workshop, over open stations too (UI_Departure.uxml).</summary>
    [RequireComponent(typeof(UIDocument))]
    public class DMDepartureView : MonoBehaviour
    {
        VisualElement root;
        Label time;
        Label quest;
        Label cancel;
        int shown;

        void Awake()
        {
            root = DMScreenScale.Attach(GetComponent<UIDocument>());
            root.pickingMode = PickingMode.Ignore;
            time = root.Q<Label>("departure-time");
            quest = root.Q<Label>("departure-quest");
            cancel = root.Q<Label>("departure-cancel");
            root.style.display = DisplayStyle.None;
        }

        void Update()
        {
            DMDeparture departure = DMDeparture.Instance;
            DMWorkshop workshop = DMWorkshop.Instance;
            int seconds = departure != null && workshop != null && departure.IsCounting && !DMOutGameUI.CoversScreen ? Mathf.CeilToInt(departure.SecondsLeft) : 0;
            // Not over a station that has nothing to do with it.
            DisplayStyle hint = seconds > 0 && workshop.IsServer && !DMStationScreens.IsAnyOpen ? DisplayStyle.Flex : DisplayStyle.None;
            if (cancel.style.display != hint)
            {
                cancel.style.display = hint;
            }
            if (seconds == shown)
            {
                return;
            }
            if (seconds > 0)
            {
                DMSounds.Play(DMSoundCue.Click);
                time.text = DMText.With($"{seconds}초 뒤 출발");
                DMQuestData going = workshop.QuestOf(departure.Offer);
                quest.text = going != null ? DMText.Of(going.displayName) : string.Empty;
            }
            shown = seconds;
            root.style.display = seconds > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
