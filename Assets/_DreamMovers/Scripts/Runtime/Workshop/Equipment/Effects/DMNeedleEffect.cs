using UnityEngine;

namespace DreamMovers
{
    [CreateAssetMenu(menuName = "Dream Movers/Equipment/Needle (응급 바늘)", fileName = "DMEffect_Needle")]
    public class DMNeedleEffect : DMEquipmentEffect
    {
        [Tooltip("이 거리(m) 안의 가장 가까운 솜뭉치를 꿰맨다.")]
        [SerializeField, Min(0.5f)] float reach = 3f;

        public override string Use(DMDollEquipment by)
        {
            DMCottonBall nearest = null;
            float best = reach;
            foreach (DMCottonBall ball in DMCottonBall.Balls)
            {
                float distance = Vector3.Distance(ball.transform.position, by.Doll.Center);
                if (distance <= best && !DMPhysics.StaticLinecast(by.Doll.EyePosition, ball.transform.position, by.transform))
                {
                    best = distance;
                    nearest = ball;
                }
            }
            if (nearest == null)
            {
                return DMText.Key("가까이에 꿰맬 솜뭉치가 없다");
            }
            // Where the ball lies, or where the helper stands when that is under a table or against a wall.
            Vector3 feet = nearest.transform.position + Vector3.down * (nearest.Size.y * 0.5f - 0.05f);
            if (!DMDollMover.FitsAt(feet))
            {
                feet = by.transform.position;
            }
            if (!nearest.ServerReviveAt(feet))
            {
                return DMText.Key("지금은 살릴 수 없다");
            }
            DMDeeds.Add(by.Doll.OwnerClientId, DMDeed.Revived);
            return null;
        }
    }
}
