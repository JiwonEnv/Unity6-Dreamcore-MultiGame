using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part of the doll: a few slots for tools and small antiques. One slot at a time is chosen; what is in it is in the hand,
    /// the rest is out of sight and cannot break. What lies in a slot stays the same networked object, only hidden
    /// (<see cref="DMValuable.IsPocketed"/>), so cracks and wrapping stay as they are and latecomers see the same. The owner
    /// asks, the server decides. Without this part a tool simply stays in the hand and antiques on the thread.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(60)] // After the camera, so what is in the hand does not trail behind the view.
    [RequireComponent(typeof(DMDoll), typeof(DMGrab))]
    public class DMPocket : NetworkBehaviour
    {
        /// <summary>Nothing chosen: empty hands.</summary>
        public const int None = -1;

        [SerializeField] DMPocketSettings settings;

        NetworkList<NetworkObjectReference> slots;
        readonly NetworkVariable<sbyte> chosen = new NetworkVariable<sbyte>(None);

        DMDoll doll;
        DMGrab grab;
        /// <summary>What this machine draws in the hand right now.</summary>
        DMValuable shown;
        /// <summary>Owner: the slot asked for last, until the server has answered; so the wheel does not wait for it.</summary>
        int asked = None;
        float askedUntil;
        const float AnswerSeconds = 0.3f;

        public DMPocketSettings Settings => settings;
        public int Count => slots.Count;
        public int Chosen => chosen.Value;
        /// <summary>The chosen slot as its owner's screen shows it: at once.</summary>
        public int Selected => IsOwner && Time.unscaledTime < askedUntil ? asked : chosen.Value;

        void Awake()
        {
            slots = new NetworkList<NetworkObjectReference>();
            doll = GetComponent<DMDoll>();
            grab = GetComponent<DMGrab>();
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                for (int i = 0; i < settings.slots; i++)
                {
                    slots.Add(default);
                }
            }
        }

        public override void OnNetworkDespawn()
        {
            Hide();
            if (IsServer && !NetworkManager.ShutdownInProgress)
            {
                ServerEmpty();
            }
        }

        /// <summary>What is in this slot, on every machine; null when it is empty.</summary>
        public DMValuable Item(int slot) => slot >= 0 && slot < slots.Count && slots[slot].TryGet(out NetworkObject item) ? item.GetComponent<DMValuable>() : null;

        /// <summary>The antique of the chosen slot. A tool there is held like any tool (<see cref="DMGrab.HeldTool"/>).</summary>
        public DMValuable InHand
        {
            get
            {
                DMValuable item = Item(chosen.Value);
                return item != null && item.IsPocketed ? item : null;
            }
        }

        public int SlotOf(DMValuable item)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (item != null && Item(i) == item)
                {
                    return i;
                }
            }
            return None;
        }

        // ---- Owner ----

        /// <summary>The slot's key: into the hand with it, or away with it if it is there already.</summary>
        public void Choose(int slot)
        {
            if (slot < slots.Count)
            {
                Ask(slot == Selected ? None : slot);
            }
        }

        /// <summary>The wheel: one slot on or back.</summary>
        public void Scroll(int by)
        {
            int from = Selected == None && by < 0 ? slots.Count : Selected;
            Ask((from + by + slots.Count) % slots.Count);
        }

        void Ask(int slot)
        {
            if (OnThread != null)
            {
                return;
            }
            asked = slot;
            askedUntil = Time.unscaledTime + AnswerSeconds;
            ChooseRpc((sbyte)slot);
        }

        /// <summary>What hangs on the doll's thread; a tool in the hand does not.</summary>
        DMValuable OnThread => grab.HeldTool == null ? grab.HeldValuable : null;

        /// <summary>What hangs on the thread, or what the doll looks at, goes into the pocket. False when there is nothing to try.</summary>
        public bool TryStore()
        {
            DMValuable held = OnThread;
            if (held != null)
            {
                StoreRpc(held.NetworkObject, held.transform.position);
                return true;
            }
            DMValuable item = grab.TraceForValuable(out Vector3 point);
            if (!settings.Fits(item))
            {
                return false;
            }
            StoreRpc(item.NetworkObject, point);
            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void ChooseRpc(sbyte slot) => ServerChoose(slot);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void StoreRpc(NetworkObjectReference target, Vector3 point)
        {
            if (target.TryGet(out NetworkObject item))
            {
                ServerStore(item.GetComponent<DMValuable>(), point);
            }
        }

        /// <summary>The antique in the hand goes onto the thread, to be carried and placed like any other.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void TakeOutRpc() => ServerTakeOut();

        /// <summary>What is in the hand is laid on the floor.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void DropRpc() => ServerDrop();

        // ---- Server ----

        bool Usable => IsServer && IsSpawned && !doll.IsDowned && !doll.IsHiding;

        /// <summary>Server: this slot, or <see cref="None"/>. Not while something hangs on the thread.</summary>
        public void ServerChoose(int slot)
        {
            Tidy();
            if (!Usable || slot < None || slot >= slots.Count || slot == chosen.Value || OnThread != null)
            {
                return;
            }
            ServerPutAway();
            chosen.Value = (sbyte)slot;
            if (Item(slot) is IDMHandTool)
            {
                DMValuable tool = Item(slot);
                tool.ServerPocket(false);
                grab.ServerHold(tool);
            }
            DMSounds.PlayForEveryone(DMSoundCue.Grab, doll.Center);
        }

        /// <summary>Server: empty hands; what was in them stays in its slot.</summary>
        public void ServerPutAway()
        {
            Tidy();
            DMValuable tool = Item(chosen.Value);
            if (tool != null && !tool.IsPocketed)
            {
                grab.ServerDropHeld();
                tool.ServerPocket(true);
            }
            chosen.Value = None;
        }

        /// <summary>Server: a slot for something to come, the chosen one first; <see cref="None"/> when all are full.</summary>
        int FreeSlot()
        {
            Tidy();
            if (chosen.Value != None && Item(chosen.Value) == null)
            {
                return chosen.Value;
            }
            for (int i = 0; i < slots.Count; i++)
            {
                if (Item(i) == null)
                {
                    return i;
                }
            }
            return None;
        }

        /// <summary>Server: a tool is about to be taken into the hand. False (and the player reads why) when there is no slot for it.</summary>
        public bool ServerMakeRoom(DMValuable tool)
        {
            int slot = FreeSlot();
            if (slot == None)
            {
                doll.ServerTellOwner(DMText.Key("주머니가 꽉 찼다"));
                return false;
            }
            ServerPutAway();
            slots[slot] = tool.NetworkObject;
            chosen.Value = (sbyte)slot;
            return true;
        }

        /// <summary>Server: into the pocket. It has to be on this doll's thread alone, or within its reach.</summary>
        public bool ServerStore(DMValuable item, Vector3 point)
        {
            if (!Usable || item == null || item.IsPocketed)
            {
                return false;
            }
            if (item is IDMHandTool)
            {
                return grab.ServerGrab(item, point);
            }
            if (!settings.Fits(item))
            {
                doll.ServerTellOwner(item.IsScared ? DMText.Key("겁먹은 물건은 주머니에 들어가지 않는다") : DMText.Key("주머니에 넣기에는 너무 크다"));
                return false;
            }
            int slot = FreeSlot();
            if (slot == None)
            {
                doll.ServerTellOwner(DMText.Key("주머니가 꽉 찼다"));
                return false;
            }
            bool mine = grab.HeldValuable == item;
            if (item.NumHolders > (mine ? 1 : 0) || (!mine && !grab.ServerReaches(item, point)))
            {
                return false;
            }
            if (mine)
            {
                grab.ServerDropHeld();
            }
            item.ServerPocket(true);
            slots[slot] = item.NetworkObject;
            DMSounds.PlayForEveryone(DMSoundCue.Grab, doll.Center);
            return true;
        }

        /// <summary>Server: the antique in the hand onto the thread.</summary>
        public bool ServerTakeOut()
        {
            DMValuable item = InHand;
            if (!Usable || item == null || grab.HeldValuable != null)
            {
                return false;
            }
            Vector3 eye = doll.EyePosition;
            Vector3 aim = doll.ViewRotation * Vector3.forward;
            float room = grab.NearestHold;
            float half = item.Size.magnitude * 0.5f;
            if (DMPhysics.Linecast(eye, eye + aim * (room + half), transform, out RaycastHit wall))
            {
                room = wall.distance - half;
            }
            if (room < 0.3f)
            {
                doll.ServerTellOwner(DMText.Key("앞이 막혀 꺼낼 수 없다"));
                return false;
            }
            slots[chosen.Value] = default;
            Release(item, eye + aim * room);
            grab.ServerHold(item);
            return true;
        }

        /// <summary>Server: what is in the hand onto the floor.</summary>
        public void ServerDrop()
        {
            Tidy();
            DMValuable item = Item(chosen.Value);
            if (!Usable || item == null)
            {
                return;
            }
            slots[chosen.Value] = default;
            if (item.IsPocketed)
            {
                Release(item, Floor(item, doll.transform.forward * settings.dropDistance));
            }
            else
            {
                grab.ServerDropHeld();
            }
        }

        /// <summary>Server: everything out and laid down, around the doll (it was caught, or its player left).</summary>
        public void ServerEmpty()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                DMValuable item = Item(i);
                if (item == null || !item.IsSpawned)
                {
                    continue;
                }
                if (item.IsPocketed)
                {
                    Release(item, Floor(item, Quaternion.Euler(0f, 360f * i / slots.Count, 0f) * transform.forward * settings.dropDistance));
                }
                else
                {
                    grab.ServerDropHeld();
                }
                if (IsSpawned)
                {
                    slots[i] = default;
                }
            }
        }

        static void Release(DMValuable item, Vector3 at)
        {
            item.ServerPlace(at, Quaternion.identity);
            item.ServerPocket(false);
        }

        /// <summary>On the floor that far from the doll, or as far as the way is free. Laid down, not dropped: it does not crack.</summary>
        Vector3 Floor(DMValuable item, Vector3 offset)
        {
            Vector3 from = doll.Center;
            float half = item.Size.magnitude * 0.5f;
            float free = DMPhysics.Linecast(from, from + offset.normalized * (offset.magnitude + half), transform, out RaycastHit wall) ? Mathf.Max(0f, wall.distance - half) : offset.magnitude;
            Vector3 over = from + offset.normalized * free;
            float up = item.Size.y * 0.5f + 0.02f;
            return Physics.Raycast(over, Vector3.down, out RaycastHit floor, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? floor.point + Vector3.up * up : over;
        }

        /// <summary>Server: slots whose thing is gone, or no longer in this hand, are empty.</summary>
        void Tidy()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].NetworkObjectId == 0)
                {
                    continue;
                }
                DMValuable item = Item(i);
                if (item == null || (!item.IsPocketed && grab.HeldValuable != item))
                {
                    slots[i] = default;
                }
            }
        }

        void FixedUpdate() => Tidy();

        // ---- Look ----

        void LateUpdate()
        {
            DMValuable now = IsSpawned && !doll.IsHiding ? InHand : null;
            if (now != shown)
            {
                Hide();
                shown = now;
            }
            if (shown == null)
            {
                return;
            }
            bool mine = IsOwner && DMViewCamera.Instance != null && DMViewCamera.Instance.InOwnEyes;
            Vector3 eye = mine ? DMViewCamera.Instance.transform.position : doll.EyePosition;
            Quaternion view = mine ? DMViewCamera.Instance.transform.rotation : doll.ViewRotation;
            shown.ShowInHand(eye + view * settings.handPosition, view);
        }

        void Hide()
        {
            if (shown != null)
            {
                shown.PutOutOfSight();
            }
            shown = null;
        }
    }
}
