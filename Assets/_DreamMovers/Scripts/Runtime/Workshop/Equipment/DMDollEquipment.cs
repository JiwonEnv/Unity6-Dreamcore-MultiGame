using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part of the doll: what its player took along (<see cref="DMLoadouts"/>) works through here. The owner asks, the server
    /// uses it; what an item does is its <see cref="DMEquipmentEffect"/>. Without this part dolls simply have no equipment.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMDoll))]
    public class DMDollEquipment : NetworkBehaviour, IDMExposure
    {
        public DMDoll Doll { get; private set; }

        /// <summary>Server: what is being used, for the effect that puts it into the dream.</summary>
        public DMEquipmentData Using { get; private set; }

        void Awake() => Doll = GetComponent<DMDoll>();

        public DMEquipmentData Item(int slot) => DMLoadouts.Instance != null && IsSpawned ? DMLoadouts.Instance.ItemOf(OwnerClientId, slot) : null;

        /// <summary>The first effect of this kind the doll carries, or null.</summary>
        public T Find<T>() where T : DMEquipmentEffect
        {
            for (int slot = 0; slot < DMLoadout.Slots; slot++)
            {
                DMEquipmentData item = Item(slot);
                if (item != null && item.effect is T effect)
                {
                    return effect;
                }
            }
            return null;
        }

        /// <summary>How far its footsteps are heard, against bare feet (1).</summary>
        public float FootstepScale
        {
            get
            {
                float scale = 1f;
                for (int slot = 0; slot < DMLoadout.Slots; slot++)
                {
                    DMEquipmentData item = Item(slot);
                    scale *= item != null && item.effect != null ? item.effect.FootstepScale(this) : 1f;
                }
                return scale;
            }
        }

        /// <summary>How fast eyes notice it, against a doll without equipment (1).</summary>
        public float SpotScale
        {
            get
            {
                float scale = 1f;
                for (int slot = 0; slot < DMLoadout.Slots; slot++)
                {
                    DMEquipmentData item = Item(slot);
                    scale *= item != null && item.effect != null ? item.effect.SpotScale(this) : 1f;
                }
                return scale;
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void UseRpc(byte slot) => ServerUse(slot);

        /// <summary>Server: true when it worked. If not, the player reads why.</summary>
        public bool ServerUse(int slot)
        {
            DMEquipmentData item = Item(slot);
            DMGameState state = DMGameState.Instance;
            if (!IsServer || item == null || item.effect == null || item.effect.IsWorn || Doll.IsDowned || Doll.IsHiding
                || state == null || state.RoundState != DMRoundState.Playing)
            {
                return false;
            }
            Using = item;
            string why = DMLoadouts.Instance.Of(OwnerClientId).IsUsed(slot) ? DMText.Pack($"{item.displayName}: 이번 꿈에서는 다 썼다") : item.effect.Use(this);
            if (why != null)
            {
                Doll.ServerTellOwner(why);
                return false;
            }
            DMSounds.PlayForEveryone(item.useSound, Doll.Center);
            DMLoadouts.Instance.ServerMarkUsed(OwnerClientId, slot);
            return true;
        }
    }
}
