using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Equipment that is a tool for the hand (a weapon, a purifier): its key takes it out, straight into the hand.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Equipment/Weapon (무기)", fileName = "DMEffect_NewWeapon")]
    public class DMWeaponEffect : DMEquipmentEffect
    {
        [SerializeField] NetworkObject weaponPrefab;

        public override string Use(DMDollEquipment by)
        {
            DMDoll doll = by.Doll;
            if (doll.Grab.HeldValuable != null && doll.Grab.HeldTool == null)
            {
                return DMText.Key("들고 있는 것을 먼저 놓아야 한다");
            }
            Vector3 aim = doll.ViewRotation * Vector3.forward;
            if (DMPhysics.Linecast(doll.EyePosition, doll.EyePosition + aim * 0.7f, by.transform, out _))
            {
                return DMText.Key("앞이 막혀 꺼낼 수 없다");
            }
            NetworkObject weapon = Instantiate(weaponPrefab, doll.EyePosition + aim * 0.5f, doll.ViewRotation);
            DMTakeHome.Mark(weapon, by.Using);
            weapon.Spawn(true);
            Physics.SyncTransforms();
            if (!doll.Grab.ServerGrab(weapon.GetComponent<DMValuable>(), weapon.transform.position))
            {
                weapon.Despawn(true);
                return DMText.Key("주머니가 꽉 찼다");
            }
            return null;
        }
    }
}
