using UnityEngine;

namespace DreamMovers
{
    /// <summary>Ringing a hand bell that other monsters hear (<see cref="DMBellAbility"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Ability: Bell (손종)", fileName = "DMAbility_NewBell")]
    public class DMBellSettings : DMAbilitySettings
    {
        [Header("손종")]
        [Tooltip("종소리가 들리는 거리(m).")]
        [Min(0f)] public float radius = 40f;
    }
}
