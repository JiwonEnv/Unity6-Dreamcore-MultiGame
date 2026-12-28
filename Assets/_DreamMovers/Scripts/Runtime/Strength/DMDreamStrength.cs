using UnityEngine;

namespace DreamMovers
{
    /// <summary>How hard the monsters of a dream are, chosen by the host on the quest board. 1 is "as in their own settings".</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Dream Strength (꿈의 세기)", fileName = "DMStrength_New")]
    public class DMDreamStrength : ScriptableObject
    {
        public string displayName = "보통";
        [Tooltip("게시판에 보이는 한 줄. 스무 글자쯤으로 짧게.")]
        public string effect = "";
        [Tooltip("의뢰 보수가 이만큼(%) 달라진다. 쉬우면 음수.")]
        [Range(-90, 200)] public int extraReward;

        [Tooltip("이 세기로 성공했을 때 자수 조각의 테두리 실 색.")]
        public Color patchSeam = new Color(0.95f, 0.92f, 0.85f);

        [Header("몬스터 (1이면 평소 그대로)")]
        [Tooltip("걷고 쫓고 달려드는 빠르기의 배수.")]
        [Range(0.5f, 1.5f)] public float speed = 1f;
        [Tooltip("인형을 알아채는 빠르기의 배수.")]
        [Range(0.3f, 3f)] public float notice = 1f;
        [Tooltip("끄면 플레이어의 수법을 배우지 않는다.")]
        public bool learns = true;
    }
}
