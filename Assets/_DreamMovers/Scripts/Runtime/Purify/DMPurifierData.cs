using UnityEngine;

namespace DreamMovers
{
    /// <summary>A tool that calms frightened antiques (<see cref="DMPurifier"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Purify/Purifier (정화 도구)", fileName = "DMPurifier_New")]
    public class DMPurifierData : DMHandToolData
    {
        [Header("달래기")]
        [Tooltip("혼자서 하나를 다 달래는 데 걸리는 시간(초).")]
        [Min(0.5f)] public float seconds = 8f;
        [Tooltip("닿는 거리(m). 눈에서 잰다.")]
        [Range(0.5f, 6f)] public float reach = 2.2f;
        [Tooltip("조준점에서 이만큼(m) 벗어나도 닿는다.")]
        [Range(0f, 1f)] public float leeway = 0.25f;

        [Header("소리")]
        public DMSoundCue playSound = DMSoundCue.Lullaby;
        [Tooltip("소리가 이만큼(초)마다 난다. 소리 파일의 길이와 맞춘다.")]
        [Min(0.2f)] public float soundEvery = 1.6f;
        [Tooltip("몬스터에게 들리는 거리(m).")]
        [Min(0f)] public float noiseRadius = 9f;

        [Header("쓰는 모양")]
        [Tooltip("쓰는 동안 손에 든 자리(m).")]
        public Vector3 playPosition = new Vector3(0.24f, -0.27f, 0.78f);
        [Tooltip("쓰는 동안 도는 조각의 이름과 빠르기(도/초).")]
        public string turningPiece = "Crank";
        public float turnSpeed = 300f;

        [Header("달래는 빛 (쓰는 동안 물건으로 날아간다)")]
        [Tooltip("빛의 개수. 0이면 없다.")]
        [Range(0, 16)] public int notes = 7;
        [Tooltip("빛의 크기(m).")]
        [Range(0.005f, 0.2f)] public float noteSize = 0.035f;
        [Tooltip("하나가 물건까지 가는 시간(초).")]
        [Min(0.1f)] public float noteSeconds = 1.1f;
        [Tooltip("가운데에서 퍼지는 폭(m).")]
        [Range(0f, 0.5f)] public float noteSpread = 0.1f;
        public Color noteColor = new Color(1f, 0.86f, 0.55f);
    }
}
