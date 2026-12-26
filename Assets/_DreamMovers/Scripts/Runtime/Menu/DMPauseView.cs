using System;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>The pause screen (UI_Pause.uxml): the people in the room, what the monsters have learned, the list of keys and whether time stands still.</summary>
    public class DMPauseView
    {
        readonly VisualElement root;
        readonly Label keys;
        readonly DMParticipantList participants;
        readonly DMLearnedList learned;

        public DMPauseView(VisualElement root, Action<ulong, string> askKick)
        {
            this.root = root;
            keys = root.Q<Label>("keys");
            participants = new DMParticipantList(root, askKick);
            learned = new DMLearnedList(root);
            DMScreenKit.OnClick(root, "show-keys", ToggleKeys);
        }

        public void Open()
        {
            if (keys != null)
            {
                keys.text = DMControls.Summary();
                DMScreenKit.SetVisible(keys, false);
            }
            DMScreenKit.SetText(root, "pause-note", DMSoloPause.StopsTime ? DMText.Of("혼자 하는 중이라 시간도 같이 멈춰 있습니다.") : DMText.Of("함께 하는 게임이라 시간은 멈추지 않습니다."));
            DMScreenKit.SetVisible(root.Q("take-photo"), DMPhotoView.IsPossible);
            participants.Refresh();
            learned.Refresh();
        }

        /// <summary>Every frame while open.</summary>
        public void Tick()
        {
            participants.Tick();
            learned.Tick();
        }

        /// <summary>Every frame while closed: volumes changed in the list are kept.</summary>
        public void SaveChanges() => participants.SaveChanges();

        void ToggleKeys()
        {
            if (keys != null)
            {
                DMScreenKit.SetVisible(keys, keys.resolvedStyle.display == DisplayStyle.None);
            }
        }
    }
}
