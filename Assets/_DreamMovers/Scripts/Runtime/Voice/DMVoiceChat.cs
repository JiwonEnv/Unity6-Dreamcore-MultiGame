using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Voice chat of a room, on the GameState prefab: sends the own voice to the host, the host passes it on to everyone
    /// near enough, and each machine plays it at that player's <see cref="DMVoiceMouth"/>. Lost pieces are not sent again.
    /// Rooms without Steam (by address, or alone) simply have no voice.
    /// </summary>
    public class DMVoiceChat : NetworkBehaviour
    {
        const string ToHost = "dm_voice_up";
        const string ToPlayers = "dm_voice";
        /// <summary>A monster speaks with a player's voice.</summary>
        const string FromMonster = "dm_voice_mimic";
        /// <summary>Sets a monster's voice apart from a player's (<see cref="IDMVoiceBackend.Unpack"/>).</summary>
        const ulong MonsterVoice = 1UL << 63;
        /// <summary>One piece must fit in a single unreliable packet.</summary>
        const int MaxPacked = 1000;
        const int HeaderBytes = 32;
        /// <summary>More pieces than this per second from one player are not passed on.</summary>
        const int MaxPiecesPerSecond = 120;
        const float OwnMarkSeconds = 0.3f;
        /// <summary>After a microphone test its last words are still coming out, for this long: not for the others.</summary>
        const float TestTailSeconds = 1f;

        [SerializeField] DMVoiceSettings settings;

        readonly Dictionary<ulong, DMVoiceMouth> mouths = new Dictionary<ulong, DMVoiceMouth>();
        /// <summary>Host: pieces each player sent in the current second.</summary>
        readonly Dictionary<ulong, int> sentThisSecond = new Dictionary<ulong, int>();
        readonly byte[] packed = new byte[MaxPacked];
        DMMonsterMouths monsterMouths;
        float[] samples;
        IDMVoiceBackend backend;
        ushort sequence;
        float lastSentAt = float.NegativeInfinity;
        float secondStartedAt;
        DMMicTest test;
        float quietUntil = float.NegativeInfinity;

        public static DMVoiceChat Instance { get; private set; }

        /// <summary>This room has voice chat.</summary>
        public bool IsOn => backend != null && backend.IsAvailable;
        /// <summary>Of the voices here (<see cref="IDMVoiceBackend.SampleRate"/>).</summary>
        public int SampleRate => backend.SampleRate;

        /// <summary>The own voice goes to this test instead of to the others while there is one.</summary>
        public DMMicTest Test
        {
            set
            {
                test = value;
                quietUntil = Time.unscaledTime + TestTailSeconds;
            }
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            backend = MakeBackend();
            if (backend == null)
            {
                return;
            }
            // Room for a second of voice, far more than one piece holds.
            samples = new float[backend.SampleRate];
            monsterMouths = new DMMonsterMouths(settings, backend.SampleRate, transform);
            CustomMessagingManager messages = NetworkManager.CustomMessagingManager;
            messages.RegisterNamedMessageHandler(ToPlayers, OnVoice);
            messages.RegisterNamedMessageHandler(FromMonster, OnMonsterVoice);
            if (IsServer)
            {
                messages.RegisterNamedMessageHandler(ToHost, OnVoiceToHost);
            }
            NetworkManager.OnClientDisconnectCallback += Forget;
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            if (backend == null)
            {
                return;
            }
            NetworkManager.OnClientDisconnectCallback -= Forget;
            CustomMessagingManager messages = NetworkManager.CustomMessagingManager;
            if (messages != null)
            {
                messages.UnregisterNamedMessageHandler(ToPlayers);
                messages.UnregisterNamedMessageHandler(FromMonster);
                messages.UnregisterNamedMessageHandler(ToHost);
            }
            backend.Dispose();
            backend = null;
            foreach (DMVoiceMouth mouth in mouths.Values)
            {
                if (mouth != null)
                {
                    Destroy(mouth.gameObject);
                }
            }
            mouths.Clear();
            monsterMouths.Clear();
        }

        static IDMVoiceBackend MakeBackend() => DMVoiceBackends.IsPretend || DMSession.Connection == DMConnection.Steam ? DMVoiceBackends.Open() : null;

        void Forget(ulong clientId)
        {
            sentThisSecond.Remove(clientId);
            if (mouths.TryGetValue(clientId, out DMVoiceMouth mouth))
            {
                mouths.Remove(clientId);
                Destroy(mouth.gameObject);
            }
        }

        void Update()
        {
            if (!IsOn)
            {
                return;
            }
            backend.SetRecording(test != null || WantsToTalk());
            // Also after letting go of the key: the end of the sentence is still coming out.
            for (int length = backend.ReadPacked(packed); length > 0; length = backend.ReadPacked(packed))
            {
                if (test != null)
                {
                    test.Hear(samples, backend.Unpack(NetworkManager.LocalClientId, packed, length, samples), DMSettings.Current.micVolume);
                }
                else if (Time.unscaledTime >= quietUntil)
                {
                    lastSentAt = Time.unscaledTime;
                    SendOwn(length);
                }
            }
            DMSettings options = DMSettings.Current;
            foreach (DMVoiceMouth mouth in mouths.Values)
            {
                Vector3? position = PositionOf(mouth.ClientId, out bool downed);
                float volume = downed && !settings.downedCanTalk ? 0f : options.voiceVolume * options.VolumeOf(PersonOf(mouth.ClientId));
                mouth.Follow(position, volume);
            }
            monsterMouths.Follow();
        }

        bool WantsToTalk()
        {
            switch (DMSettings.Current.voiceMode)
            {
                case DMVoiceMode.AlwaysOn:
                    return true;
                case DMVoiceMode.PushToTalk:
                    // The doll switches all keys off when it goes; a caught player still talks.
                    if (!DMControls.Talk.enabled && !DMOutGameUI.BlocksGameInput)
                    {
                        DMControls.Talk.Enable();
                    }
                    return DMControls.Talk.IsPressed() && !DMOutGameUI.IsTyping;
                default:
                    return false;
            }
        }

        /// <summary>The player's voice is coming through right now (for the marks next to names).</summary>
        public bool IsSpeaking(ulong clientId)
        {
            if (clientId == NetworkManager.LocalClientId)
            {
                return Time.unscaledTime - lastSentAt < OwnMarkSeconds;
            }
            return mouths.TryGetValue(clientId, out DMVoiceMouth mouth) && mouth.IsSpeaking;
        }

        /// <summary>A monster is speaking with somebody's voice, as heard here.</summary>
        public bool IsSpeaking(DMMonster monster) => IsOn && monsterMouths.IsSpeaking(monster.NetworkObjectId);

        /// <summary>How loud another player speaks right now, 0..1. The own voice is not measured: nobody sees their own head.</summary>
        public float LoudnessOf(ulong clientId) => mouths.TryGetValue(clientId, out DMVoiceMouth mouth) ? mouth.Loudness : 0f;

        /// <summary>The name a player's own volume is saved under: their Steam account, or the nickname without Steam.</summary>
        public static string PersonOf(ulong clientId)
        {
            if (DMGameState.Instance == null || !DMGameState.Instance.TryGetPlayer(clientId, out DMPlayerEntry entry))
            {
                return string.Empty;
            }
            return entry.SteamId != 0 ? entry.SteamId.ToString() : entry.Name.ToString();
        }

        static Vector3? PositionOf(ulong clientId, out bool downed)
        {
            downed = false;
            DMDoll doll = DMDoll.ForClient(clientId);
            if (doll != null)
            {
                return doll.EyePosition;
            }
            DMCottonBall ball = DMCottonBall.ForClient(clientId);
            downed = ball != null;
            return ball != null ? ball.transform.position : (Vector3?)null;
        }

        // ---- Sending ----

        void SendOwn(int length)
        {
            sequence++;
            byte micVolume = (byte)Mathf.RoundToInt(Mathf.Clamp(DMSettings.Current.micVolume, 0f, 2f) * 100f);
            if (IsServer)
            {
                if (DMVoiceKeeper.Instance != null && DMVoiceKeeper.Instance.Keeps(NetworkManager.LocalClientId))
                {
                    Keep(NetworkManager.LocalClientId, micVolume, length, Unpack(NetworkManager.LocalClientId, micVolume, length));
                }
                PassOn(NetworkManager.LocalClientId, sequence, micVolume, length);
                return;
            }
            using var writer = new FastBufferWriter(length + HeaderBytes, Allocator.Temp);
            WritePiece(writer, sequence, micVolume, length);
            NetworkManager.CustomMessagingManager.SendNamedMessage(ToHost, NetworkManager.ServerClientId, writer, NetworkDelivery.Unreliable);
        }

        void WritePiece(FastBufferWriter writer, ushort number, byte micVolume, int length)
        {
            writer.WriteValueSafe(number);
            writer.WriteValueSafe(micVolume);
            writer.WriteValueSafe((ushort)length);
            writer.WriteBytesSafe(packed, length);
        }

        /// <summary>Reads a piece into <see cref="packed"/>. False when it is broken or too long.</summary>
        bool ReadPiece(FastBufferReader reader, out ushort number, out byte micVolume, out int length)
        {
            number = 0;
            micVolume = 0;
            length = 0;
            if (!reader.TryBeginRead(sizeof(ushort) + sizeof(byte) + sizeof(ushort)))
            {
                return false;
            }
            reader.ReadValue(out number);
            reader.ReadValue(out micVolume);
            reader.ReadValue(out ushort size);
            if (size == 0 || size > MaxPacked || reader.Length - reader.Position < size)
            {
                return false;
            }
            byte[] into = packed;
            reader.ReadBytesSafe(ref into, size);
            length = size;
            return true;
        }

        /// <summary>Host: a player spoke. Who it was comes from the connection, never from the message.</summary>
        void OnVoiceToHost(ulong sender, FastBufferReader reader)
        {
            if (Time.unscaledTime - secondStartedAt >= 1f)
            {
                secondStartedAt = Time.unscaledTime;
                sentThisSecond.Clear();
            }
            sentThisSecond.TryGetValue(sender, out int count);
            sentThisSecond[sender] = count + 1;
            if (count >= MaxPiecesPerSecond || !ReadPiece(reader, out ushort number, out byte micVolume, out int length))
            {
                return;
            }
            Keep(sender, micVolume, length, Hear(sender, number, micVolume, length));
            PassOn(sender, number, micVolume, length);
        }

        /// <summary>Host: send a piece to everyone else who is near enough to hear it.</summary>
        void PassOn(ulong speaker, ushort number, byte micVolume, int length)
        {
            Vector3? from = PositionOf(speaker, out bool downed);
            if (downed && !settings.downedCanTalk)
            {
                return;
            }
            using var writer = new FastBufferWriter(length + HeaderBytes, Allocator.Temp);
            writer.WriteValueSafe(speaker);
            WritePiece(writer, number, micVolume, length);
            foreach (ulong listener in NetworkManager.ConnectedClientsIds)
            {
                if (listener == speaker || listener == NetworkManager.LocalClientId)
                {
                    continue;
                }
                Vector3? to = PositionOf(listener, out _);
                if (from.HasValue && to.HasValue && (from.Value - to.Value).sqrMagnitude > settings.maxDistance * settings.maxDistance)
                {
                    continue;
                }
                NetworkManager.CustomMessagingManager.SendNamedMessage(ToPlayers, listener, writer, NetworkDelivery.Unreliable);
            }
        }

        // ---- Monsters ----

        /// <summary>Host: hands a piece just unpacked into <see cref="samples"/> to whoever keeps voices.</summary>
        void Keep(ulong speaker, byte micVolume, int length, int count)
        {
            if (DMVoiceKeeper.Instance != null)
            {
                DMVoiceKeeper.Instance.Note(speaker, packed, length, micVolume, samples, count, backend.SampleRate);
            }
        }

        /// <summary>Host: a piece of someone's voice comes out of a monster, for everyone near it, that player too.</summary>
        public void SpeakAs(DMMonster monster, ulong speaker, ushort number, DMVoicePiece piece)
        {
            if (!IsOn || !IsServer)
            {
                return;
            }
            int length = piece.Packed.Length;
            System.Array.Copy(piece.Packed, packed, length);
            using (var writer = new FastBufferWriter(length + HeaderBytes, Allocator.Temp))
            {
                writer.WriteValueSafe(monster.NetworkObjectId);
                writer.WriteValueSafe(speaker);
                WritePiece(writer, number, piece.MicVolume, length);
                foreach (ulong listener in NetworkManager.ConnectedClientsIds)
                {
                    Vector3? at = PositionOf(listener, out _);
                    if (listener != NetworkManager.LocalClientId && at.HasValue && (at.Value - monster.transform.position).sqrMagnitude <= settings.maxDistance * settings.maxDistance)
                    {
                        NetworkManager.CustomMessagingManager.SendNamedMessage(FromMonster, listener, writer, NetworkDelivery.Unreliable);
                    }
                }
            }
            HearMonster(monster.NetworkObjectId, speaker, number, piece.MicVolume, length);
        }

        void OnMonsterVoice(ulong sender, FastBufferReader reader)
        {
            if (!reader.TryBeginRead(sizeof(ulong) * 2))
            {
                return;
            }
            reader.ReadValue(out ulong monster);
            reader.ReadValue(out ulong speaker);
            if (ReadPiece(reader, out ushort number, out byte micVolume, out int length))
            {
                HearMonster(monster, speaker, number, micVolume, length);
            }
        }

        void HearMonster(ulong monster, ulong speaker, ushort number, byte micVolume, int length)
        {
            int count = Unpack(monster | MonsterVoice, micVolume, length);
            if (count > 0)
            {
                monsterMouths.Hear(monster, speaker, number, samples, count);
            }
        }

        // ---- Hearing ----

        void OnVoice(ulong sender, FastBufferReader reader)
        {
            if (!reader.TryBeginRead(sizeof(ulong)))
            {
                return;
            }
            reader.ReadValue(out ulong speaker);
            if (ReadPiece(reader, out ushort number, out byte micVolume, out int length))
            {
                Hear(speaker, number, micVolume, length);
            }
        }

        /// <summary><see cref="packed"/> into <see cref="samples"/>, as loud as the speaker set it. How many there are, 0 for a broken piece.</summary>
        int Unpack(ulong voice, byte micVolume, int length)
        {
            int count = backend.Unpack(voice, packed, length, samples);
            float loud = Mathf.Min(micVolume, (byte)200) / 100f;
            for (int i = 0; i < count; i++)
            {
                samples[i] *= loud;
            }
            return count;
        }

        /// <returns>How many samples it was.</returns>
        int Hear(ulong speaker, ushort number, byte micVolume, int length)
        {
            int count = Unpack(speaker, micVolume, length);
            if (count <= 0)
            {
                return 0;
            }
            if (!mouths.TryGetValue(speaker, out DMVoiceMouth mouth))
            {
                mouth = DMVoiceMouth.Create(speaker, settings, backend.SampleRate, transform);
                mouths.Add(speaker, mouth);
            }
            mouth.Hear(number, samples, count);
            return count;
        }
    }
}
