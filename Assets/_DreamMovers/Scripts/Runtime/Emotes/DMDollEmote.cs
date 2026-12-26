using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part of the doll: plays what its player picked on the wheel (<see cref="DMEmoteWheel"/>) on every machine, until it is
    /// over or the doll does something else. Which one it is goes over the network; how it moves is in <see cref="DMEmote"/>.
    /// </summary>
    [RequireComponent(typeof(DMDoll))]
    public class DMDollEmote : NetworkBehaviour
    {
        /// <summary>Back to standing straight takes this long (s).</summary>
        const float LeaveSeconds = 0.2f;
        const float Walking = 0.1f;

        [Tooltip("몸짓 바퀴에 들어가는 몸짓들.")]
        [SerializeField] DMEmoteSet set;

        /// <summary>Slot + 1 in the low byte, 0 for none; the high byte counts up, so the same one can come twice in a row.</summary>
        readonly NetworkVariable<ushort> picked = new NetworkVariable<ushort>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        DMDoll doll;
        float time;
        DMDollPose pose;
        DMDollPose leaving;
        float leavingFor;

        public DMEmoteSet Set => set;
        /// <summary>What it plays now, or null.</summary>
        public DMEmote Current { get; private set; }

        void Awake() => doll = GetComponent<DMDoll>();

        public override void OnNetworkSpawn()
        {
            picked.OnValueChanged += OnPicked;
            DMEmote running = set != null ? set.At(SlotOf(picked.Value)) : null;
            if (running != null && running.loops)
            {
                // Walked in on someone who has been at it for a while.
                Begin(running);
            }
        }

        public override void OnNetworkDespawn() => picked.OnValueChanged -= OnPicked;

        static int SlotOf(ushort value) => (value & 0xFF) - 1;

        /// <summary>Owner: does what is in this slot. False when there is nothing there, or no room for it in a wardrobe.</summary>
        public bool Play(int slot)
        {
            if (!IsOwner || set == null || set.At(slot) == null || doll.IsHiding)
            {
                return false;
            }
            picked.Value = (ushort)((((picked.Value >> 8) + 1) & 0xFF) << 8 | (slot + 1));
            return true;
        }

        /// <summary>Owner: enough of it.</summary>
        public void Stop()
        {
            if (SlotOf(picked.Value) >= 0)
            {
                picked.Value = (ushort)(picked.Value & 0xFF00);
            }
        }

        /// <summary>Owner, every frame: whoever goes off or reaches for something is done with it.</summary>
        public void StopWhenBusy(in DMDollInput input)
        {
            if (Current != null && (input.Move.sqrMagnitude > Walking * Walking || input.Jump || input.GrabPressed || input.Interact || doll.IsHiding))
            {
                Stop();
            }
        }

        void OnPicked(ushort before, ushort now)
        {
            DMEmote next = set != null ? set.At(SlotOf(now)) : null;
            if (next != null)
            {
                Begin(next);
            }
            else
            {
                Leave();
            }
        }

        void Begin(DMEmote emote)
        {
            Leave();
            Current = emote;
            time = 0f;
        }

        void Leave()
        {
            if (Current == null)
            {
                return;
            }
            Current = null;
            leaving = pose;
            // The short way round, whatever it turned.
            leaving.turn = Mathf.DeltaAngle(0f, leaving.turn);
            leavingFor = LeaveSeconds;
        }

        /// <summary>Every frame, everywhere: how it bends the body now.</summary>
        public DMDollPose Step(float deltaTime)
        {
            pose = default;
            if (Current != null)
            {
                time += deltaTime;
                pose = Current.PoseAt(time);
                if (!Current.loops && time >= Current.seconds)
                {
                    Leave();
                    if (IsOwner)
                    {
                        Stop();
                    }
                }
            }
            if (leavingFor > 0f)
            {
                leavingFor = Mathf.Max(0f, leavingFor - deltaTime);
                DMDollPose rest = leaving * Mathf.SmoothStep(0f, 1f, leavingFor / LeaveSeconds);
                return Current != null ? pose + rest : rest;
            }
            return pose;
        }
    }
}
