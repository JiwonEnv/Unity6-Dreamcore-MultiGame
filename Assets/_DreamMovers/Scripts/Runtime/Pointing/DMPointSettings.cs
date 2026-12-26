using UnityEngine;

namespace DreamMovers
{
    /// <summary>Pointing something out to friends (<see cref="DMPointer"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Doll/Point Settings (가리키기)", fileName = "DMPoint_New")]
    public class DMPointSettings : ScriptableObject
    {
        [Tooltip("끄면 가리키기가 없어진다.")]
        public bool enabled = true;

        [Header("가리키기")]
        [Tooltip("이만큼(m) 떨어진 곳까지 가리킬 수 있다.")]
        [Min(1f)] public float distance = 60f;
        [Tooltip("가리킨 곳에서 이만큼(m) 안에 물건이 있으면 그 물건을 가리킨 것으로 친다. 멀리 있는 작은 물건도 짚을 수 있다.")]
        [Min(0f)] public float forgiving = 0.4f;
        [Tooltip("다시 가리킬 수 있을 때까지(초).")]
        [Min(0f)] public float cooldown = 0.5f;

        [Header("보이고 들리는 것")]
        [Tooltip("표시가 떠 있는 시간(초).")]
        [Min(0.5f)] public float seconds = 6f;
        [Tooltip("사라질 때 흐려지는 시간(초).")]
        [Min(0.05f)] public float fade = 0.5f;
        [Tooltip("소리는 가리킨 곳에서 나고 플레이어에게만 들린다. 몬스터는 듣지 못한다.")]
        public DMSoundCue sound = DMSoundCue.Point;
    }
}
