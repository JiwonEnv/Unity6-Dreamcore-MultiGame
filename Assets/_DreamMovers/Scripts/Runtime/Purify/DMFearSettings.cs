using UnityEngine;

namespace DreamMovers
{
    /// <summary>How a frightened antique behaves (<see cref="DMFear"/>): how its calm slips away, and what happens when it breaks before that.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Purify/Fear (겁먹은 물건)", fileName = "DMFear_New")]
    public class DMFearSettings : ScriptableObject
    {
        [Header("달래기")]
        [Tooltip("달래기를 멈추고 이만큼(초)은 그대로 있다. 그 뒤로 조금씩 되돌아간다.")]
        [Min(0f)] public float holdSeconds = 1.5f;
        [Tooltip("되돌아가는 빠르기. 0.05 = 1초에 5%씩. 0이면 되돌아가지 않는다.")]
        [Range(0f, 1f)] public float slipPerSecond = 0.05f;
        [Tooltip("여럿이 함께 달랠 때 두 번째 사람부터 보태는 정도. 1 = 그대로 다 보탠다.")]
        [Range(0f, 1f)] public float helperShare = 0.6f;

        [Header("달래기 전에 깨지면 (겁이 터진다)")]
        [Tooltip("둘레에 번지는 얼룩의 개수 (최소, 최대). 청소도 할 일이면 지울 양이 그만큼 는다.")]
        public Vector2Int stains = new Vector2Int(4, 6);
        [Tooltip("얼룩이 번지는 거리(m).")]
        [Min(0.1f)] public float stainRadius = 2.5f;
        [Tooltip("이 거리(m) 안의 몬스터가 깨어나 그 자리로 온다.")]
        [Min(0f)] public float wakeRadius = 20f;
        [Tooltip("같은 물건이 다른 곳에 다시 나타나기까지의 시간(초).")]
        [Min(0f)] public float returnAfterSeconds = 8f;
        [Tooltip("다시 나타나는 곳은 터진 자리에서 적어도 이만큼(m) 떨어진다. 그런 자리가 없으면 가장 먼 곳.")]
        [Min(0f)] public float returnDistance = 8f;
        [Tooltip("되도록 어느 인형에게서도 이만큼(m) 떨어진 곳에 나타난다. 눈앞에 갑자기 생기지 않게.")]
        [Min(0f)] public float returnAwayFromDolls = 5f;

        [Header("모양")]
        [Tooltip("둘레를 맴도는 겁의 색.")]
        public Color fearColor = new Color(0.16f, 0.1f, 0.22f);
        [Tooltip("정화됐을 때 흩어지는 색.")]
        public Color calmColor = new Color(1f, 0.86f, 0.55f);
        [Tooltip("맴도는 조각의 개수와 크기(m).")]
        [Range(0, 16)] public int wisps = 7;
        [Range(0.02f, 0.5f)] public float wispSize = 0.13f;
    }
}
