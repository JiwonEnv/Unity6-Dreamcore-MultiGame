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
            LeaveCarousel(monster);
            Vector3 middle = monster.transform.position + Vector3.up;
            Vector3 best = monster.transform.position + monster.transform.forward * distance;
            // Beside one that is longer than it is wide, in front of any other.
            float sideFirst = monster.HalfLength > 0f ? 67.5f : 0f;
            for (int i = 0; i < 16; i++)
            {
                Vector3 way = Quaternion.Euler(0f, sideFirst + i * 22.5f, 0f) * monster.transform.forward;
                Vector3 at = middle + way * distance;
                if (IsClearOfCarousel(middle, at) && !DMPhysics.StaticLinecast(middle, at + way * 0.5f, monster.transform, doll.transform)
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

        /// <summary>A fight counts blows, and a wooden horse would take some: into a corner of the hall, away from the carousel.</summary>
        static void LeaveCarousel(DMMonster monster)
        {
            const float corner = 6.2f;
            DMCarousel carousel = DMCarousel.Current;
            if (carousel != null && Vector3.Distance(monster.transform.position, carousel.transform.position) < corner)
            {
                monster.ServerPlace(carousel.transform.TransformPoint(new Vector3(-corner, 0f, -corner)), monster.transform.eulerAngles.y);
                Physics.SyncTransforms();
            }
        }

        static bool IsClearOfCarousel(Vector3 from, Vector3 to)
        {
            DMCarousel carousel = DMCarousel.Current;
            if (carousel == null)
            {
                return true;
            }
            Vector3 middle = carousel.transform.position;
            middle.y = from.y;
            Vector3 way = to - from;
            float along = Mathf.Clamp01(Vector3.Dot(middle - from, way) / way.sqrMagnitude);
            return Vector3.Distance(from + way * along, middle) > carousel.Reach + DMDoll.Radius;
        }

        /// <summary>The weapon comes to the hand; the grab itself is the real one.</summary>
        public static bool Take(DMDoll doll, DMWeapon weapon)
        {
            weapon.transform.SetPositionAndRotation(doll.EyePosition + doll.ViewRotation * Vector3.forward * 0.6f, doll.ViewRotation);
            weapon.Tool.Body.position = weapon.transform.position;
            Physics.SyncTransforms();
            return doll.Grab.ServerGrab(weapon.Tool, weapon.transform.position);
        }

        /// <summary>From the eye to its chest; with a slingshot a little higher, for what the shot drops on the way.</summary>
        public static Vector3 AimAt(DMDoll doll, DMMonster monster)
        {
            Vector3 to = monster.transform.position + Vector3.up * (monster.Height * 0.6f) - doll.EyePosition;
            if (doll.Grab.HeldWork is DMRangedWeapon weapon)
            {
                var data = (DMRangedWeaponData)weapon.Data;
                float time = to.magnitude / data.SpeedAt(1f);
                to -= Physics.gravity * (data.drop * 0.5f * time * time);
            }
            return to;
        }

        /// <summary>From the use until it has met whatever it meets (s).</summary>
        public static float SecondsToLand(DMWeapon weapon) => weapon.Data is DMMeleeWeaponData melee ? melee.windupSeconds + melee.swingSeconds + 0.08f : 0.45f;

        /// <summary>Until it is gone or there is nothing left to shoot.</summary>
        public static IEnumerator StrikeUntilGone(DMDoll doll, DMMonster monster)
        {
            float distance = Vector3.Distance(doll.transform.position, monster.transform.position);
            for (int i = 0; i < MostBlows && !monster.Health.IsDefeated; i++)
            {
                if (Vector3.Distance(doll.transform.position, monster.transform.position) > distance + 0.35f)
                {
                    // Every blow shoves it back a little: go after it.
                    yield return StandBefore(doll, monster, distance);
                }
                if (!(doll.Grab.HeldWork is DMWeapon weapon) || (weapon is DMRangedWeapon && DMGameState.Instance.ShotsLeft == 0))
                {
                    yield break;
                }
                doll.Grab.ServerUseTool(AimAt(doll, monster));
                yield return new WaitForSeconds(Mathf.Max(weapon.Data.cooldown, SecondsToLand(weapon)));
            }
        }
    }
}
