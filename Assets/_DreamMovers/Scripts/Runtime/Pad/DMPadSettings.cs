using UnityEngine;

namespace DreamMovers
{
    /// <summary>How a gamepad feels, before the player's own options (<see cref="DMSettings"/>). One asset: Resources/DMPad.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/UI/Gamepad (게임패드 설정)", fileName = "DMPad")]
    public class DMPadSettings : ScriptableObject
    {
        const string ResourceName = "DMPad";
        static DMPadSettings current;

        [Header("보기")]
        [Tooltip("오른쪽 막대를 끝까지 밀었을 때 1초에 도는 각도. x = 좌우, y = 위아래. 감도 설정이 여기에 곱해진다.")]
        public Vector2 turnSpeed = new Vector2(200f, 130f);
        [Tooltip("막대를 조금 밀었을 때 얼마나 천천히 도는지. 1이면 민 만큼, 클수록 조금 밀 때 더 섬세하다.")]
        [Range(1f, 4f)] public float curve = 1.9f;
        [Tooltip("설정 화면에서 고를 수 있는 '막대 빈 구간'의 끝. 막대가 저절로 움직이는 낡은 패드일수록 크게 쓴다.")]
        [Range(0.05f, 0.6f)] public float largestDeadZone = 0.4f;

        [Header("조준 도움 (설정에서 끌 수 있다)")]
        [Tooltip("겨눌 것 위를 지날 때 도는 빠르기. 1이면 도움 없음, 0.6이면 60%로 느려진다.")]
        [Range(0.2f, 1f)] public float slowdown = 0.65f;
        [Tooltip("무기를 들었을 때 몬스터 쪽으로 끌리는 빠르기(1초에 도는 각도). 막대를 움직이는 동안만. 0이면 끌리지 않는다.")]
        [Range(0f, 60f)] public float pull = 10f;
        [Tooltip("몬스터 몸에서 이만큼(m) 벗어나도 겨누는 것으로 친다.")]
        [Range(0f, 2f)] public float margin = 0.35f;
        [Tooltip("이보다 먼(m) 몬스터에는 돕지 않는다.")]
        [Range(1f, 40f)] public float range = 16f;

        [Header("단추")]
        [Tooltip("주머니 넘기기 단추를 누르고 있을 때 되풀이하기 시작하는 시간(초).")]
        [Range(0.1f, 1f)] public float repeatAfter = 0.35f;
        [Tooltip("되풀이하는 간격(초). 실의 길이도 이 빠르기로 바뀐다.")]
        [Range(0.03f, 0.5f)] public float repeatEvery = 0.1f;

        [Header("진동 (설정에서 끄거나 줄일 수 있다)")]
        [Tooltip("내가 몬스터에게 잡혔을 때.")]
        public DMRumble caught = new DMRumble { low = 0.4f, high = 0.2f, seconds = 0.4f };
        [Tooltip("가까이에서 물건이 깨졌을 때.")]
        public DMRumble broke = new DMRumble { low = 0.1f, high = 0.3f, seconds = 0.2f };
        [Tooltip("이보다 먼(m) 곳에서 깨지면 떨지 않는다. 가까울수록 세다.")]
        [Range(1f, 40f)] public float brokeRange = 10f;

        public static DMPadSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<DMPadSettings>(ResourceName);
                    if (current == null)
                    {
                        Debug.LogError($"[DreamMovers] Resources/{ResourceName} is missing: using the default gamepad values");
                        current = CreateInstance<DMPadSettings>();
                    }
                }
                return current;
            }
        }
    }
}
