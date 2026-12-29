using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Striking with a tool (<see cref="DMToolWork"/>). Its numbers are in its <see cref="DMWeaponData"/>; how it strikes is in the subclass. The server
    /// decides what it hits and when it may be used again.
    /// </summary>
    public abstract class DMWeapon : DMToolWork
    {
        /// <summary>Server: when it may be used again.</summary>
        float nextUse;

        public DMWeaponData Data => (DMWeaponData)Tool.ToolData;

        /// <summary>When this machine last saw it used (<see cref="Time.time"/>).</summary>
        protected float UsedAt { get; set; } = -100f;
        /// <summary>When its holder last tried in vain.</summary>
        protected float RefusedAt { get; set; } = -100f;

        /// <summary>0 right after a use, 1 when it can be used again.</summary>
        protected float Readiness => Mathf.Clamp01((Time.time - UsedAt) / Data.cooldown);

        public override void ServerUse(DMDoll by, Vector3 aim, float power)
        {
            if (!IsServer || Time.time < nextUse || !DMMonster.RoundIsOn || !HasUsesLeft || !ServerCanUse(by))
            {
                return;
            }
            // A little early is fine: the holder's machine counts for itself.
            nextUse = Time.time + Data.cooldown * 0.9f;
            DMSounds.PlayForEveryone(Data.useSound, by.Center);
            DMNoise.Report(by.Center, Data.noiseRadius, by.gameObject, DMNoiseKind.Weapon);
            ServerStart(by, aim, power);
            if (Uses != null)
            {
                Uses.ServerTake();
            }
        }

        /// <summary>Its holder's machine: a try in vain, seen and heard.</summary>
        protected void Refuse()
        {
            RefusedAt = Time.time;
            DMSounds.Play(DMSoundCue.Click);
        }

        /// <summary>Server: anything that keeps it from working now (nothing left), told to the holder.</summary>
        protected virtual bool ServerCanUse(DMDoll by) => true;

        /// <summary>Server: it is used now.</summary>
        protected abstract void ServerStart(DMDoll by, Vector3 aim, float power);
    }
}
