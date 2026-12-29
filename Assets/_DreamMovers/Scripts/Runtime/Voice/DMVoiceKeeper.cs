using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Host: remembers a little of what is said in a dream, on the room's state object, for monsters that speak with a
    /// player's voice (<see cref="DMMimicAbility"/>, as Mirage for Lethal Company does). Everyone who uses the
    /// voice chat is kept, only while a dream is on and they stand in it, only in memory; it is all dropped with the dream.
    /// </summary>
    [RequireComponent(typeof(DMGameState))]
    public class DMVoiceKeeper : NetworkBehaviour
    {
        public static DMVoiceKeeper Instance { get; private set; }

        [SerializeField] DMVoiceMemorySettings settings;

        /// <summary>Monsters may do it at all: the host's <see cref="DMVoiceMemorySettings.enabled"/>, for the developer only.</summary>
        readonly NetworkVariable<bool> isOn = new NetworkVariable<bool>();
        DMVoiceMemory memory;
        /// <summary>Host only; null when it goes by loudness alone.</summary>
        IDMSpeechDetector detector;

        public bool IsOn => IsSpawned && isOn.Value;
        public DMVoiceMemorySettings Settings => settings;
        /// <summary>Host only.</summary>
        public DMVoiceMemory Memory => memory;

        /// <summary>Host: this player's voice is being kept right now.</summary>
        public bool Keeps(ulong speaker) => IsServer && isOn.Value
            && DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.ForClient(speaker) != null;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                memory = new DMVoiceMemory(settings);
                isOn.Value = settings.enabled;
                if (isOn.Value && settings.listensForWords && settings.speechModel != null)
                {
                    // Here and not at the first word: opening it takes long enough to be felt in a dream.
                    detector = new DMSileroSpeech(settings.speechModel.bytes, settings.sureOfSpeech);
                }
                NetworkManager.OnClientDisconnectCallback += Forget;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (NetworkManager != null)
            {
                NetworkManager.OnClientDisconnectCallback -= Forget;
            }
            memory?.Clear();
            detector?.Dispose();
            detector = null;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Forget(ulong clientId)
        {
            memory.Forget(clientId);
            detector?.Forget(clientId);
        }

        /// <summary>Host: a piece of someone's voice came through, packed and as the sound that came out of it.</summary>
        public void Note(ulong speaker, byte[] packed, int length, byte micVolume, float[] samples, int count, int sampleRate)
        {
            if (count <= 0 || !Keeps(speaker))
            {
                return;
            }
            float sum = 0f;
            for (int i = 0; i < count; i++)
            {
                sum += samples[i] * samples[i];
            }
            memory.Add(speaker, packed, length, micVolume, Time.time, (float)count / sampleRate, Mathf.Sqrt(sum / count), MomentOf(DMDoll.ForClient(speaker)),
                WordsIn(speaker, samples, count, sampleRate));
        }

        float? WordsIn(ulong speaker, float[] samples, int count, int sampleRate)
        {
            if (detector == null)
            {
                return null;
            }
            if (!memory.IsTalking(speaker, Time.time))
            {
                detector.Forget(speaker);
            }
            return detector.SpeechIn(speaker, samples, count, sampleRate);
        }

        DMVoiceMoment MomentOf(DMDoll speaker)
        {
            DMVoiceMoment moment = DMVoiceMoments.Of(speaker, settings.closeMeters);
            foreach (DMDoll other in DMDoll.All)
            {
                if (other != speaker && memory.SecondsQuiet(other.OwnerClientId, Time.time) <= settings.answerWithin
                    && (other.transform.position - speaker.transform.position).sqrMagnitude <= settings.closeMeters * settings.closeMeters)
                {
                    return moment | DMVoiceMoment.Answering;
                }
            }
            return moment;
        }

        void Update()
        {
            if (!IsServer || memory == null || memory.IsEmpty)
            {
                return;
            }
            if (DMGameState.Instance == null || DMGameState.Instance.RoundState != DMRoundState.Playing)
            {
                memory.Clear();
                return;
            }
            memory.Tick(Time.time);
        }
    }
}
