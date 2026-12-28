using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// How fast a monster makes up its mind about a doll it senses, and how long it remembers. The meter runs from 0
    /// (nothing) to 1 (spotted); on the way it gets suspicious, then alert. Shared by monsters that are equally sharp.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Awareness (알아채기)", fileName = "DMAwareness_New")]
    public class DMAwarenessSettings : ScriptableObject
    {
        [Header("들킴 게이지")]
        [Tooltip("밝은 곳에서 걷는 인형이 3 m쯤 앞에 있을 때 들키기까지의 시간(초). 거리·각도·밝기·움직임·자세가 이것을 늘리고 줄인다.")]
        [Min(0.01f)] public float spotSeconds = 0.9f;
        [Tooltip("안 보이게 된 뒤 이 시간(초) 동안은 게이지가 그대로다.")]
        [Min(0f)] public float forgetDelay = 0.8f;
        [Tooltip("그 뒤 1초에 이만큼(0~1) 줄어든다.")]
        [Min(0f)] public float forgetPerSecond = 0.2f;
        [Tooltip("둘러보는 간격(초). 0이면 매 프레임. 게이지는 그 사이에도 부드럽게 움직인다.")]
        [Range(0f, 0.5f)] public float lookInterval = 0.1f;

        [Header("단계")]
        [Tooltip("켜면 의심이 들 때 멈춰서 확인하러 간다. 끄면 들킬 때까지 하던 일을 한다.")]
        public bool investigates = true;
        [Tooltip("게이지가 이만큼 차면 의심한다.")]
        [Range(0f, 1f)] public float suspiciousAt = 0.25f;
        [Tooltip("'?'가 뜨고 멈춰서 바라보는 동안(프로필의 stareSeconds) 게이지가 차는 빠르기의 배율. 작을수록 숨을 틈이 생긴다. 1이면 봐주지 않는다.")]
        [Range(0f, 1f)] public float stareNotice = 0.15f;
        [Tooltip("이 거리(m) 안에서는 바라보는 동안에도 봐주지 않는다. 코앞의 인형은 바로 들킨다.")]
        [Min(0f)] public float stareNearMetres = 3f;
        [Tooltip("게이지가 이만큼 차면 경계한다.")]
        [Range(0f, 1f)] public float alertAt = 0.6f;
        [Tooltip("경계하거나 수색하는 동안 이 배로 빨리 알아챈다.")]
        [Min(1f)] public float alertSensitivity = 1.6f;

        [Header("의심했던 자리의 기억")]
        [Tooltip("의심했던 자리에서 이 거리(m) 안이면 같은 자리로 친다.")]
        [Min(0f)] public float suspectRadius = 4f;
        [Tooltip("그 자리를 기억하는 시간(초).")]
        [Min(0f)] public float suspectMemorySeconds = 45f;
        [Tooltip("그 자리에서는 의심한 번마다 이만큼 더 빨리 알아챈다. (0.35 = 한 번에 35%)")]
        [Min(0f)] public float suspectBonus = 0.35f;
        [Tooltip("아무리 여러 번 의심해도 이보다 더 빨라지지는 않는다.")]
        [Min(0f)] public float maxSuspectBonus = 0.8f;

        [Header("여러 명 중 누구를")]
        [Tooltip("쫓던 인형까지 거리의 이 비율보다 가까운 다른 인형이 뚜렷이 보이면 그쪽으로 바꾼다. 0이면 한 번 정한 인형만 쫓는다.")]
        [Range(0f, 1f)] public float switchNearerShare = 0.5f;
        [Tooltip("한 인형을 적어도 이 시간(초)은 쫓은 뒤에 바꾼다. 둘이 번갈아 약 올려도 갈팡질팡하지 않게.")]
        [Min(0f)] public float switchAfterSeconds = 2f;

        [Header("놓치기")]
        [Tooltip("추격 중 이 시간(초) 동안 못 보면 놓친다. 막혀서 서 있을 때도 이만큼 기다렸다가 포기한다.")]
        [Min(0f)] public float loseSightSeconds = 3f;
        [Tooltip("보이지만 갈 수 없어 포기한 자리: 이 거리(m) 안의 인형을 잠시 모른 척한다.")]
        [Min(0f)] public float unreachableRadius = 1f;
        [Tooltip("포기한 자리를 모른 척하는 시간(초).")]
        [Min(0f)] public float unreachableSeconds = 10f;
    }
}
