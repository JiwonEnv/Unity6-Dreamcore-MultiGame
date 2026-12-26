using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The people in the room, on the pause screen: name, clothes, what they are doing, ping, who is
    /// speaking, their own volume and mute, and for the host a button to send them away. A free place can invite a friend.
    /// The rows are the "participant-0..3" copies of UI_Participant.uxml in the screen's layout.
    /// </summary>
    public class DMParticipantList
    {
        class Row
        {
            public VisualElement Root;
            public VisualElement Person;
            public Button Empty;
            public VisualElement Speaking;
            public Label Icon;
            public Label State;
            public Label Name;
            public Label Ping;
            public VisualElement Voice;
            public SliderInt Volume;
            public Toggle Mute;
            public Button Kick;
            public ulong ClientId;
        }

        /// <summary>Checks: list the people even when playing alone.</summary>
        public static bool Forced { get; set; }

        /// <summary>Unseen but keeping its place, so that the pings stay in one column (on a narrow screen it makes way).</summary>
        const string NotForMe = "participant-away";
        const float RefreshSeconds = 0.2f;

        readonly Row[] rows = new Row[DMSession.MaxRoomSize];
        float nextRefresh;
        readonly VisualElement whole;
        readonly Label title;
        bool changed;

        public DMParticipantList(VisualElement root, System.Action<ulong, string> askKick)
        {
            whole = root.Q("people");
            title = root.Q<Label>("people-title");
            for (int i = 0; i < rows.Length; i++)
            {
                VisualElement found = root.Q($"participant-{i}");
                if (found == null)
                {
                    Debug.LogWarning($"[DreamMovers] 'participant-{i}' is missing from the layout");
                    continue;
                }
                var row = new Row
                {
                    Root = found,
                    Person = found.Q("person"),
                    Empty = found.Q<Button>("empty"),
                    Speaking = found.Q("speaking"),
                    Icon = found.Q<Label>("icon"),
                    State = found.Q<Label>("state"),
                    Name = found.Q<Label>("name"),
                    Ping = found.Q<Label>("ping"),
                    Voice = found.Q("voice"),
                    Volume = found.Q<SliderInt>("volume"),
                    Mute = found.Q<Toggle>("mute"),
                    Kick = found.Q<Button>("kick"),
                };
                rows[i] = row;
                row.Volume.RegisterValueChangedCallback(e =>
                {
                    PersonOf(row).volume = e.newValue / 100f;
                    changed = true;
                });
                row.Mute.RegisterValueChangedCallback(e =>
                {
                    PersonOf(row).muted = e.newValue;
                    changed = true;
                });
                row.Empty.clicked += DMSteamLobby.OpenInvite;
                row.Kick.clicked += () => askKick(row.ClientId, row.Name.text);
            }
        }

        static DMVoicePerson PersonOf(Row row) => DMSettings.Current.PersonFor(DMVoiceChat.PersonOf(row.ClientId));

        /// <summary>Every frame while its screen is up.</summary>
        public void Tick()
        {
            if (Time.unscaledTime >= nextRefresh)
            {
                Refresh();
            }
        }

        /// <summary>Its screen closed: keep the volumes that were changed on it.</summary>
        public void SaveChanges()
        {
            if (changed)
            {
                changed = false;
                DMSettings.Current.Save();
            }
        }

        public void Refresh()
        {
            nextRefresh = Time.unscaledTime + RefreshSeconds;
            DMGameState state = DMGameState.Instance;
            NetworkManager net = NetworkManager.Singleton;
            // Alone there is nobody to list.
            whole.style.display = DMSession.IsSolo && !Forced ? DisplayStyle.None : DisplayStyle.Flex;
            if (state != null)
            {
                title.text = DMText.With($"방에 있는 사람 {state.Players.Count}/{state.RoomSize}");
            }
            for (int i = 0; i < rows.Length; i++)
            {
                Row row = rows[i];
                if (row == null)
                {
                    continue;
                }
                bool used = state != null && net != null && i < state.Players.Count;
                bool free = !used && state != null && i < state.RoomSize;
                row.Root.style.display = used || free ? DisplayStyle.Flex : DisplayStyle.None;
                row.Person.style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                row.Empty.style.display = free ? DisplayStyle.Flex : DisplayStyle.None;
                row.Empty.SetEnabled(DMSteamLobby.CanInvite);
                if (used)
                {
                    Fill(row, state.Players[i], net);
                }
            }
        }

        static string StateOf(DMPlayerEntry entry)
        {
            if (DMCottonBall.ForClient(entry.ClientId) != null)
            {
                return DMText.Of("솜뭉치");
            }
            return DMRoomFlow.InWorkshop ? DMText.Of("공방") : DMRoomFlow.InWaitingRoom ? DMText.Of("대기실") : DMText.Of("꿈속");
        }

        static void Fill(Row row, DMPlayerEntry entry, NetworkManager net)
        {
            row.ClientId = entry.ClientId;
            bool host = entry.ClientId == NetworkManager.ServerClientId;
            bool me = entry.ClientId == net.LocalClientId;
            string costume = DMWardrobeData.Current.CostumeName(entry.Look);
            row.Icon.text = costume.Substring(0, 1);
            row.State.text = $"{costume} · {StateOf(entry)}";
            row.Name.text = $"{entry.Name}{(host ? DMText.Of(" (방장)") : "")}{(me ? DMText.Of(" (나)") : "")}";

            DMConnectionWatch watch = DMConnectionWatch.Instance;
            int ping = 0;
            bool known = watch != null && watch.TryGetPing(entry.ClientId, out ping);
            row.Ping.text = known ? $"{ping}ms" : string.Empty;
            row.Ping.EnableInClassList("ping--bad", known && watch.Settings != null && ping > watch.Settings.badPing);

            DMVoiceChat voice = DMVoiceChat.Instance;
            bool hasVoice = voice != null && voice.IsOn;
            row.Speaking.EnableInClassList("speaking--on", hasVoice && voice.IsSpeaking(entry.ClientId));
            row.Voice.style.display = hasVoice ? StyleKeyword.Null : DisplayStyle.None;
            row.Voice.EnableInClassList(NotForMe, me);
            if (hasVoice && !me)
            {
                DMSettings settings = DMSettings.Current;
                string person = DMVoiceChat.PersonOf(entry.ClientId);
                row.Volume.SetValueWithoutNotify(Mathf.RoundToInt(settings.SavedVolumeOf(person) * 100f));
                row.Mute.SetValueWithoutNotify(settings.IsMuted(person));
            }
            row.Kick.style.display = net.IsServer ? StyleKeyword.Null : DisplayStyle.None;
            row.Kick.EnableInClassList(NotForMe, me);
        }
    }
}
