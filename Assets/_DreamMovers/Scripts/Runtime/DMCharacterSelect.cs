using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// This machine's side of the character and the clothes, used by the select screen, the wardrobe screen and the
    /// tests. The character is picked once, on entering the room (<see cref="DMGameState.PickCharacterRpc"/>,
    /// <see cref="DMGameState.ConfirmCharacterRpc"/>) and then stays; in the waiting room only the clothes change
    /// (<see cref="DMGameState.SetOutfitRpc"/>). The server keeps characters unique; what the screens show always
    /// comes back from the synced player list.
    /// </summary>
    public static class DMCharacterSelect
    {
        /// <summary>How long a request sent to the server counts as where the next arrow press starts, before its answer is in.</summary>
        const float RequestSeconds = 1f;

        static NetworkManager askedFavoriteIn;
        static int requested = -1;
        static float requestedAt;
        static int requestedOutfit = -1;
        static int requestedHat = -1;
        static float outfitRequestedAt;
        static bool wasChoosing;
        /// <summary>The clothes last seen on this player's entry (to save them whenever they change).</summary>
        static int seenOutfit = -1;
        static int seenHat = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            askedFavoriteIn = null;
            requested = -1;
            requestedAt = 0f;
            requestedOutfit = -1;
            requestedHat = -1;
            outfitRequestedAt = 0f;
            wasChoosing = false;
            seenOutfit = -1;
            seenHat = -1;
        }

        static DMGameState State => DMGameState.Instance;

        static ulong LocalId => NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : DMGameState.NoOwner;

        static bool Connected => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening
            && (NetworkManager.Singleton.IsServer || NetworkManager.Singleton.IsConnectedClient);

        static bool InWaitingRoom => DMRoomFlow.InWaitingRoom && DMWaitingRoom.Instance != null;

        /// <summary>This player's entry in the room, if any.</summary>
        public static bool TryGetLocal(out DMPlayerEntry entry)
        {
            entry = default;
            return Connected && State != null && State.TryGetPlayer(LocalId, out entry);
        }

        /// <summary>In the waiting room and not done choosing: the select screen is up.</summary>
        public static bool IsChoosing => InWaitingRoom && TryGetLocal(out DMPlayerEntry entry) && !entry.Ready;

        /// <summary>In the waiting room with the character settled: the wardrobe can change the clothes.</summary>
        public static bool CanChangeOutfit => InWaitingRoom && TryGetLocal(out DMPlayerEntry entry) && entry.Ready && DMDoll.Local != null;

        /// <summary>The character this player has now (-1 when not in a room).</summary>
        public static int Current => TryGetLocal(out DMPlayerEntry entry) ? entry.Character : -1;

        /// <summary>Somebody other than this player has the character.</summary>
        public static bool TakenByOther(int character)
        {
            if (State == null)
            {
                return false;
            }
            ulong owner = State.OwnerOf(character);
            return owner != DMGameState.NoOwner && owner != LocalId;
        }

        /// <summary>The nickname of whoever has the character (empty when nobody does).</summary>
        public static string OwnerName(int character)
        {
            if (State == null)
            {
                return string.Empty;
            }
            ulong owner = State.OwnerOf(character);
            return owner != DMGameState.NoOwner && State.TryGetPlayer(owner, out DMPlayerEntry entry) ? entry.Name.ToString() : string.Empty;
        }

        // ---- The character (once, on entering the room) ----

        /// <summary>
        /// Where the next step starts: the last pick sent, until the room shows it (or a second goes by, or someone
        /// else took it), so quick presses add up instead of starting again from the old character; otherwise what
        /// the room says.
        /// </summary>
        static int StepFrom
        {
            get
            {
                int current = Current;
                if (requested == current || (requested >= 0 && (Time.unscaledTime - requestedAt >= RequestSeconds || TakenByOther(requested))))
                {
                    requested = -1;
                }
                return requested >= 0 ? requested : current;
            }
        }

        /// <summary>Ask for a character while choosing (ignored by the server when someone has it).</summary>
        public static void Pick(int character)
        {
            if (IsChoosing && DMCharacters.IsValid(character) && character != StepFrom && !TakenByOther(character))
            {
                requested = character;
                requestedAt = Time.unscaledTime;
                State.PickCharacterRpc((byte)character);
            }
        }

        /// <summary>The previous (-1) or next (+1) character nobody else has.</summary>
        public static void Step(int direction)
        {
            int from = StepFrom;
            if (from >= 0)
            {
                Pick(DMCharacters.NextFree(from, direction, TakenByOther));
            }
        }

        /// <summary>Done choosing: the character stays for the rest of the room (the server takes it after any pick sent before it).</summary>
        public static void Confirm()
        {
            if (IsChoosing)
            {
                State.ConfirmCharacterRpc();
            }
        }

        /// <summary>
        /// Every frame from the out-game UI: once the room says this player is done choosing, remember the character
        /// they actually ended up with for the next room (not what was on screen when Ready was pressed).
        /// </summary>
        public static void Tick()
        {
            SaveOutfitIfChanged();
            bool choosing = IsChoosing;
            if (wasChoosing && !choosing && TryGetLocal(out DMPlayerEntry entry) && entry.Ready)
            {
                DMSettings settings = DMSettings.Current;
                if (settings.character != entry.Character)
                {
                    settings.character = entry.Character;
                    settings.Save();
                }
            }
            wasChoosing = choosing;
        }

        /// <summary>Once per room, when the select screen first opens: ask for last time's character (if free) and clothes.</summary>
        public static void AskForFavorite()
        {
            NetworkManager net = NetworkManager.Singleton;
            if (net == null || askedFavoriteIn == net || !IsChoosing)
            {
                return;
            }
            askedFavoriteIn = net;
            seenOutfit = -1;
            seenHat = -1;
            DMSettings settings = DMSettings.Current;
            Pick(settings.character);
            if (settings.outfit >= 0 && settings.hat >= 0)
            {
                RequestOutfit(settings.outfit, settings.hat);
            }
        }

        // ---- The clothes (waiting room wardrobe) ----

        /// <summary>
        /// What this player wears: the last change sent, until the room shows it (or a second goes by), so quick
        /// presses add up; otherwise what the room says.
        /// </summary>
        public static void GetOutfit(out int outfit, out int hat)
        {
            outfit = 0;
            hat = 0;
            if (!TryGetLocal(out DMPlayerEntry entry))
            {
                return;
            }
            bool shown = entry.Outfit == requestedOutfit && entry.Hat == requestedHat;
            if (requestedOutfit >= 0 && (shown || Time.unscaledTime - outfitRequestedAt >= RequestSeconds))
            {
                requestedOutfit = -1;
                requestedHat = -1;
            }
            outfit = requestedOutfit >= 0 ? requestedOutfit : entry.Outfit;
            hat = requestedOutfit >= 0 ? requestedHat : entry.Hat;
        }

        /// <summary>The previous (-1) or next (+1) color set.</summary>
        public static void StepOutfit(int direction)
        {
            GetOutfit(out int outfit, out int hat);
            ChangeOutfit(DMCharacters.Wrap(outfit + (direction < 0 ? -1 : 1), DMCharacters.OutfitCount), hat);
        }

        /// <summary>The previous (-1) or next (+1) hat.</summary>
        public static void StepHat(int direction)
        {
            GetOutfit(out int outfit, out int hat);
            ChangeOutfit(outfit, DMCharacters.Wrap(hat + (direction < 0 ? -1 : 1), DMCharacters.HatCount));
        }

        /// <summary>Wardrobe: wear this color set and hat (waiting room only).</summary>
        public static void ChangeOutfit(int outfit, int hat)
        {
            if (CanChangeOutfit)
            {
                RequestOutfit(outfit, hat);
            }
        }

        static void RequestOutfit(int outfit, int hat)
        {
            if (outfit < 0 || outfit >= DMCharacters.OutfitCount || hat < 0 || hat >= DMCharacters.HatCount || State == null)
            {
                return;
            }
            requestedOutfit = outfit;
            requestedHat = hat;
            outfitRequestedAt = Time.unscaledTime;
            State.SetOutfitRpc((byte)outfit, (byte)hat);
        }

        /// <summary>
        /// Every frame (from <see cref="Tick"/>): once the room shows new clothes on this player, remember them for
        /// the next room. Only what the server took is saved, and nothing is lost if the room ends mid-change.
        /// </summary>
        static void SaveOutfitIfChanged()
        {
            if (!TryGetLocal(out DMPlayerEntry entry) || !entry.Ready || (entry.Outfit == seenOutfit && entry.Hat == seenHat))
            {
                return;
            }
            bool first = seenOutfit < 0;
            seenOutfit = entry.Outfit;
            seenHat = entry.Hat;
            if (first)
            {
                // Just what the room started with (last time's clothes, or the first set): nothing new to save.
                return;
            }
            DMSettings settings = DMSettings.Current;
            if (settings.outfit != entry.Outfit || settings.hat != entry.Hat)
            {
                settings.outfit = entry.Outfit;
                settings.hat = entry.Hat;
                settings.Save();
            }
        }
    }
}
