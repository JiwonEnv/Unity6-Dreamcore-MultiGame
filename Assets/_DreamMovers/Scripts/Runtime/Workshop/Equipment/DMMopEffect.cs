using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>A mop of one's own: its key stands it on the floor in front, to be grabbed like the ones lying in a dream.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Equipment/Mop (대걸레)", fileName = "DMEffect_Mop")]
    public class DMMopEffect : DMEquipmentEffect
    {
        [SerializeField] NetworkObject mopPrefab;
        [Tooltip("인형 앞 이만큼(m) 떨어진 곳에 세운다.")]
        [SerializeField, Min(0.3f)] float distance = 1f;

        public override string Use(DMDollEquipment by)
        {
            Vector3 over = by.transform.position + Quaternion.Euler(0f, by.Doll.Yaw, 0f) * Vector3.forward * distance + Vector3.up * 0.6f;
            if (DMPhysics.StaticLinecast(by.Doll.EyePosition, over, by.transform)
                || !Physics.Raycast(over, Vector3.down, out RaycastHit floor, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || Physics.CheckCapsule(floor.point + Vector3.up * 0.35f, floor.point + Vector3.up * 1.2f, 0.25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return DMText.Key("대걸레를 놓을 자리가 없다");
            }
            // Its middle is this far above the head that stands on the floor.
            NetworkObject mop = Instantiate(mopPrefab, floor.point + Vector3.up * 0.73f, Quaternion.Euler(0f, by.Doll.Yaw, 0f));
            DMTakeHome.Mark(mop, by.Using);
            mop.Spawn(true);
            return null;
        }
    }
}
