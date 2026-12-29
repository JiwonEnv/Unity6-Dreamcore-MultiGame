using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: a cleaning tool that gets dirty by cleaning, a stain at a time, and clean again at a place that fits
    /// (<see cref="DMCleanStation"/>). It only keeps count; what a dirty tool does wrong is the tool's own business. The server
    /// counts, everyone sees it. A tool without this part never gets dirty.
    /// </summary>
    [DisallowMultipleComponent]
    public class DMSoils : NetworkBehaviour, IDMCardNote
    {
        /// <summary>Of a stain: what is left on the floor of the last one it may clean is not the next one yet.</summary>
        const float Slack = 0.05f;

        /// <summary>Every one that is in the room.</summary>
        public static readonly List<DMSoils> All = new List<DMSoils>();

        [SerializeField] DMSoilSettings settings;

        readonly NetworkVariable<float> dirt01 = new NetworkVariable<float>();
        readonly NetworkVariable<bool> dirty = new NetworkVariable<bool>();
        IDMWorkingEnd end;
        float wiped;

        /// <summary>It got dirtier, too dirty or clean.</summary>
        public event Action Changed;

        public DMSoilSettings Settings => settings;
        /// <summary>1: it has cleaned all it can.</summary>
        public float Dirt01 => dirt01.Value;
        /// <summary>It cleaned more than it can and no longer cleans.</summary>
        public bool IsDirty => dirty.Value;
        /// <summary>Stains it can still clean; one begun counts as gone only when it is nearly done.</summary>
        public int StainsLeft => Mathf.Max(0, Mathf.CeilToInt((1f - dirt01.Value) * settings.stainsPerRinse - Slack));
        /// <summary>The end that gets dirty and has to get clean.</summary>
        public Vector3 End => end != null ? end.WorkingEnd : transform.position;

        void Awake() => end = GetComponent<IDMWorkingEnd>();

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            dirt01.OnValueChanged += OnDirtChanged;
            dirty.OnValueChanged += OnDirtyChanged;
            Changed?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
            dirt01.OnValueChanged -= OnDirtChanged;
            dirty.OnValueChanged -= OnDirtyChanged;
        }

        void OnDirtChanged(float before, float now) => Changed?.Invoke();

        void OnDirtyChanged(bool before, bool now) => Changed?.Invoke();

        public bool IsCleanedBy(DMCleanMethod method) => method != null && settings.cleanedBy.Contains(method);

        /// <summary>Server: it cleaned this much of a stain (1: a whole one).</summary>
        public void ServerSoil(float stains)
        {
            if (!IsServer || settings.stainsPerRinse <= 0 || stains <= 0f)
            {
                return;
            }
            wiped += stains;
            dirt01.Value = Mathf.Clamp01(wiped / settings.stainsPerRinse);
            dirty.Value = wiped > settings.stainsPerRinse + Slack;
        }

        /// <summary>Server: as good as new. False when it was clean already.</summary>
        public bool ServerClean()
        {
            if (!IsServer || !IsSpawned || wiped <= 0f)
            {
                return false;
            }
            wiped = 0f;
            dirt01.Value = 0f;
            dirty.Value = false;
            return true;
        }

        // ---- On its card ----

        /// <summary>It stands in something that does not help.</summary>
        bool IsInWrongPlace => dirt01.Value > 0f && DMCleanStation.At(End) is DMCleanStation place && !IsCleanedBy(place.Gives);

        public int CardNoteState => settings.stainsPerRinse <= 0 ? 0 : 1 + StainsLeft * 4 + (dirty.Value ? 1 : 0) + (IsInWrongPlace ? 2 : 0);

        public bool IsCardNoteUrgent => settings.stainsPerRinse > 0 && StainsLeft == 0;

        public string CardNote
        {
            get
            {
                if (settings.stainsPerRinse <= 0)
                {
                    return null;
                }
                if (IsInWrongPlace)
                {
                    return DMText.With($"여기서는 깨끗해지지 않는다. 필요한 것: {string.Join(", ", settings.cleanedBy.ConvertAll(method => DMText.Of(method.displayName)))}");
                }
                if (StainsLeft > 0)
                {
                    return DMText.With($"헹구기 전까지 얼룩 {StainsLeft}개");
                }
                string howTo = settings.cleanedBy.Count > 0 ? DMText.Of(settings.cleanedBy[0].howTo) : string.Empty;
                return dirty.Value ? DMText.With($"더러워서 번진다! {howTo}") : DMText.With($"더러워졌다. {howTo}");
            }
        }
    }
}
