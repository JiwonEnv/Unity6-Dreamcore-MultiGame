using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>What the HUD writes between dreams: the room's title, who is here, and what the key does.</summary>
    public class DMRoomPrompts
    {
        readonly DMHudPen pen;

        public DMRoomPrompts(DMHudPen pen) => this.pen = pen;

        public void Draw(DMGameState state, bool topOnly)
        {
            if (DMRoomFlow.InWorkshop)
            {
                DrawWorkshop(topOnly);
                return;
            }
            float centerX = Screen.width * 0.5f;
            pen.Text("대기실", new Vector2(centerX, DMHudPen.FromTop(58f)), DMHudPen.Paper, 34);
            pen.Text($"방에 있는 사람 {state.Players.Count}명", new Vector2(centerX, DMHudPen.FromTop(104f)), DMHudPen.Paper, 24);
            if (topOnly)
            {
                return;
            }
            NetworkManager manager = NetworkManager.Singleton;
            DMWaitingRoom room = DMWaitingRoom.Instance;
            // Null: only words, nothing to press.
            string key = null;
            string prompt;
            DMWorkshop workshop = DMWorkshop.Instance;
            if (workshop != null && workshop.Status.Started && workshop.Status.RoundsPlayed > 0)
            {
                pen.Text($"이어 하는 공방: {workshop.Status.RoundsPlayed}판 · {workshop.Rules.Money(workshop.Money)}", new Vector2(centerX, DMHudPen.FromTop(144f)), DMHudPen.Paper, 24);
            }
            if (manager != null && manager.IsServer)
            {
                if (room != null && room.CanStart)
                {
                    key = DMHudPen.InteractKey;
                    prompt = "공방으로 가기";
                }
                else
                {
                    prompt = DMDoorkeeper.HasPendingJoins ? "친구가 들어오는 중..."
                        : "준비하는 중...";
                }
                if (DMSteamLobby.CanInvite)
                {
                    pen.Text("Esc 화면의 초대 대기를 눌러 친구를 부를 수 있습니다", new Vector2(centerX, DMHudPen.FromBottom(40f)), DMHudPen.Paper, 22);
                }
            }
            else
            {
                prompt = "방장이 공방으로 가기를 기다리는 중";
            }
            if (DMOutfitWardrobe.InReach(DMDoll.Local) != null && DMMyLook.CanChange)
            {
                // At the wardrobe the key changes clothes instead.
                key = DMHudPen.InteractKey;
                prompt = "옷 갈아입기";
            }
            var at = new Vector2(centerX, DMHudPen.Above(0.8f, 210f));
            if (key != null)
            {
                pen.Prompt(key, prompt, at, DMHudPen.Paper, 30);
            }
            else
            {
                pen.Text(prompt, at, DMHudPen.Paper, 28);
            }
        }

        /// <summary>In the workshop: what the key does here. Its numbers are on their own panel (<see cref="DMWorkshopHud"/>).</summary>
        void DrawWorkshop(bool topOnly)
        {
            if (DMStationScreens.IsAnyOpen)
            {
                return;
            }
            float centerX = Screen.width * 0.5f;
            pen.Text("공방", new Vector2(centerX, DMHudPen.FromTop(58f)), DMHudPen.Paper, 34);
            if (topOnly)
            {
                return;
            }
            DMInteractable usable = DMInteractable.InReach(DMDoll.Local);
            string prompt = DMOutfitWardrobe.InReach(DMDoll.Local) != null && DMMyLook.CanChange ? "옷 갈아입기"
                : usable != null ? usable.Prompt
                : null;
            if (prompt != null)
            {
                pen.Prompt(DMHudPen.InteractKey, prompt, new Vector2(centerX, DMHudPen.Above(0.8f, 210f)), DMHudPen.Paper, 30);
            }
        }
    }
}
