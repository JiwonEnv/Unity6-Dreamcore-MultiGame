using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// This player's own clothes and name, for the wardrobe screen and the tests. Changes are saved for the next room and
    /// sent to the server, which shows them to everyone (<see cref="DMGameState.WearRpc"/>, <see cref="DMGameState.RenameRpc"/>).
    /// A room is entered in the saved look: it goes along with the join request.
    /// </summary>
    public static class DMMyLook
    {
        /// <summary>How long a change counts before the room shows it, so quick presses add up.</summary>
        const float RequestSeconds = 1f;

        static DMLook asked;
        static float askedUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => askedUntil = 0f;

        /// <summary>This player's entry in the room, if any.</summary>
        public static bool TryGetLocal(out DMPlayerEntry entry)
        {
            entry = default;
            NetworkManager net = NetworkManager.Singleton;
            return net != null && net.IsListening && (net.IsServer || net.IsConnectedClient)
                && DMGameState.Instance != null && DMGameState.Instance.TryGetPlayer(net.LocalClientId, out entry);
        }

        /// <summary>Between dreams: the wardrobe works.</summary>
        public static bool CanChange => DMRoomFlow.InWaitingRoom && DMDoll.Local != null && TryGetLocal(out _);

        /// <summary>
        /// What this player wears: for a moment the change just asked for, then what the room says. The room showing the same
        /// look does not end the wait: after A, B, A in a row it is still the first A.
        /// </summary>
        public static DMLook Worn
        {
            get
            {
                if (!TryGetLocal(out DMPlayerEntry entry))
                {
                    return DMSettings.Current.EnsureLook();
                }
                return Time.unscaledTime < askedUntil ? asked : entry.Look;
            }
        }

        /// <summary>The previous (-1) or next (+1) clothes, color or hat; wraps around.</summary>
        public static void Step(int costume, int color, int hat)
        {
            DMWardrobeData all = DMWardrobeData.Current;
            DMLook worn = Worn;
            Wear(new DMLook(Wrap(worn.costume + costume, all.costumes.Count), Wrap(worn.color + color, all.colors.Count), Wrap(worn.hat + hat, all.hats.Count), worn.extras));
        }

        public static void Wear(DMLook look)
        {
            if (!CanChange || !DMWardrobeData.Current.Has(look) || look.Equals(Worn))
            {
                return;
            }
            asked = look;
            askedUntil = Time.unscaledTime + RequestSeconds;
            DMSettings.Current.SetLook(look);
            DMSettings.Current.Save();
            DMGameState.Instance.WearRpc(look);
        }

        /// <summary>A new name over the doll's head. False when nothing is left of it after cleaning, or nothing changed.</summary>
        public static bool Rename(string name)
        {
            name = DMSettings.CleanNickname(name);
            if (string.IsNullOrEmpty(name) || name == DMSettings.Current.nickname)
            {
                return false;
            }
            DMSettings.Current.nickname = name;
            DMSettings.Current.Save();
            if (CanChange)
            {
                DMGameState.Instance.RenameRpc(new FixedString64Bytes(name));
            }
            return true;
        }

        /// <summary>0..count-1, wrapping both ways.</summary>
        public static int Wrap(int value, int count) => count > 0 ? (value % count + count) % count : 0;
    }
}
