using UnityEngine;

namespace DreamMovers
{
    [CreateAssetMenu(menuName = "Dream Movers/Equipment/Padding (완충 포장지)", fileName = "DMEffect_Padding")]
    public class DMPaddingEffect : DMEquipmentEffect
    {
        [Tooltip("금이 갈 충격을 몇 번 막아 주는지.")]
        [SerializeField, Range(1, 20)] int hits = 3;

        public override string Use(DMDollEquipment by)
        {
            DMValuable item = by.Doll.Grab.HeldOrAimedAt;
            if (item == null || !item.TryGetComponent(out DMBreakable breakable) || !breakable.enabled)
            {
                return DMText.Key("감쌀 물건을 잡거나 바라보고 써야 한다");
            }
            if (breakable.IsSturdy)
            {
                return DMText.Key("꿈이 찾는 물건이라 깨지지 않는다");
            }
            if (breakable.Padding > 0)
            {
                return DMText.Key("이미 감싸 놓은 물건이다");
            }
            breakable.ServerPad(hits);
            return null;
        }
    }
}
