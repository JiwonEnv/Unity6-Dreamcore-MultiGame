using UnityEngine;

namespace DreamMovers
{
    /// <summary>The numbers of one dream run: what the slingshots share and how long the result stays up (<see cref="DMGameMode"/>, <see cref="DMGameState"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Round Settings (한 판)", fileName = "DMRoundSettings_New")]
    public class DMRoundSettings : ScriptableObject
    {
        [Tooltip("한 꿈에서 모두가 함께 쓰는 새총 단추의 개수. 쏘면 줄고 다시 채워지지 않는다. 의뢰 에셋에 따로 적으면 그 꿈은 그것을 쓴다.")]
        [Range(0, 200)] public int shots = 12;
        [Tooltip("결과 화면을 보여 주고 공방으로 돌아가기까지의 시간(초).")]
        [Min(1f)] public float summarySeconds = 8f;
        [Tooltip("생성된 맵에서 몬스터가 다닐 길이 이 시간(초) 안에 준비되지 않으면 판을 시작하지 않고 돌아간다.")]
        [Min(1f)] public float navReadyTimeoutSeconds = 30f;
    }
}
