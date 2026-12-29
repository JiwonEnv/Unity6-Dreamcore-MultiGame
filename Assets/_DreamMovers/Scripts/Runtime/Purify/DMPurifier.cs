using System;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A tool's work: it plays for as long as its button is down. A frightened antique it points at grows calmer
    /// (<see cref="DMFear"/>), and everything with ears hears it. The server decides what it reaches.
    /// </summary>
    public class DMPurifier : DMToolWork
    {
        readonly NetworkVariable<bool> playing = new NetworkVariable<bool>();
        /// <summary>Its holder's machine: the button is down.</summary>
        bool pressed;
        /// <summary>With the button down it has pointed at something frightened: whoever just calmed it needs no lesson.</summary>
        bool foundOne;
        float nextSound;
        Transform crank;
        float turned;
        float raised;
        DMCalmingNotes notes;

        public override Type DataType => typeof(DMPurifierData);
        DMPurifierData Own => (DMPurifierData)Tool.ToolData;

        bool Plays => pressed || playing.Value;

        public override DMToolHudState HudState
        {
            get
            {
                DMFear target = Holder != null ? Target(Holder) : null;
                foundOne |= pressed && target != null;
                return new DMToolHudState
                {
                    Charge = target != null ? target.Calm : 0f,
                    Readiness = 1f,
                    RefusedAt = -100f,
                    Blocked = !HasUsesLeft ? DMText.Of("다 써서 이제 쓸 수 없다") : pressed && !foundOne ? DMText.Of("겁먹은 물건에 대야 한다") : null
                };
            }
        }

        protected override void OnSetUp()
        {
            crank = Look.Find(Own.turningPiece);
            notes = new DMCalmingNotes(Own);
        }

        public override void OnNetworkDespawn()
        {
            notes.Destroy();
            base.OnNetworkDespawn();
        }

        public override void OnDestroy()
        {
            notes?.Destroy();
            base.OnDestroy();
        }

        // ---- Its holder's machine ----

        public override bool OwnerPress(DMDoll by)
        {
            pressed = HasUsesLeft;
            foundOne = false;
            return false;
        }

        public override bool OwnerRelease(DMDoll by, Vector3 aim, out float power)
        {
            pressed = false;
            return base.OwnerRelease(by, aim, out power);
        }

        public override void OwnerCancel() => pressed = false;

        // ---- Server ----

        public override void ServerHold(bool on) => playing.Value = on && DMMonster.RoundIsOn && HasUsesLeft;

        public override void OnLetGo() => playing.Value = false;

        void Update()
        {
            if (!IsSpawned || !IsServer || !playing.Value || Holder == null)
            {
                return;
            }
            if (!DMMonster.RoundIsOn || !HasUsesLeft || Holder.IsDowned || Holder.IsHiding)
            {
                playing.Value = false;
                return;
            }
            if (Time.time >= nextSound)
            {
                nextSound = Time.time + Own.soundEvery;
                DMSounds.PlayForEveryone(Own.playSound, Holder.Center);
                DMNoise.Report(Holder.Center, Own.noiseRadius, Holder.gameObject, DMNoiseKind.Lullaby);
            }
            DMFear target = Target(Holder);
            if (target != null)
            {
                target.ServerSoothe(Time.deltaTime / Own.seconds);
                if (!target.IsScared)
                {
                    DMDeeds.Add(Holder.OwnerClientId, DMDeed.Soothed);
                    DMSounds.PlayForEveryone(DMSoundCue.Purified, target.transform.position);
                    if (Uses != null)
                    {
                        Uses.ServerTake();
                    }
                }
            }
        }

        /// <summary>The frightened antique this doll points at: the one closest to where it looks, within reach, with no wall between.</summary>
        DMFear Target(DMDoll by)
        {
            Vector3 eye = by.EyePosition;
            Vector3 aim = by.ViewRotation * Vector3.forward;
            DMFear best = null;
            float least = float.MaxValue;
            foreach (DMFear fear in DMFear.Scared)
            {
                Vector3 to = fear.transform.position - eye;
                float half = fear.Item.Size.magnitude * 0.5f;
                float along = Mathf.Clamp(Vector3.Dot(to, aim), 0f, Own.reach + half);
                float off = Vector3.Distance(to, aim * along) - half;
                if (off <= Own.leeway && off < least && !DMPhysics.StaticLinecast(eye, fear.transform.position, by.transform, fear.transform))
                {
                    best = fear;
                    least = off;
                }
            }
            return best;
        }

        // ---- Look ----

        public override void PoseInHand(Vector3 eye, Quaternion view)
        {
            raised = Mathf.MoveTowards(raised, Plays ? 1f : 0f, Time.deltaTime * 6f);
            float up = Mathf.SmoothStep(0f, 1f, raised);
            Look.SetPositionAndRotation(eye + view * Vector3.Lerp(Own.holdPosition, Own.playPosition, up), view * Quaternion.Slerp(Quaternion.Euler(Own.holdEuler), Quaternion.identity, up));
            if (Plays && crank != null)
            {
                turned = Mathf.Repeat(turned + Own.turnSpeed * Time.deltaTime, 360f);
                // Around its own axle: the piece turns where it sits.
                crank.localRotation = Quaternion.Euler(turned, 0f, 0f);
            }
            DMFear target = Plays ? Target(Holder) : null;
            notes.Fly(Plays, Look.position + view * Vector3.up * 0.1f, target != null ? target.transform.position : (Vector3?)null);
        }

        public override void PoseLoose()
        {
            pressed = false;
            raised = 0f;
            notes.Hide();
        }
    }
}
