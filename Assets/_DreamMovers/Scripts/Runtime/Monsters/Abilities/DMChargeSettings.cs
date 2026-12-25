using UnityEngine;

namespace DreamMovers
{
    /// <summary>Rearing up, then running at a place (<see cref="DMChargeAbility"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Ability: Charge (돌진)", fileName = "DMAbility_NewCharge")]
    public class DMChargeSettings : DMAbilitySettings
    {
        [Header("돌진")]
        [Min(0f)] public float speed = 6f;
        [Tooltip("예고하는 동안 달려갈 쪽으로 도는 속도(도/초).")]
        [Min(0f)] public float turnSpeed = 240f;
    }
}
