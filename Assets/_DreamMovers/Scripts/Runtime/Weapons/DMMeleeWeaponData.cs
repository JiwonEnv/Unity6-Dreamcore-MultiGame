using UnityEngine;

namespace DreamMovers
{
    /// <summary>A weapon that is swung: the nearest monster in front, within reach.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Weapons/Melee (근접 무기)", fileName = "DMWeapon_NewMelee")]
    public class DMMeleeWeaponData : DMWeaponData
    {
        [Header("닿는 범위")]
        [Tooltip("눈에서 몬스터의 몸까지 이 거리(m) 안이면 닿는다. 집사는 0.7m쯤에서 잡는다.")]
        [Min(0.5f)] public float reach = 2.1f;
        [Tooltip("보는 쪽에서 좌우로 이 각도 안이면 닿는다.")]
        [Range(5f, 90f)] public float halfAngle = 40f;

        public override DMMonster FindTarget(DMDoll by, Transform weapon, Vector3 aim, out Vector3 end)
        {
            Vector3 eye = by.EyePosition;
            end = eye + aim * reach;
            DMMonster best = null;
            float nearest = reach;
            foreach (DMMonster monster in DMMonster.All)
            {
                if (!DMWeaponAim.CanBeHit(monster))
                {
                    continue;
                }
                for (int i = 0; i < DMWeaponAim.CoreCount(monster); i++)
                {
                    Vector3 point = DMWeaponAim.NearestInCore(monster, i, eye);
                    Vector3 to = point - eye;
                    float distance = Mathf.Max(0f, to.magnitude - monster.Radius);
                    Vector3 flatAim = new Vector3(aim.x, 0f, aim.z);
                    to.y = 0f;
                    bool ahead = to.magnitude <= monster.Radius || Vector3.Angle(flatAim, to) <= halfAngle;
                    if (distance <= nearest && ahead && !DMPhysics.StaticLinecast(eye, point, by.transform, monster.transform))
                    {
                        best = monster;
                        nearest = distance;
                        end = point - (point - eye).normalized * monster.Radius;
                    }
                }
            }
            return best;
        }
    }
}
