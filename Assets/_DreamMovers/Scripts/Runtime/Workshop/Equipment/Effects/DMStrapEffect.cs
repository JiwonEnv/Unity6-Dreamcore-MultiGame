using UnityEngine;

namespace DreamMovers
{
    [CreateAssetMenu(menuName = "Dream Movers/Equipment/Strap (담요 끈)", fileName = "DMEffect_Strap")]
    public class DMStrapEffect : DMEquipmentEffect
    {
        [Tooltip("드는 데 필요한 사람이 몇 명 줄어드는지 (적어도 한 명은 필요하다).")]
        [SerializeField, Range(1, 3)] int helpers = 1;

        public override string Use(DMDollEquipment by)
        {
            DMGrab grab = by.Doll.Grab;
            DMValuable item = grab.HeldOrAimedAt;
            if (item == null || item.IsFriend)
            {
                return DMText.Key("묶을 물건을 잡거나 바라보고 써야 한다");
            }
            if (item.IsStrapped)
            {
                return DMText.Key("이미 묶어 놓은 물건이다");
            }
            if (item.PeopleNeeded(grab.MaxLiftKg) < 2)
            {
                return DMText.Key("혼자서도 들 수 있는 물건이다");
            }
            item.ServerStrap(helpers);
            DMTakeHome.Tie(item, by.Using);
            return null;
        }
    }
}
