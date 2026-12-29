using System;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A drawn weapon. Holding the button draws it, letting go shoots; the longer the draw, the faster the shot. Every machine
    /// lets the same shot fly from the same start (<see cref="DMWeaponShot"/>), the holder's own at once; only what the
    /// server's does counts. The shots come out of the dream's own supply, shared by everyone (<see cref="DMGameState.ShotsLeft"/>).
    /// </summary>
    public class DMRangedWeapon : DMWeapon
    {
        /// <summary>The holder's machine and the messages may be this far apart (s).</summary>
        const float DrawSlack = 0.25f;

        readonly NetworkVariable<bool> drawn = new NetworkVariable<bool>();
        DMSlingBand band;
        DMShotPath path;
        /// <summary>Its holder's machine: the button is down.</summary>
        bool drawing;
        float drawingSince;
        /// <summary>Server: since when the holder says so.</summary>
        float serverDrawnAt;
        /// <summary>How many of the sounds of drawing it were heard this time.</summary>
        int drawHeard;
        /// <summary>Own shots that already fly here; the server's word about them needs no second one.</summary>
        int ownShots;

        public override Type DataType => typeof(DMRangedWeaponData);
        DMRangedWeaponData Own => (DMRangedWeaponData)Data;
        static int ShotsLeft => DMGameState.Instance != null ? DMGameState.Instance.ShotsLeft : 0;

        /// <summary>How far it is drawn right now (0..1), on this machine.</summary>
        public float Draw => drawing || drawn.Value ? Mathf.Clamp01((Time.time - drawingSince) / Own.drawSeconds) : 0f;

        public override DMToolHudState HudState => new DMToolHudState
        {
            Left = ShotsLeft, Total = DMGameState.Instance != null ? DMGameState.Instance.ShotsTotal : 0,
            Charge = Draw, Readiness = ShotsLeft > 0 ? Readiness : 1f, RefusedAt = RefusedAt
        };

        protected override void OnSetUp()
        {
            band = new DMSlingBand(Look, Own);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            drawn.OnValueChanged += OnDrawnChanged;
        }

        public override void OnNetworkDespawn()
        {
            drawn.OnValueChanged -= OnDrawnChanged;
            path?.Destroy();
            path = null;
            base.OnNetworkDespawn();
        }

        void OnDrawnChanged(bool before, bool now)
        {
            if (now && !drawing)
            {
                drawingSince = Time.time;
            }
        }

        // ---- Its holder's machine ----

        public override bool OwnerPress(DMDoll by)
        {
            if (ShotsLeft <= 0 || !HasUsesLeft)
            {
                Refuse();
                return false;
            }
            drawing = true;
            // Pressed a moment early, it is drawn as soon as the next one is in.
            drawingSince = Mathf.Max(Time.time, UsedAt + Data.cooldown);
            return false;
        }

        public override bool OwnerRelease(DMDoll by, Vector3 aim, out float power)
        {
            power = drawing ? Draw : 0f;
            drawing = false;
            if (power < Own.leastDraw || ShotsLeft <= 0 || !HasUsesLeft)
            {
                return false;
            }
            UsedAt = Time.time;
            if (!IsServer)
            {
                ownShots++;
                Own.Launch(by, transform, aim, power, out Vector3 from, out Vector3 velocity);
                DMWeaponShot.Fly(Own, by, from, velocity);
            }
            return true;
        }

        public override void OwnerCancel() => drawing = false;

        // ---- Server ----

        public override void ServerHold(bool on)
        {
            if (on && !drawn.Value)
            {
                serverDrawnAt = Time.time;
            }
            drawn.Value = on;
        }

        public override float ServerPower => drawn.Value ? Mathf.Clamp01((Time.time - serverDrawnAt + DrawSlack) / Own.drawSeconds) : 0f;

        public override void OnLetGo() => drawn.Value = false;

        protected override bool ServerCanUse(DMDoll by)
        {
            drawn.Value = false;
            return DMGameState.Instance != null && DMGameState.Instance.ServerTakeShot();
        }

        protected override void ServerStart(DMDoll by, Vector3 aim, float power)
        {
            UsedAt = Time.time;
            Own.Launch(by, transform, aim, power, out Vector3 from, out Vector3 velocity);
            DMWeaponShot.Fly(Own, by, from, velocity, true);
            ShotRpc(by.OwnerClientId, from, velocity);
        }

        [Rpc(SendTo.NotServer)]
        void ShotRpc(ulong shooter, Vector3 from, Vector3 velocity)
        {
            if (shooter == NetworkManager.LocalClientId && ownShots > 0)
            {
                ownShots--;
                return;
            }
            UsedAt = Time.time;
            DMWeaponShot.Fly(Own, DMDoll.ForClient(shooter), from, velocity);
        }

        // ---- Look ----

        public override void PoseInHand(Vector3 eye, Quaternion view)
        {
            float draw = Draw;
            // Up in front of the eye while it is drawn, and a short kick after the shot.
            float raised = Mathf.SmoothStep(0f, 1f, draw * 4f);
            float kick = Mathf.Clamp01(1f - (Time.time - UsedAt) / 0.18f);
            Vector3 at = Vector3.Lerp(Data.holdPosition, Own.aimPosition, raised) + new Vector3(0f, 0.02f, -0.05f) * kick;
            Look.SetPositionAndRotation(eye + view * at, view * Quaternion.Euler(Data.holdEuler * (1f - raised) + new Vector3(-12f * kick, 0f, 0f)));
            band.Pose(draw > 0f ? draw : Own.BandAfter(Time.time - UsedAt), ShotsLeft > 0 && Readiness >= 1f);
            HearDraw(draw);

            if (!drawing || !Own.showPath || Own.pathMaterial == null || Holder == null || !Holder.IsOwner || draw < Own.leastDraw)
            {
                path?.Hide();
                return;
            }
            path ??= new DMShotPath(Own.pathMaterial);
            Own.Launch(Holder, transform, Holder.ViewRotation * Vector3.forward, draw, out Vector3 from, out Vector3 velocity);
            path.Show(from, velocity, Physics.gravity * Own.drop, Holder.transform, transform);
        }

        /// <summary>On every machine: how far it is drawn can be heard.</summary>
        void HearDraw(float draw)
        {
            if (draw <= 0f)
            {
                drawHeard = 0;
                return;
            }
            int steps = Own.drawSounds + 1;
            int now = Mathf.FloorToInt(draw * steps);
            if (now <= drawHeard)
            {
                return;
            }
            drawHeard = now;
            DMSounds.Play(now == steps ? Own.readySound : Own.drawSound, Look.position, Mathf.Lerp(0.5f, 1f, (float)now / steps));
        }

        public override void PoseLoose()
        {
            drawHeard = 0;
            drawing = false;
            path?.Hide();
            band.Pose(0f, false);
        }
    }
}
