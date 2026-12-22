using UnityEngine;

namespace DreamMovers
{
    [CreateAssetMenu(menuName = "Dream Movers/Equipment/Lamp (손전등)", fileName = "DMEffect_Lamp")]
    public class DMLampEffect : DMEquipmentEffect
    {
        [Tooltip("켜고 있으면 몬스터의 눈이 이만큼 빨리 알아챈다 (1이면 그대로).")]
        [SerializeField, Min(1f)] float spotScale = 1.6f;
        [Tooltip("불빛이 닿는 거리(m).")]
        [Min(1f)] public float range = 14f;
        [Range(10f, 120f)] public float angle = 55f;
        [Min(0f)] public float intensity = 6f;
        public Color color = new Color(1f, 0.93f, 0.78f);

        public override bool IsOn(DMDollEquipment by) => by.TryGetComponent(out DMDollLamp lamp) && lamp.IsOn;
        public override float SpotScale(DMDollEquipment by) => IsOn(by) ? spotScale : 1f;

        public override string Use(DMDollEquipment by)
        {
            if (by.TryGetComponent(out DMDollLamp lamp))
            {
                lamp.ServerSwitch();
            }
            return null;
        }
    }
}
