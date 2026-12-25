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
        /// <summary>One piece must fit in a single unreliable packet.</summary>
        const int MaxPacked = 1000;
        const int HeaderBytes = 32;
        /// <summary>More pieces than this per second from one player are not passed on.</summary>
        const int MaxPiecesPerSecond = 120;
        const float OwnMarkSeconds = 0.3f;

        [SerializeField] DMVoiceSettings settings;

        readonly Dictionary<ulong, DMVoiceMouth> mouths = new Dictionary<ulong, DMVoiceMouth>();
        /// <summary>Host: pieces each player sent in the current second.</summary>
        readonly Dictionary<ulong, int> sentThisSecond = new Dictionary<ulong, int>();
        readonly byte[] packed = new byte[MaxPacked];
        float[] samples;
        IDMVoiceBackend backend;
        ushort sequence;
        float lastSentAt = float.NegativeInfinity;
        float secondStartedAt;

        public static DMVoiceChat Instance { get; private set; }

        /// <summary>This room has voice chat.</summary>
        public bool IsOn => backend != null && backend.IsAvailable;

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
            CustomMessagingManager messages = NetworkManager.CustomMessagingManager;
            messages.RegisterNamedMessageHandler(ToPlayers, OnVoice);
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
        }

        static IDMVoiceBackend MakeBackend()
        {
            if (DMArgs.Has("dmfakevoice"))
            {
                return new DMToneVoiceBackend(() => Time.realtimeSinceStartupAsDouble);
            }
            return DMSession.Connection == DMConnection.Steam && DMSteam.IsReady ? new DMSteamVoiceBackend() : null;
        }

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
            backend.SetRecording(WantsToTalk());
            // Also after letting go of the key: the end of the sentence is still coming out.
            for (int length = backend.ReadPacked(packed); length > 0; length = backend.ReadPacked(packed))
            {
                lastSentAt = Time.unscaledTime;
                SendOwn(length);
            }
            DMSettings options = DMSettings.Current;
            foreach (DMVoiceMouth mouth in mouths.Values)
            {
                Vector3? position = PositionOf(mouth.ClientId, out bool downed);
                float volume = downed && !settings.downedCanTalk ? 0f : options.voiceVolume * options.VolumeOf(PersonOf(mouth.ClientId));
                mouth.Follow(position, volume);
            }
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
            Hear(sender, number, micVolume, length);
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

        void Hear(ulong speaker, ushort number, byte micVolume, int length)
        {
            int count = backend.Unpack(packed, length, samples);
            if (count <= 0)
            {
                return;
            }
            float loud = Mathf.Min(micVolume, (byte)200) / 100f;
            for (int i = 0; i < count; i++)
            {
                samples[i] *= loud;
            }
            if (!mouths.TryGetValue(speaker, out DMVoiceMouth mouth))
            {
                mouth = DMVoiceMouth.Create(speaker, settings, backend.SampleRate, transform);
                mouths.Add(speaker, mouth);
            }
            mouth.Hear(number, samples, count);
        }
    }
}
