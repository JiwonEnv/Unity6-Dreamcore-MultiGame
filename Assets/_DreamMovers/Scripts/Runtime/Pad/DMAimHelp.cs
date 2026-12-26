using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A little help for aiming with a stick: the view turns slower over what can be taken or hit, and with a weapon in the
    /// hand it leans toward the monster while the stick is moved. Never for the mouse. Numbers: <see cref="DMPadSettings"/>.
    /// </summary>
    public static class DMAimHelp
    {
        /// <param name="look">What the stick asks for this frame, in degrees (x right, y up).</param>
        /// <returns>What the view turns instead.</returns>
        public static Vector2 Help(DMDoll doll, Vector2 look, float deltaTime)
        {
            if (!DMSettings.Current.aimHelp || look == Vector2.zero || doll == null || doll.Grab == null)
            {
                return look;
            }
            DMPadSettings pad = DMPadSettings.Current;
            if (!(doll.Grab.HeldTool is DMWeapon))
            {
                return doll.Grab.HeldValuable == null && doll.Grab.TraceForValuable() != null ? look * pad.slowdown : look;
            }
            Vector3 eye = doll.EyePosition;
            Vector3 aim = doll.ViewRotation * Vector3.forward;
            if (!FindMonster(doll, eye, aim, pad, out Vector3 body))
            {
                return look;
            }
            // How far the middle of it is to the right and up, seen from here.
            Vector3 there = Quaternion.Inverse(doll.ViewRotation) * (body - eye);
            var off = new Vector2(Mathf.Atan2(there.x, there.z), Mathf.Atan2(there.y, there.z)) * Mathf.Rad2Deg;
            return look * pad.slowdown + Vector2.ClampMagnitude(off, pad.pull * deltaTime);
        }

        /// <summary>The nearest one the aim passes by closely enough, in plain view.</summary>
        static bool FindMonster(DMDoll doll, Vector3 eye, Vector3 aim, DMPadSettings pad, out Vector3 body)
        {
            body = default;
            float nearest = 1f;
            foreach (DMMonster monster in DMMonster.All)
            {
                if (DMWeaponAim.CanBeHit(monster) && DMWeaponAim.Touches(monster, eye, eye + aim * pad.range, pad.margin, out _, out Vector3 axis, out float along)
                    && along < nearest && (!DMPhysics.Linecast(eye, axis, doll.transform, out RaycastHit hit) || hit.collider.GetComponentInParent<DMMonster>() == monster))
                {
                    nearest = along;
                    body = axis;
                }
            }
            return nearest < 1f;
        }
    }
}
