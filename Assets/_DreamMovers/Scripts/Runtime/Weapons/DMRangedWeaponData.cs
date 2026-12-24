using UnityEngine;

namespace DreamMovers
{
    /// <summary>A weapon that shoots: the first thing in line, with a little help for a near miss.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Weapons/Ranged (쏘는 무기)", fileName = "DMWeapon_NewRanged")]
    public class DMRangedWeaponData : DMWeaponData
    {
        [Header("쏘기")]
        [Tooltip("닿는 거리(m).")]
        [Min(1f)] public float range = 16f;
        [Tooltip("몬스터의 몸에서 이만큼(m) 빗나가도 맞은 것으로 친다.")]
        [Min(0f)] public float aimHelp = 0.15f;
        [Tooltip("날아가는 것이 보이는 속도(m/s).")]
        [Min(1f)] public float shotSpeed = 45f;
        [Min(0.01f)] public float shotSize = 0.06f;
        public Color shotColor = new Color(0.85f, 0.25f, 0.3f);

        public override DMMonster FindTarget(DMDoll by, Transform weapon, Vector3 aim, out Vector3 end)
        {
            Vector3 eye = by.EyePosition;
            end = eye + aim * range;
            if (DMPhysics.Linecast(eye, end, by.transform, weapon, out RaycastHit hit))
            {
                end = hit.point;
                var struck = hit.collider.GetComponentInParent<DMMonster>();
                if (struck != null && DMWeaponAim.CanBeHit(struck))
                {
                    return struck;
                }
            }
            DMMonster best = null;
            float nearest = Vector3.Distance(eye, end);
            foreach (DMMonster monster in DMMonster.All)
            {
                if (!DMWeaponAim.CanBeHit(monster))
                {
                    continue;
                }
                for (int i = 0; i < DMWeaponAim.CoreCount(monster); i++)
                {
                    float miss = DMWeaponAim.MissDistance(monster, i, eye, aim, nearest, out float along);
                    if (miss <= monster.Radius + aimHelp && along < nearest)
                    {
                        best = monster;
                        nearest = along;
                    }
                }
            }
            if (best != null)
            {
                end = eye + aim * nearest;
            }
            return best;
        }

        public override void ShowStrike(Vector3 from, Vector3 end) => DMWeaponShot.Fly(from, end, shotSpeed, shotSize, shotColor);
    }
}
