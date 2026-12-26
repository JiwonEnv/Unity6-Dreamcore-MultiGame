namespace DreamMovers
{
    /// <summary>
    /// What a caught player is told: who it was, what gave them away and what to try next time. The game has no tutorial,
    /// so being caught is where a monster is learned. A new <see cref="DMCaughtWhy"/> needs one line in each switch here.
    /// </summary>
    public static class DMCaughtWords
    {
        /// <summary>"촛대 집사: 달리다가 들켰다"</summary>
        public static string Line(DMCaughtCause cause) => $"{DMText.Of(cause.Monster.ToString())}: {What(cause.Why)}";

        public static string What(DMCaughtWhy why)
        {
            switch (why)
            {
                case DMCaughtWhy.TooClose: return DMText.Of("너무 가까이 갔다");
                case DMCaughtWhy.Seen: return DMText.Of("눈에 띄었다");
                case DMCaughtWhy.SeenRunning: return DMText.Of("달리다가 눈에 띄었다");
                case DMCaughtWhy.SeenCarrying: return DMText.Of("큰 물건을 들고 가다 눈에 띄었다");
                case DMCaughtWhy.SeenInLight: return DMText.Of("밝은 곳에서 눈에 띄었다");
                case DMCaughtWhy.SeenHiding: return DMText.Of("숨는 모습을 들켰다");
                case DMCaughtWhy.HeardSteps: return DMText.Of("발소리를 듣고 왔다");
                case DMCaughtWhy.HeardLanding: return DMText.Of("뛰어내린 소리를 듣고 왔다");
                case DMCaughtWhy.HeardBump: return DMText.Of("물건 부딪힌 소리를 듣고 왔다");
                case DMCaughtWhy.HeardBreak: return DMText.Of("물건 깨진 소리를 듣고 왔다");
                case DMCaughtWhy.HeardDoor: return DMText.Of("서랍장 문소리를 듣고 왔다");
                case DMCaughtWhy.HeardBell: return DMText.Of("집사의 종소리를 듣고 왔다");
                case DMCaughtWhy.HeardNoise: return DMText.Of("시끄러운 소리를 듣고 왔다");
                default: return string.Empty;
            }
        }

        public static string Tip(DMCaughtWhy why)
        {
            switch (why)
            {
                case DMCaughtWhy.TooClose: return DMText.Of("모르고 있어도 손이 닿으면 잡힌다. 멀리 돌아가자");
                case DMCaughtWhy.Seen: return DMText.Of("옆이나 뒤로 돌아가면 잘 모른다. 벽과 가구 뒤로 다니자");
                case DMCaughtWhy.SeenRunning: return DMText.Of("달리면 훨씬 빨리 들킨다. 보일 때는 걷거나 웅크리자");
                case DMCaughtWhy.SeenCarrying: return DMText.Of("큰 물건을 들면 빨리 들킨다. 친구가 망을 봐 주면 좋다");
                case DMCaughtWhy.SeenInLight: return DMText.Of("어두운 곳에서는 늦게 들킨다. 그늘로 다니자");
                case DMCaughtWhy.SeenHiding: return DMText.Of("숨는 걸 보면 문을 연다. 눈에서 벗어난 다음에 숨자");
                case DMCaughtWhy.HeardSteps: return DMText.Of("웅크려 걸으면 발소리가 나지 않는다");
                case DMCaughtWhy.HeardLanding: return DMText.Of("낮은 곳에서 내려오거나 그 자리를 바로 떠나자");
                case DMCaughtWhy.HeardBump: return DMText.Of("천천히 옮기고, 부딪혔으면 그 자리를 떠나자");
                case DMCaughtWhy.HeardBreak: return DMText.Of("깨지는 소리는 크게 들린다. 깨졌으면 바로 떠나자");
                case DMCaughtWhy.HeardDoor: return DMText.Of("문을 여닫는 소리도 듣는다. 멀리 있을 때 숨자");
                case DMCaughtWhy.HeardBell: return DMText.Of("집사가 누군가를 찾으면 말을 부른다. 종이 울리면 자리를 옮기자");
                case DMCaughtWhy.HeardNoise: return DMText.Of("소리가 난 곳으로 온다. 그 자리를 떠나자");
                default: return string.Empty;
            }
        }

        /// <summary>The reason for one that came for this sound.</summary>
        public static DMCaughtWhy Heard(DMNoiseKind kind)
        {
            switch (kind)
            {
                case DMNoiseKind.Footstep: return DMCaughtWhy.HeardSteps;
                case DMNoiseKind.Landing: return DMCaughtWhy.HeardLanding;
                case DMNoiseKind.Bump: return DMCaughtWhy.HeardBump;
                case DMNoiseKind.Break: return DMCaughtWhy.HeardBreak;
                case DMNoiseKind.Door: return DMCaughtWhy.HeardDoor;
                case DMNoiseKind.Bell: return DMCaughtWhy.HeardBell;
                default: return DMCaughtWhy.HeardNoise;
            }
        }
    }
}
