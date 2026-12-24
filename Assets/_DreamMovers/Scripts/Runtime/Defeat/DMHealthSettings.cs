using UnityEngine;

namespace DreamMovers
{
    /// <summary>How much a monster takes before it is driven off, and what happens then (<see cref="DMMonsterHealth"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Health (체력)", fileName = "DMHealth_New")]
    public class DMHealthSettings : ScriptableObject
    {
        [Tooltip("체력. 무기의 '세기'만큼 줄고, 0이 되면 사라진다.")]
        [Range(1, 100)] public int health = 6;
        [Tooltip("한 번 비틀거린 뒤 이 시간(초) 동안은 맞아도 비틀거리지 않는다. 0이면 계속 맞혀서 묶어 둘 수 있다.")]
        [Min(0f)] public float staggerRestSeconds = 4f;
        [Tooltip("쓰러진 뒤 이 시간(초)이 지나면 처음 자리에서 다시 나온다. 0이면 이 꿈에서는 다시 나오지 않는다.")]
        [Min(0f)] public float returnAfterSeconds;

        [Header("보이는 것")]
        [Tooltip("사라지는 데 걸리는 시간(초).")]
        [Min(0.1f)] public float vanishSeconds = 1.1f;
        [Tooltip("맞거나 사라질 때 튀는 조각의 색.")]
        public Color puffColor = new Color(0.95f, 0.92f, 0.82f);
    }
}
