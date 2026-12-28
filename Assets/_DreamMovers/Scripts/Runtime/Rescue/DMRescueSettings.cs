using UnityEngine;

namespace DreamMovers
{
    /// <summary>What helps to bring a caught friend back and to find the music box (<see cref="DMMusicBoxGuide"/>, <see cref="DMRescueMarks"/>, <see cref="DMLastStanding"/>). It changes no rule, only what is shown.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Rescue Settings (친구 구하기)", fileName = "DMRescue_New")]
    public class DMRescueSettings : ScriptableObject
    {
        [Header("화면의 표시")]
        [Tooltip("잡힌 친구의 솜뭉치가 어디 있는지 벽 너머로도 보여 준다.")]
        public bool showCaughtFriends = true;
        [Tooltip("솜뭉치를 들고 있는 동안 오르골이 어디 있는지 보여 준다.")]
        public bool showMusicBox = true;
        [Tooltip("게임을 켜고 첫 납품을 할 때까지, 납품할 골동품을 들고 있으면 오르골이 어디 있는지 보여 준다.")]
        public bool showUntilFirstDelivery = true;
        [Tooltip("탈출이 열린 뒤 나가는 곳(오르골)을 보여 주는 시간(초). 처음 3초쯤은 열렸다는 글이 먼저 뜬다. 0이면 보여 주지 않는다.")]
        [Min(0f)] public float wayOutSeconds = 10f;
        [Tooltip("이보다 가까우면(m) 표시를 숨긴다. 눈으로 보이는 거리다.")]
        [Min(0f)] public float hideNearer = 3f;

        [Header("혼자 남았을 때")]
        [Tooltip("친구가 모두 잡혔을 때 뜨는 안내의 시간(초). 0이면 뜨지 않는다.")]
        [Min(0f)] public float lastStandingSeconds = 7f;
    }
}
