using Unity.Netcode;

namespace DreamMovers
{
    /// <summary>What <see cref="DMPrompts"/> says between dreams: the room's title, who is here, and what the key does.</summary>
    public class DMRoomPrompts
    {
        readonly DMPrompts prompts;

        public DMRoomPrompts(DMPrompts prompts) => this.prompts = prompts;

        /// <param name="withActions">Not behind a pop-up: also what can be done here.</param>
        public void Fill(DMGameState state, bool withActions)
        {
            if (DMRoomFlow.InWorkshop)
            {
                // Its numbers are on their own panel (DMWorkshopHud).
                prompts.Line("room-title").Say("공방");
                if (withActions)
                {
                    SayUsable();
                }
                return;
            }
            prompts.Line("room-title").Say("대기실");
            prompts.Line("room-people").Say($"방에 있는 사람 {state.Players.Count}명");
            if (!withActions)
            {
                return;
            }
            DMWorkshop workshop = DMWorkshop.Instance;
            if (workshop != null && workshop.Status.Started && workshop.Status.RoundsPlayed > 0)
            {
                prompts.Line("room-save").Say($"이어 하는 공방: {workshop.Status.RoundsPlayed}판 · {workshop.Rules.Money(workshop.Money)}");
            }
            if (IsAtWardrobe)
            {
                prompts.SayAction(ChangeClothes);
            }
            else
            {
                SayStart();
            }
        }

        const string ChangeClothes = "옷 갈아입기";

        static bool IsAtWardrobe => DMOutfitWardrobe.InReach(DMDoll.Local) != null && DMMyLook.CanChange;

        void SayStart()
        {
            DMPromptLine action = prompts.Line("action");
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            {
                action.Say("방장이 공방으로 가기를 기다리는 중");
                return;
            }
            if (DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart)
            {
                prompts.SayAction("공방으로 가기");
            }
            else
            {
                action.Say(DMDoorkeeper.HasPendingJoins ? "친구가 들어오는 중..." : "준비하는 중...");
            }
            if (DMSteamLobby.CanInvite)
            {
                prompts.Line("tip").Say($"{DMMenuKeys.PauseName} 화면의 초대 대기를 눌러 친구를 부를 수 있습니다");
            }
        }

        void SayUsable()
        {
            if (IsAtWardrobe)
            {
                prompts.SayAction(ChangeClothes);
                return;
            }
            DMInteractable usable = DMInteractable.InReach(DMDoll.Local);
            if (usable != null && usable.Prompt != null)
            {
                prompts.SayAction(usable.Prompt);
            }
        }
    }
}
