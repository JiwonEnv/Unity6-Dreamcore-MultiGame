using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A habit an antique can have, which makes it harder to carry home and worth more: it cries, it struggles, it shines. All of
    /// it is numbers, so a new one is only a new asset; 0 leaves a part of it out. Which antique gets one: <see cref="DMQuirkSet"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Quirks/Quirk (골동품의 버릇)", fileName = "DMQuirk_New")]
    public class DMQuirk : ScriptableObject
    {
        [Header("보이는 말")]
        [Tooltip("이름 앞에 붙는 말. '우는'이면 '우는 도자기 찻잔'이 된다.")]
        public string displayName = "";
        [Tooltip("무엇을 하고 어떻게 다루면 되는지 한 줄. 물건 카드에 나온다.")]
        public string effect = "";

        [Header("뽑기와 값")]
        [Tooltip("다른 버릇에 견주어 얼마나 자주 나오는지.")]
        [Min(0f)] public float weight = 1f;
        [Tooltip("골동품 값에 곱한다. 까다로운 만큼 비싸다.")]
        [Min(0.1f)] public float value = 1.3f;

        [Header("모습")]
        [Tooltip("둘레를 도는 작은 빛 조각의 색.")]
        public Color color = Color.white;
        [Tooltip("내는 빛의 세기. 0이면 빛나지 않는다. 몬스터의 눈은 실제 밝기를 따라가니, 들고 있는 사람이 잘 보인다.")]
        [Min(0f)] public float glow;
        [Tooltip("빛이 닿는 거리(m).")]
        [Min(0.1f)] public float glowRange = 5f;

        [Header("들고 있을 때 하는 일")]
        [Tooltip("들려 있는 동안 이만큼(초)에 한 번. 두 숫자 사이에서 뽑는다. 0이면 아무것도 하지 않는다.")]
        public Vector2 every;
        [Tooltip("이보다(m/s) 천천히 움직이면 얌전하다. 0이면 가만히 들고 있어도 한다. 웅크려 걷기는 1.5, 걷기는 3.3.")]
        [Min(0f)] public float calmBelow;
        [Tooltip("하기 전에 소리로 알려 주는 시간(초). 그사이 놓으면 하지 않는다.")]
        [Min(0f)] public float warnSeconds;
        public DMSoundCue warnSound = DMSoundCue.QuirkStir;
        public DMSoundCue sound;
        [Tooltip("몬스터가 듣는 거리(m). 0이면 못 듣는다.")]
        [Min(0f)] public float noise;
        [Tooltip("아무 쪽으로나 튀는 빠르기(m/s). 벽에 부딪히면 금이 갈 수 있다.")]
        [Min(0f)] public float kick;

        public bool Acts => every.y > 0f;
        public float NextIn => Random.Range(every.x, every.y);
    }
}
