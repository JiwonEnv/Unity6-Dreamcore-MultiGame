using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    [CreateAssetMenu(menuName = "Dream Movers/Equipment/Decoy (미끼 오르골)", fileName = "DMEffect_Decoy")]
    public class DMDecoyEffect : DMEquipmentEffect
    {
        [SerializeField] NetworkObject decoyPrefab;
        [Tooltip("던지는 속도(m/s).")]
        [SerializeField, Min(0f)] float throwSpeed = 8f;
        [Tooltip("소리를 내는 시간(초). 끝나면 사라진다.")]
        [Min(0.5f)] public float seconds = 10f;
        [Tooltip("소리가 몬스터에게 들리는 거리(m).")]
        [Min(0f)] public float noiseRadius = 18f;
        [Min(0.1f)] public float noiseInterval = 1f;

        public override string Use(DMDollEquipment by)
        {
            Vector3 aim = by.Doll.ViewRotation * Vector3.forward;
            Vector3 hand = by.Doll.EyePosition + aim * 0.5f;
            if (DMPhysics.Linecast(by.Doll.EyePosition, hand + aim * 0.2f, by.transform, out _))
            {
                return DMText.Key("앞이 막혀 던질 수 없다");
            }
            NetworkObject decoy = Instantiate(decoyPrefab, hand, Quaternion.Euler(0f, by.Doll.Yaw, 0f));
            decoy.GetComponent<DMDecoy>().Configure(this);
            decoy.Spawn(true);
            decoy.GetComponent<Rigidbody>().linearVelocity = aim * throwSpeed + Vector3.up * 1.5f;
            return null;
        }
    }
}
