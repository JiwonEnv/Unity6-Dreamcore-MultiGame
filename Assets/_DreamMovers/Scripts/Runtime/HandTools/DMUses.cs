using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: a tool that can be used only so often in a dream. The tool asks <see cref="HasLeft"/> and tells what it did
    /// (<see cref="ServerTake"/>); the server counts and everyone sees it. A tool without this part never runs out.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMValuable))]
    public class DMUses : NetworkBehaviour, IDMCardNote
    {
        /// <summary>Of a use: only for rounding. The last stain can be wiped away whole.</summary>
        const float Slack = 0.001f;

        [SerializeField] DMUseSettings settings;

        readonly NetworkVariable<int> left = new NetworkVariable<int>();
        float used;
        float goneAt;

        public DMUseSettings Settings => settings;
        public bool IsLimited => settings != null && settings.uses > 0;
        public bool HasLeft => !IsLimited || left.Value > 0;
        /// <summary>Uses it still has; one begun counts until it is done.</summary>
        public int Left => left.Value;

        public override void OnNetworkSpawn()
        {
            if (IsServer && IsLimited)
            {
                left.Value = settings.uses;
            }
        }

        /// <summary>Server: it did this much (1: a whole use).</summary>
        public void ServerTake(float uses = 1f)
        {
            if (!IsServer || !IsLimited || uses <= 0f || left.Value <= 0)
            {
                return;
            }
            used += uses;
            left.Value = Mathf.Max(0, Mathf.CeilToInt(settings.uses - used - Slack));
            if (left.Value == 0 && settings.whenUsedUp == DMUsedUp.Gone)
            {
                goneAt = Time.time + settings.goneAfter;
            }
        }

        void Update()
        {
            if (goneAt <= 0f || Time.time < goneAt || !IsSpawned)
            {
                return;
            }
            goneAt = 0f;
            var tool = GetComponent<DMValuable>();
            foreach (DMDoll doll in DMDoll.All)
            {
                if (doll.Grab.HeldValuable == tool)
                {
                    doll.Grab.ServerDropHeld();
                }
            }
            NetworkObject.Despawn(true);
        }

        // ---- On its card ----

        public int CardNoteState => IsLimited ? 1 + left.Value : 0;
        public bool IsCardNoteUrgent => IsLimited && left.Value == 0;
        public string CardNote => !IsLimited ? null : left.Value > 0 ? DMText.With($"앞으로 {left.Value}번 쓸 수 있다") : DMText.Of("다 써서 이제 쓸 수 없다");
    }
}
