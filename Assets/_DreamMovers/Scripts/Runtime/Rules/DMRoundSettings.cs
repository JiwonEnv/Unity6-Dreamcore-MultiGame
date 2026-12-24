using UnityEngine;

namespace DreamMovers
{
    /// <summary>The numbers of one dream run: how long it lasts and what makes it shorter (<see cref="DMGameMode"/>, <see cref="DMGameState"/>, GDD 4.4).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Round Settings (한 판)", fileName = "DMRoundSettings_New")]
    public class DMRoundSettings : ScriptableObject
    {
        [Tooltip("꿈이 깨기까지 걸리는 시간(초). 의뢰를 골라서 들어온 꿈은 의뢰 에셋의 시간을 쓴다.")]
        [Min(10f)] public float roundSeconds = 720f;
        [Tooltip("골동품을 가치 1,000만큼 납품할 때마다 줄어드는 시간(초). 0이면 줄지 않는다.")]
        [Min(0f)] public float drainSecondsPer1000 = 20f;
        [Tooltip("남은 시간이 이보다 적으면(초) 화면의 시간 표시가 붉게 바뀐다.")]
        [Min(0)] public int hurrySeconds = 60;
        [Tooltip("결과 화면을 보여 주고 공방으로 돌아가기까지의 시간(초).")]
        [Min(1f)] public float summarySeconds = 8f;
        [Tooltip("생성된 맵에서 몬스터가 다닐 길이 이 시간(초) 안에 준비되지 않으면 판을 시작하지 않고 돌아간다.")]
        [Min(1f)] public float navReadyTimeoutSeconds = 30f;
    }
}
