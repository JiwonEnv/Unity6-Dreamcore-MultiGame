using System.Text;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The corner of the screen that belongs to playing together, in the waiting room and in dreams: who is speaking, the
    /// number of people, and the bad connection notice. On the GameState prefab; layout UI_Friends.uxml, elements by name.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DMFriendsHud : MonoBehaviour
    {
        const float RefreshSeconds = 0.1f;

        readonly StringBuilder text = new StringBuilder();
        VisualElement root;
        VisualElement speakers;
        Label speakerNames;
        VisualElement roomBar;
        Label roomCount;
        VisualElement notice;
        Label noticeText;
        float nextRefresh;

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.style.unityFontDefinition = FontDefinition.FromFont(DMHud.KoreanFont);
            root.pickingMode = PickingMode.Ignore;
            root.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            speakers = root.Q("speakers");
            speakerNames = root.Q<Label>("speaker-names");
            roomBar = root.Q("room-bar");
            roomCount = root.Q<Label>("room-count");
            notice = root.Q("notice");
            noticeText = root.Q<Label>("notice-text");
            speakers.style.display = DisplayStyle.None;
            notice.style.display = DisplayStyle.None;
            roomBar.style.display = DisplayStyle.None;
        }

        void Update()
        {
            if (Time.unscaledTime < nextRefresh)
            {
                return;
            }
            nextRefresh = Time.unscaledTime + RefreshSeconds;
            bool menu = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current != DMOutGameScreen.None;
            string names = menu ? string.Empty : Speakers();
            Show(speakers, speakerNames, names);
            Show(roomBar, roomCount, menu || DMSession.IsSolo || !DMSettings.Current.showRoomBar ? null : RoomCount());
            Show(notice, noticeText, DMConnectionWatch.Instance != null ? DMConnectionWatch.Instance.Notice : null);
        }

        static string RoomCount()
        {
            DMGameState state = DMGameState.Instance;
            return state == null ? null : $"인원 {state.Players.Count}/{state.RoomSize}";
        }

        string Speakers()
        {
            DMVoiceChat voice = DMVoiceChat.Instance;
            DMGameState state = DMGameState.Instance;
            text.Clear();
            if (voice == null || !voice.IsOn || state == null)
            {
                return string.Empty;
            }
            for (int i = 0; i < state.Players.Count; i++)
            {
                DMPlayerEntry entry = state.Players[i];
                if (voice.IsSpeaking(entry.ClientId))
                {
                    text.Append(text.Length > 0 ? "\n" : string.Empty).Append(entry.Name.ToString());
                    if (entry.ClientId == NetworkManager.Singleton.LocalClientId)
                    {
                        text.Append(" (나)");
                    }
                }
            }
            return text.ToString();
        }

        static void Show(VisualElement box, Label label, string words)
        {
            bool visible = !string.IsNullOrEmpty(words);
            box.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (visible && label.text != words)
            {
                label.text = words;
            }
        }
    }
}
