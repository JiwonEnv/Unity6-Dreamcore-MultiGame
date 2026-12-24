using System.Collections;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>For the automatic runs (server): takes a weapon and drives a monster off with it, blow by blow, like a player would.</summary>
    public static class DMFightCheck
    {
        const int MostBlows = 40;

        /// <summary>Stands the doll in front of the monster, on free floor with nothing in between, looking at it.</summary>
        public static IEnumerator StandBefore(DMDoll doll, DMMonster monster, float distance)
        {
            Vector3 middle = monster.transform.position + Vector3.up;
            Vector3 best = monster.transform.position + monster.transform.forward * distance;
            // Beside one that is longer than it is wide, in front of any other.
            float sideFirst = monster.HalfLength > 0f ? 67.5f : 0f;
            for (int i = 0; i < 16; i++)
            {
                Vector3 way = Quaternion.Euler(0f, sideFirst + i * 22.5f, 0f) * monster.transform.forward;
                Vector3 at = middle + way * distance;
                if (!DMPhysics.StaticLinecast(middle, at + way * 0.5f, monster.transform, doll.transform)
                    && Physics.Raycast(at, Vector3.down, out RaycastHit floor, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && !Physics.CheckCapsule(at + Vector3.down * 0.5f, at + Vector3.up * 0.4f, 0.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    best = floor.point + Vector3.up * 0.05f;
                    break;
                }
            }
            Vector3 to = monster.transform.position - best;
            doll.ServerTeleport(best, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            if (doll.IsOwner)
            {
                doll.OwnerSetPitch(0f);
            }
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>The weapon comes to the hand; the grab itself is the real one.</summary>
        public static bool Take(DMDoll doll, DMWeapon weapon)
        {
            weapon.transform.SetPositionAndRotation(doll.EyePosition + doll.ViewRotation * Vector3.forward * 0.6f, doll.ViewRotation);
            weapon.Body.position = weapon.transform.position;
            Physics.SyncTransforms();
            return doll.Grab.ServerGrab(weapon, weapon.transform.position);
        }

        public static Vector3 AimAt(DMDoll doll, DMMonster monster) => monster.transform.position + Vector3.up * (monster.Height * 0.6f) - doll.EyePosition;

        /// <summary>Until it is gone or the weapon is empty.</summary>
        public static IEnumerator StrikeUntilGone(DMDoll doll, DMMonster monster)
        {
            for (int i = 0; i < MostBlows && !monster.Health.IsDefeated; i++)
            {
                if (!(doll.Grab.HeldTool is DMWeapon weapon) || weapon.IsEmpty)
                {
                    yield break;
                }
                doll.Grab.ServerUseTool(AimAt(doll, monster));
                yield return new WaitForSeconds(weapon.Data.cooldown);
            }
        }
    }
}
