using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>What the player fills in before a room: the nickname on the main menu and the choices for a new room.</summary>
    public class DMRoomForms
    {
        readonly TextField nickname;
        readonly DropdownField maxPlayers;
        readonly DropdownField visibility;
        readonly Toggle joinDuringRound;
        readonly Toggle voiceMimic;

        public int Players => maxPlayers != null && maxPlayers.index >= 0 ? maxPlayers.index + 2 : DMSession.MaxRoomSize;
        public bool InviteOnly => visibility != null && visibility.index == 1;
        public bool JoinDuringRound => joinDuringRound != null && joinDuringRound.value;
        public bool VoiceMimic => voiceMimic != null && voiceMimic.value;

        public DMRoomForms(VisualElement menu, VisualElement createRoom)
        {
            nickname = menu?.Q<TextField>("nickname");
            if (nickname != null)
            {
                nickname.maxLength = DMSettings.MaxNicknameLength;
                nickname.RegisterCallback<FocusOutEvent>(_ => SaveNickname());
            }
            maxPlayers = createRoom?.Q<DropdownField>("max-players");
            if (maxPlayers != null)
            {
                // Two or more: playing alone is its own button.
                maxPlayers.choices = Enumerable.Range(2, DMSession.MaxRoomSize - 1).Select(n => DMText.With($"{n}명")).ToList();
                maxPlayers.index = maxPlayers.choices.Count - 1;
            }
            visibility = createRoom?.Q<DropdownField>("visibility");
            if (visibility != null)
            {
                visibility.choices = new List<string> { DMText.Of("친구만"), DMText.Of("초대만") };
                visibility.index = 0;
            }
            joinDuringRound = createRoom?.Q<Toggle>("join-during-round");
            voiceMimic = createRoom?.Q<Toggle>("voice-mimic");
        }

        public void ShowNickname()
        {
            nickname?.SetValueWithoutNotify(DMSettings.Current.EnsureNickname());
        }

        public void SaveNickname()
        {
            if (nickname == null)
            {
                return;
            }
            DMSettings settings = DMSettings.Current;
            string name = DMSettings.CleanNickname(nickname.value);
            if (string.IsNullOrEmpty(name))
            {
                // Empty is not allowed: keep the old one.
                ShowNickname();
                return;
            }
            if (name != settings.nickname)
            {
                settings.nickname = name;
                settings.Save();
            }
            nickname.SetValueWithoutNotify(name);
        }
    }
}
