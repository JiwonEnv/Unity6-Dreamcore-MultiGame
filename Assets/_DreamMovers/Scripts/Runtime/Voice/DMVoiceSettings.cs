using UnityEngine;

namespace DreamMovers
{
    /// <summary>How voices sound in the dream (every number of the voice chat).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Voice Settings (음성)", fileName = "DMVoiceSettings_New")]
    public class DMVoiceSettings : ScriptableObject
    {
        [Header("거리")]
        [Tooltip("이 거리(m)부터는 들리지 않는다. 방장은 이보다 먼 사람에게 목소리를 보내지도 않는다.")]
        [Min(1f)] public float maxDistance = 22f;
        [Tooltip("거리에 따른 크기. 가로 0 = 바로 옆, 1 = 가장 먼 거리.")]
        public AnimationCurve falloff = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.1f, 1f), new Keyframe(0.45f, 0.35f), new Keyframe(1f, 0f));

        [Header("벽")]
        [Tooltip("벽 뒤의 목소리를 먹먹하게.")]
        public bool muffleBehindWalls = true;
        [Tooltip("벽으로 치는 레이어.")]
        public LayerMask wallMask = 1;
        [Range(200f, 8000f)] public float muffledCutoff = 1200f;

        [Header("잡힌 사람 (솜뭉치)")]
        [Tooltip("솜뭉치가 되어도 말소리가 들린다.")]
        public bool downedCanTalk = true;

        [Header("몬스터가 흉내 낸 목소리")]
        [Tooltip("솜에 눌린 듯 먹먹하게 들린다(Hz). 진짜와 구별하는 단서라 너무 높이지 않는다.")]
        [Range(200f, 8000f)] public float cottonCutoff = 1100f;
        [Range(0f, 2f)] public float cottonVolume = 1.1f;
        [Tooltip("말을 시작할 때는 이만큼 또렷하다(Hz). 벽 너머의 진짜 목소리와 헷갈리게. cottonCutoff와 같으면 처음부터 먹먹하다.")]
        [Range(200f, 22000f)] public float cottonOpening = 5000f;
        [Tooltip("이만큼(초) 지나면 솜에 눌린 소리로 바뀐다. 이때부터 가짜인 것을 알 수 있다.")]
        [Range(0f, 5f)] public float cottonAfter = 0.6f;

        [Header("끊김 막기")]
        [Tooltip("재생하기 전에 모아 두는 시간(초). 길면 덜 끊기고 늦게 들린다.")]
        [Range(0.02f, 0.5f)] public float bufferSeconds = 0.1f;
        [Tooltip("이보다 많이 밀리면(초) 오래된 소리를 버리고 따라잡는다.")]
        [Range(0.1f, 2f)] public float maxBufferSeconds = 0.4f;

        [Header("말하는 중 표시")]
        [Tooltip("이보다 크면 말하는 중으로 본다.")]
        [Range(0.001f, 0.2f)] public float speakingLevel = 0.01f;
        [Tooltip("이 크기의 목소리에서 인형 고개가 가장 크게 움직인다. 작게 하면 조용히 말해도 크게 움직인다.")]
        [Range(0.01f, 0.5f)] public float loudLevel = 0.12f;
    }
}
