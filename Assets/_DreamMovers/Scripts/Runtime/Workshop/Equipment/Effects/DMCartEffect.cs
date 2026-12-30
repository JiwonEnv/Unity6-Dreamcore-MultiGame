using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    [CreateAssetMenu(menuName = "Dream Movers/Equipment/Cart (손수레)", fileName = "DMEffect_Cart")]
    public class DMCartEffect : DMEquipmentEffect
    {
        [SerializeField] NetworkObject cartPrefab;
        [Tooltip("인형 앞 이만큼(m) 떨어진 곳에 내려놓는다.")]
        [SerializeField, Min(0.5f)] float distance = 1.5f;
        [Tooltip("실은 물건은 이만큼 더 세게 부딪혀야 금이 간다 (1이면 그대로).")]
        [Min(1f)] public float cushion = 2.5f;
        [Tooltip("이보다 빨리(m/s) 구르면 소리가 난다.")]
        [Min(0f)] public float quietSpeed = 0.8f;
        [Tooltip("구르는 소리가 몬스터에게 들리는 거리(m).")]
        [Min(0f)] public float noiseRadius = 6f;
        [Min(0.1f)] public float noiseInterval = 0.6f;

        public override string Use(DMDollEquipment by)
        {
            Quaternion facing = Quaternion.Euler(0f, by.Doll.Yaw, 0f);
            Vector3 over = by.transform.position + facing * Vector3.forward * distance + Vector3.up * 0.6f;
            Vector3 half = DMCart.OuterSize * 0.5f;
            if (DMPhysics.StaticLinecast(by.Doll.EyePosition, over, by.transform)
                || !Physics.Raycast(over, Vector3.down, out RaycastHit floor, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || Physics.CheckBox(floor.point + Vector3.up * (half.y + 0.05f), half, facing, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return DMText.Key("손수레를 놓을 자리가 없다");
            }
            NetworkObject cart = Instantiate(cartPrefab, floor.point + Vector3.up * (DMCart.TrayHeight + 0.02f), facing);
            cart.GetComponent<DMCart>().Configure(this);
            DMTakeHome.Mark(cart, by.Using);
            cart.Spawn(true);
            return null;
        }
    }
}
