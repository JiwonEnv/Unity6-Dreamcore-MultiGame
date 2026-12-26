namespace DreamMovers
{
    /// <summary>What <see cref="DMPrompts"/> says in a dream: how the round stands when no other screen does, being caught, being the last one up, hiding.</summary>
    public class DMDreamPrompts
    {
        /// <summary>Who and why stays this long; after that a caught player looks around with the middle of the screen free.</summary>
        const float CaughtSeconds = 12f;

        readonly DMPrompts prompts;
        readonly DMLastStanding lastStanding = new DMLastStanding();
        DMCottonBall ownBall;
        float caughtAt;

        public DMDreamPrompts(DMPrompts prompts) => this.prompts = prompts;

        public void Fill(DMGameState state)
        {
            SayRound(state);
            if (DMResultView.IsShowing)
            {
                return;
            }
            SayDowned();
            SayLastStanding(state);
            SayHiding(DMDoll.Local);
        }

        void SayRound(DMGameState state)
        {
            DMPromptLine headline = prompts.Line("headline");
            DMPromptLine more = prompts.Line("headline-more");
            switch (state.RoundState)
            {
                case DMRoundState.Preparing:
                    headline.Say(DMText.Of("꿈을 준비하는 중..."));
                    break;
                case DMRoundState.Aborted:
                    headline.Say(DMText.Of("꿈을 만들지 못했습니다"), DMPromptTone.Warn);
                    more.Say(GoingBack);
                    break;
                case DMRoundState.Success when !DMResultView.IsShowing:
                    headline.Say(DMText.Of("수거 성공!"), DMPromptTone.Good);
                    more.Say(GoingBack);
                    break;
                case DMRoundState.Failed when !DMResultView.IsShowing:
                    headline.Say(DMText.Of("수거 실패..."), DMPromptTone.Warn);
                    more.Say(GoingBack);
                    break;
            }
        }

        /// <summary>Where everyone goes after the dream (<see cref="DMRoomFlow.LeaveDream"/>).</summary>
        static string GoingBack => DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen ? DMText.Of("잠시 후 공방으로 돌아갑니다") : DMText.Of("잠시 후 대기실로 돌아갑니다");

        void SayDowned()
        {
            if (DMDoll.Local != null || DMViewCamera.Instance == null || DMViewCamera.Instance.FollowedBall == null)
            {
                return;
            }
            DMCottonBall ball = DMViewCamera.Instance.FollowedBall;
            if (ownBall != ball)
            {
                ownBall = ball;
                caughtAt = UnityEngine.Time.unscaledTime;
            }
            if (UnityEngine.Time.unscaledTime - caughtAt < CaughtSeconds)
            {
                prompts.Line("headline").Say(DMText.Of("솜이 터져버렸다!"), DMPromptTone.Warn);
                if (ball.Cause.IsKnown)
                {
                    prompts.Line("headline-why").Say(DMCaughtWords.Line(ball.Cause));
                    prompts.Line("headline-tip").Say(DMCaughtWords.Tip(ball.Cause.Why));
                }
            }
            float? alone = DMGameMode.Instance != null ? DMGameMode.Instance.SoloGetUp.SecondsLeft : null;
            prompts.Line("headline-more").Say(alone.HasValue
                ? DMText.With($"{UnityEngine.Mathf.CeilToInt(alone.Value)}초 뒤 스스로 다시 일어난다 (남은 횟수 {DMGameMode.Instance.SoloGetUp.Left})")
                : DMText.Of("친구가 솜뭉치를 오르골에 놓으면 다시 일어난다"));
        }

        void SayLastStanding(DMGameState state)
        {
            float? since = lastStanding.Update(state);
            if (!since.HasValue || state.Settings.rescue == null || since.Value >= state.Settings.rescue.lastStandingSeconds)
            {
                return;
            }
            prompts.Line("headline").Say(DMText.Of("혼자 남았다!"), DMPromptTone.Warn);
            prompts.Line("headline-why").Say(state.EscapeOpen
                ? DMText.Of("친구의 솜뭉치를 오르골에 놓아 살리거나, 혼자 오르골로 나가면 된다")
                : DMText.Of("친구의 솜뭉치를 오르골에 놓으면 다시 일어난다"));
            prompts.Line("headline-tip").Say(DMText.Of("나까지 잡히면 꿈이 끝난다"));
        }

        void SayHiding(DMDoll doll)
        {
            if (doll == null)
            {
                return;
            }
            if (doll.IsHiding)
            {
                prompts.SayAction(DMText.Of("서랍장에서 나오기"));
                return;
            }
            DMHidingSpot spot = DMHidingSpot.FindReachable(doll);
            if (spot == null)
            {
                return;
            }
            bool tool = doll.Grab.HeldTool != null;
            if (tool && doll.Pocket == null)
            {
                prompts.SayAction(DMText.Of("손에 든 것 내려놓기 (그래야 숨을 수 있다)"), DMPromptTone.Warn);
            }
            else if (doll.Grab.HeldValuable != null && !tool)
            {
                prompts.Line("action").Say(DMText.Of("물건을 놓아야 숨을 수 있다"), DMPromptTone.Warn);
            }
            else if (!spot.HasRoom)
            {
                prompts.Line("action").Say(DMText.Of("서랍장이 꽉 찼다"), DMPromptTone.Warn);
            }
            else
            {
                prompts.SayAction(DMText.With($"서랍장에 숨기 ({spot.NumOccupants}/{spot.Capacity})"));
            }
        }
    }
}
