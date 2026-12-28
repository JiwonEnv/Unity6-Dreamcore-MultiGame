using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: throws what hangs on the thread. Holding the button winds up, letting it go throws the way the doll looks; letting go of
    /// the thread first throws nothing. The server throws, and never harder than the button was held for. A thrown thing is a body
    /// like any other: it cracks, is heard and is delivered by the same rules. Numbers in <see cref="DMThrowSettings"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMDoll), typeof(DMGrab))]
    public class DMThrow : NetworkBehaviour, IDMToolHudSource
    {
        /// <summary>The holder's machine and the messages may be this far apart (s).</summary>
        const float WindUpSlack = 0.25f;

        [Tooltip("세기와 화면. 숫자는 이 에셋에서 바꾼다.")]
        [SerializeField] DMThrowSettings settings;

        DMDoll doll;
        DMGrab grab;
        DMShotPath path;
        /// <summary>Owner: what is being wound up, null when nothing is.</summary>
        DMValuable winding;
        float windingSince;
        /// <summary>Server: since when the owner says so; negative when it does not.</summary>
        float serverWindingSince = -1f;

        public DMThrowSettings Settings => settings;
        /// <summary>Owner: how far it is wound up (0..1).</summary>
        public float Power => winding != null ? Mathf.Clamp01((Time.time - windingSince) / settings.windUpSeconds) : 0f;

        // On the screen, around the crosshair, while it winds up.
        public string DisplayName => string.Empty;
        public DMToolHudData HudData => winding != null ? settings.hud : null;
        public DMToolHudState HudState => new DMToolHudState { Charge = Power, Readiness = 1f, RefusedAt = float.NegativeInfinity };

        void Awake()
        {
            doll = GetComponent<DMDoll>();
            grab = GetComponent<DMGrab>();
        }

        public override void OnNetworkDespawn()
        {
            winding = null;
            path?.Destroy();
            path = null;
        }

        /// <summary>What it could throw right now, on every machine.</summary>
        public DMValuable Throwable
        {
            get
            {
                DMValuable item = grab.HeldValuable;
                return settings.enabled && item != null && item.CanThrow ? item : null;
            }
        }

        // ---- Owner ----

        /// <summary>Owner, every frame, before the thread is let go.</summary>
        public void Step(in DMDollInput input)
        {
            if (winding != null && (input.GrabCancelled || Throwable != winding))
            {
                Stop();
            }
            if (input.ThrowPressed && winding == null && Throwable != null)
            {
                winding = Throwable;
                windingSince = Time.time;
                WindUpRpc(true);
            }
            if (input.ThrowReleased && winding != null)
            {
                ThrowRpc(doll.ViewRotation * Vector3.forward, Power);
                winding = null;
            }
            else if (input.GrabReleased && winding != null)
            {
                Stop();
            }
        }

        void Stop()
        {
            winding = null;
            WindUpRpc(false);
        }

        void FixedUpdate()
        {
            if (IsServer && IsSpawned)
            {
                // Seen by everyone, as the item itself moves.
                float wound = serverWindingSince < 0f ? 0f : Mathf.Clamp01((Time.time - serverWindingSince) / settings.windUpSeconds);
                grab.ServerDrawnIn = settings.drawBack * Mathf.SmoothStep(0f, 1f, wound);
            }
        }

        void LateUpdate()
        {
            if (winding == null || !settings.showPath || settings.pathMaterial == null)
            {
                path?.Hide();
                return;
            }
            path ??= new DMShotPath(settings.pathMaterial);
            Vector3 aim = doll.ViewRotation * Vector3.forward;
            path.Show(winding.transform.position, aim * settings.SpeedFor(winding.MassKg, Power), Physics.gravity, transform, winding.transform);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void WindUpRpc(bool on) => serverWindingSince = on ? Time.time : -1f;

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void ThrowRpc(Vector3 aim, float power)
        {
            float held = serverWindingSince < 0f ? 0f : (Time.time - serverWindingSince + WindUpSlack) / settings.windUpSeconds;
            serverWindingSince = -1f;
            ServerThrow(aim, Mathf.Min(power, held));
        }

        // ---- Server ----

        /// <summary>Server: throws what it holds that way, wound up this far (0..1). Whether it did.</summary>
        public bool ServerThrow(Vector3 aim, float power)
        {
            DMValuable item = Throwable;
            float length = aim.magnitude;
            if (!IsServer || item == null || doll.IsDowned || doll.IsHiding || !float.IsFinite(length) || length < 0.01f || !float.IsFinite(power))
            {
                return false;
            }
            aim /= length;
            grab.ServerDropHeld();
            // Friends who still hold it keep pulling: thrown together it goes further, against them it does not get far.
            float already = Mathf.Clamp(Vector3.Dot(item.Body.linearVelocity, aim), 0f, settings.carriedOver);
            item.Body.linearVelocity = aim * (settings.SpeedFor(item.MassKg, power) + already);
            DMSounds.PlayForEveryone(settings.sound, item.transform.position);
            return true;
        }
    }
}
