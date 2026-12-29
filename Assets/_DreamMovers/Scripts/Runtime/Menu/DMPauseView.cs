using System;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>The pause screen (UI_Pause.uxml): the people in the room and whether time stands still.</summary>
    public class DMPauseView
    {
        readonly VisualElement root;
        readonly DMParticipantList participants;

        public DMPauseView(VisualElement root, Action<ulong, string> askKick)
        {
            this.root = root;
            participants = new DMParticipantList(root, askKick);
        }

        public void Open()
        {
            DMScreenKit.SetText(root, "pause-note", DMSoloPause.StopsTime ? DMText.Of("혼자 하는 중이라 시간도 같이 멈춰 있습니다.") : DMText.Of("함께 하는 게임이라 시간은 멈추지 않습니다."));
            DMScreenKit.SetVisible(root.Q("take-photo"), DMPhotoView.IsPossible);
            participants.Refresh();
        }

        /// <summary>Every frame while open.</summary>
        public void Tick() => participants.Tick();

        /// <summary>Every frame while closed: volumes changed in the list are kept.</summary>
        public void SaveChanges() => participants.SaveChanges();
    }
}
