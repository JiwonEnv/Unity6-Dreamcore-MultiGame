using UnityEngine;

namespace DreamMovers
{
    /// <summary>Reaching for a doll and catching it (<see cref="DMCatchAbility"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Ability: Catch (잡기)", fileName = "DMAbility_NewCatch")]
    public class DMCatchSettings : DMAbilitySettings
    {
        [Header("잡기")]
        [Tooltip("몸이 닿는 거리에서 이만큼(m) 더 멀리까지 잡는다.")]
        [Min(0f)] public float reach = 0.4f;
        [Tooltip("손을 뻗으며 인형 쪽으로 도는 속도(도/초).")]
        [Min(0f)] public float turnSpeed = 360f;
    }
}
