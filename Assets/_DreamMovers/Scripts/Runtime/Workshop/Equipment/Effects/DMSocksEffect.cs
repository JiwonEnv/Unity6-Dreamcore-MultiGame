using UnityEngine;

namespace DreamMovers
{
    [CreateAssetMenu(menuName = "Dream Movers/Equipment/Socks (조용한 양말)", fileName = "DMEffect_Socks")]
    public class DMSocksEffect : DMEquipmentEffect
    {
        [Tooltip("발소리가 들리는 거리. 1이면 맨발과 같고 0.5면 절반.")]
        [SerializeField, Range(0f, 1f)] float footstepScale = 0.5f;

        public override bool IsWorn => true;
        public override float FootstepScale(DMDollEquipment by) => footstepScale;
    }
}
