using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DreamMovers
{
    /// <summary>
    /// A swung weapon. The blade really goes from right to left in front of its holder, following where they look, and the
    /// server checks every step of the way: a monster it passes through is hurt and pushed, a thing it passes through is
    /// shoved along (and cracks like from any other knock). Each only once a swing; walls shield what is behind them.
    /// </summary>
    public class DMMeleeWeapon : DMWeapon
    {
        /// <summary>The blade starts this far from the eye (m), outside the doll itself.</summary>
        const float BladeStart = 0.3f;

        static readonly Collider[] Touched = new Collider[32];

        /// <summary>Server: whom and what this swing has hit already.</summary>
        readonly HashSet<Object> hit = new HashSet<Object>();
        DMDoll swinger;
        float swungAt;
        float progress;
        /// <summary>When this machine saw it catch on a monster.</summary>
        float caughtAt = -100f;
        DMSwingTrail trail;

        public override Type DataType => typeof(DMMeleeWeaponData);
        DMMeleeWeaponData Own => (DMMeleeWeaponData)Data;

        public override DMToolHudState HudState => new DMToolHudState { Readiness = Readiness, Charge = -1f, RefusedAt = RefusedAt };

        /// <summary>How long ago the swing started, as it is drawn: it stands still for a moment where it caught.</summary>
        float ShownAge
        {
            get
            {
                float age = Time.time - UsedAt;
                float caught = caughtAt - UsedAt;
                return caught < 0f || age < caught ? age : Mathf.Max(caught, age - Own.catchSeconds);
            }
        }

        protected override void OnSetUp()
        {
            trail = new DMSwingTrail(Look, Own);
        }

        public override bool OwnerPress(DMDoll by)
        {
            if (Readiness < 1f)
            {
                return false;
            }
            if (!HasUsesLeft)
            {
                Refuse();
                return false;
            }
            UsedAt = Time.time;
            return true;
        }

        protected override void ServerStart(DMDoll by, Vector3 aim, float power)
        {
            swinger = by;
            swungAt = Time.time;
            progress = 0f;
            hit.Clear();
            SwingRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        void SwingRpc()
        {
            // Its holder has seen it start already.
            if (Time.time - UsedAt > Data.cooldown * 0.8f)
            {
                UsedAt = Time.time;
            }
        }

        /// <summary>Late news of a swing that is over changes nothing.</summary>
        [Rpc(SendTo.ClientsAndHost)]
        void CaughtRpc()
        {
            if (Time.time - UsedAt < Own.windupSeconds + Own.swingSeconds)
            {
                caughtAt = Time.time;
            }
        }

        public override void OnLetGo() => swinger = null;

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || swinger == null)
            {
                return;
            }
            float now = Own.Progress(Time.time - swungAt);
            // Steps small enough that nothing fits between them.
            int steps = Mathf.CeilToInt((now - progress) * Own.halfAngle * 2f * Mathf.Deg2Rad * Own.reach / Mathf.Max(Own.thickness, 0.02f));
            for (int i = 1; i <= steps && swinger != null; i++)
            {
                Sweep(Mathf.Lerp(progress, now, (float)i / steps));
            }
            progress = now;
            if (progress >= 1f)
            {
                swinger = null;
            }
        }

        void Sweep(float at)
        {
            Vector3 eye = swinger.EyePosition;
            Quaternion view = swinger.ViewRotation;
            Vector3 blade = Own.Direction(view, at);
            Vector3 start = eye + blade * BladeStart;
            Vector3 tip = eye + blade * Own.reach;
            // The way the blade moves here.
            Vector3 way = (Own.Direction(view, at + 0.02f) - blade).normalized;

            for (int i = DMMonster.All.Count - 1; i >= 0; i--)
            {
                DMMonster monster = DMMonster.All[i];
                if (!hit.Contains(monster) && DMWeaponAim.CanBeHit(monster) && DMWeaponAim.Touches(monster, start, tip, Own.thickness, out Vector3 point, out _, out _)
                    && !DMPhysics.StaticLinecast(eye, point, swinger.transform, monster.transform))
                {
                    hit.Add(monster);
                    // Away from the holder and a little along with the swing.
                    if (Data.ServerStrike(monster, point, blade + way * 0.5f, swinger.Center, swinger))
                    {
                        CaughtRpc();
                    }
                }
            }

            int count = Physics.OverlapCapsuleNonAlloc(start, tip, Own.thickness, Touched, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Rigidbody body = Touched[i].attachedRigidbody;
                if (body == null || body.isKinematic || body == Tool.Body || hit.Contains(body))
                {
                    continue;
                }
                Vector3 point = Touched[i].ClosestPoint(eye + blade * Mathf.Min(Own.reach, Vector3.Distance(eye, body.worldCenterOfMass)));
                if (DMPhysics.StaticLinecast(eye, point, swinger.transform, body.transform))
                {
                    continue;
                }
                hit.Add(body);
                Shove(body, point, (way + blade * 0.4f + Vector3.up * 0.15f).normalized);
            }
        }

        void Shove(Rigidbody body, Vector3 point, Vector3 way)
        {
            float force = Mathf.Min(Own.push, body.mass * Own.mostPushSpeed);
            body.AddForceAtPosition(way * force, point, ForceMode.Impulse);
            DMSounds.PlayForEveryone(DMSoundCue.Bump, point, 0.7f);
            // After the push: the last crack takes the thing away.
            if (body.TryGetComponent(out DMImpactSensor sensor))
            {
                sensor.ServerKnock(force / body.mass, point);
            }
        }

        public override void PoseInHand(Vector3 eye, Quaternion view)
        {
            float age = ShownAge;
            Vector3 rest = eye + view * Data.holdPosition;
            Quaternion restTurn = view * Quaternion.Euler(Data.holdEuler);
            if (age < 0f || age >= Own.TotalSeconds)
            {
                Look.SetPositionAndRotation(rest, restTurn);
                trail.Draw(false);
                return;
            }
            // The hand reaches out from the shoulder so that the tip draws the arc the server checks.
            Vector3 tip = eye + Own.Direction(view, Own.Progress(age)) * Own.reach;
            Vector3 blade = (tip - (eye + view * Own.shoulder)).normalized;
            float back = age - Own.windupSeconds - Own.swingSeconds;
            float reach = age < Own.windupSeconds ? age / Own.windupSeconds : back > 0f ? 1f - back / Mathf.Max(Own.recoverSeconds, 0.01f) : 1f;
            reach = Mathf.SmoothStep(0f, 1f, reach);
            Look.SetPositionAndRotation(Vector3.Lerp(rest, tip - blade * Own.gripToTip, reach), Quaternion.Slerp(restTurn, Quaternion.LookRotation(blade, view * Vector3.up), reach));
            trail.Draw(age >= Own.windupSeconds && back < 0f);
        }

        public override void PoseLoose() => trail.Clear();
    }
}
