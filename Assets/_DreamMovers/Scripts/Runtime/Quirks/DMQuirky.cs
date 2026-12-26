using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: an antique may have a quirk. The server gives it one before it appears and lets it act while somebody carries it;
    /// everyone sees which it is (<see cref="DMQuirkLook"/>). Without this part, or without a quirk, it is an antique like any other.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMValuable))]
    public class DMQuirky : NetworkBehaviour
    {
        /// <summary>The thread jerks: a short burst is not carrying fast.</summary>
        const float SpeedSettles = 0.25f;

        [SerializeField] DMQuirkSet set;

        readonly NetworkVariable<byte> number = new NetworkVariable<byte>();
        byte startNumber;
        DMValuable item;
        float speed;
        float actIn;
        /// <summary>Server: it has given notice and acts then, or null.</summary>
        float? actsAt;

        public DMQuirkSet Set => set;
        /// <summary>Null: none.</summary>
        public DMQuirk Quirk => set != null ? set.Numbered(number.Value) : null;

        void Awake() => item = GetComponent<DMValuable>();

        /// <summary>Server, before Spawn: it has this one (null: none) and is worth more for it.</summary>
        public void Give(DMQuirk quirk)
        {
            startNumber = quirk != null ? set.NumberOf(quirk) : (byte)0;
            if (quirk != null)
            {
                item.MakeWorth(quirk.value);
            }
        }

        /// <summary>Server: another one from now on, for the same money.</summary>
        public void ServerChange(DMQuirk quirk)
        {
            number.Value = quirk != null ? set.NumberOf(quirk) : (byte)0;
            Rest();
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                number.Value = startNumber;
                Rest();
            }
        }

        void Rest()
        {
            actsAt = null;
            actIn = Quirk != null ? Quirk.NextIn : 0f;
        }

        void FixedUpdate()
        {
            DMQuirk quirk = Quirk;
            if (!IsSpawned || !IsServer || quirk == null || !quirk.Acts)
            {
                return;
            }
            if (item.NumHolders == 0 || item.IsPocketed)
            {
                // Let go in time: it calms down.
                actsAt = null;
                speed = 0f;
                return;
            }
            if (actsAt.HasValue)
            {
                if (Time.time >= actsAt.Value)
                {
                    Act(quirk);
                }
                return;
            }
            speed = Mathf.Lerp(speed, item.Body.linearVelocity.magnitude, Time.fixedDeltaTime / SpeedSettles);
            if (speed < quirk.calmBelow || (actIn -= Time.fixedDeltaTime) > 0f)
            {
                return;
            }
            if (quirk.warnSeconds > 0f)
            {
                actsAt = Time.time + quirk.warnSeconds;
                DMSounds.PlayForEveryone(quirk.warnSound, transform.position);
            }
            else
            {
                Act(quirk);
            }
        }

        void Act(DMQuirk quirk)
        {
            Rest();
            DMSounds.PlayForEveryone(quirk.sound, transform.position);
            if (quirk.noise > 0f)
            {
                DMNoise.Report(transform.position, quirk.noise, gameObject);
            }
            if (quirk.kick > 0f)
            {
                Vector3 away = Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward;
                item.Body.AddForce((away + Vector3.up * 0.4f) * quirk.kick, ForceMode.VelocityChange);
            }
        }
    }
}
