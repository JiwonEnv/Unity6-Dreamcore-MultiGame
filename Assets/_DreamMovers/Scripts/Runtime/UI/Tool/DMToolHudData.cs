using UnityEngine;

namespace DreamMovers
{
    /// <summary>Which parts of the tool display a tool uses, with its picture and words. The numbers come from the tool (<see cref="IDMToolHudSource"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Tool HUD (도구 화면)", fileName = "DMToolHud_New")]
    public class DMToolHudData : ScriptableObject
    {
        [Tooltip("주머니 칸의 그림. 비우면 그림 없이 이름만 나온다.")]
        public Texture2D icon;

        [Header("남은 개수 (주머니 칸)")]
        public bool showCount;
        [Tooltip("세는 말 (예: 단추).")]
        public string countName = "";
        [Tooltip("이만큼 이하로 남으면 경고색이 된다.")]
        [Min(0)] public int lowAt = 3;
        [Tooltip("적게 남았을 때 조준점 아래에 나오는 말. 비우면 나오지 않는다.")]
        public string lowText = "";
        [Tooltip("다 썼을 때 나오는 말.")]
        public string emptyText = "";
        [Tooltip("적다, 없다는 말이 떠 있는 시간(초). 손에 들 때, 개수가 바뀔 때, 없는데 쓰려고 할 때 다시 나온다. 주머니 칸의 숫자는 계속 보인다. 0이면 말도 계속 떠 있다.")]
        [Min(0f)] public float countNoteSeconds = 2.5f;

        [Header("당기기 · 채우기 (조준점 고리)")]
        public bool showCharge;
        [Tooltip("끝까지 당겼을 때 조준점 아래에 나오는 말.")]
        public string fullText = "";
        public Color chargeColor = new Color(1f, 0.97f, 0.9f);
        public Color fullColor = new Color(1f, 0.8f, 0.3f);

        [Header("다시 쓰기까지 (조준점 고리)")]
        public bool showCooldown = true;
        public Color cooldownColor = new Color(1f, 0.97f, 0.9f, 0.65f);
    }
}
