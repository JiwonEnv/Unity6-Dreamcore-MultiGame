using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// What the escape point is called and how it looks (<see cref="DMEscapePoint"/>). The rules never mention a music box:
    /// to escape through something else, change this asset (and the model), not the code.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Escape Settings (탈출 지점)", fileName = "DMEscapeSettings_New")]
    public class DMEscapeSettings : ScriptableObject
    {
        [Tooltip("탈출이 열리면 화면에 뜨는 말. 뒤에 모인 사람 수 n/m이 붙는다.")]
        public string gatherText = "오르골로 모이세요";
        [Tooltip("탈출이 열리는 순간 잠깐 뜨는 말.")]
        public string openedText = "오르골 뚜껑이 열렸다!";
        [Tooltip("지점 모델. 비우면 상자와 뚜껑 도형을 쓴다. 'Lid'라는 자식이 있으면 그것이 열린다.")]
        public GameObject modelPrefab;
        public Color color = new Color(0.62f, 0.35f, 0.42f);
        [Tooltip("뚜껑이 열리는 각도.")]
        [Range(0f, 180f)] public float openAngle = 105f;
        [Tooltip("뚜껑이 다 열리는 데 걸리는 시간(초).")]
        [Range(0.1f, 5f)] public float openSeconds = 1.5f;
    }
}
