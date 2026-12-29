using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>A held cleaning tool whose dirt and cleaning are owned by the server.</summary>
    public class DMMop : DMValuable
    {
        [Tooltip("대걸레 머리 위치 (로컬)")]
        [SerializeField] Vector3 headOffset = new Vector3(0f, -0.65f, 0f);

        static readonly Color Clean = new Color(0.85f, 0.82f, 0.72f);
        static readonly Color Full = new Color(0.24f, 0.21f, 0.18f);
        /// <summary>It darkens as it fills up, and jumps the rest of the way when it cleans no more.</summary>
        const float MostBeforeFull = 0.6f;

        readonly NetworkVariable<float> dirt01 = new NetworkVariable<float>();
        readonly NetworkVariable<bool> dirty = new NetworkVariable<bool>();
        readonly List<int> nearby = new List<int>();
        MeshRenderer headRenderer;
        Vector3 previousHead;
        bool hasPreviousHead;
        float nextSmear;
        float nextNoise;
        int dirtType;

        public override string DisplayName => DMText.Key("대걸레");
        public override bool CanExtract => false;
        public override bool ShowsPrice => false;
        protected override int InitialValue => 0;
        public float Dirt01 => dirt01.Value;
        public bool IsDirty => dirty.Value;
        public Vector3 HeadPosition => transform.TransformPoint(headOffset);
        public bool IsScrubbing { get; private set; }

        protected override void Awake()
        {
            shape = DMShape.Cylinder;
            size = new Vector3(0.06f, 1.2f, 0.06f);
            massKg = 2f;
            tint = new Color(0.55f, 0.36f, 0.2f);
            base.Awake();
            headRenderer = DMShapes.AddPart(transform, "MopHead", DMShape.Cube, headOffset,
                new Vector3(0.5f, 0.12f, 0.25f), Clean);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            dirty.OnValueChanged += OnDirtyChanged;
            dirt01.OnValueChanged += OnDirtChanged;
            ApplyHeadColor();
            hasPreviousHead = false;
        }

        public override void OnNetworkDespawn()
        {
            dirty.OnValueChanged -= OnDirtyChanged;
            dirt01.OnValueChanged -= OnDirtChanged;
            base.OnNetworkDespawn();
        }

        void OnDirtyChanged(bool previous, bool current) => ApplyHeadColor();

        void OnDirtChanged(float previous, float current) => ApplyHeadColor();

        void ApplyHeadColor()
        {
            if (headRenderer != null)
            {
                DMShapes.Tint(headRenderer, dirty.Value ? Full : Color.Lerp(Clean, Full, dirt01.Value * MostBeforeFull));
            }
        }

        /// <summary>The head turns on the end of the handle: flat on the floor while someone mops with it.</summary>
        void LateUpdate()
        {
            Vector3 along = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            headRenderer.transform.rotation = NumHolders > 0 && Grip != null && along.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(along, Vector3.up) : transform.rotation;
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer)
            {
                return;
            }
            Vector3 head = HeadPosition;
            DMStainField field = DMStainField.Instance;
            DMCleaningSettings settings = field != null ? field.Settings : null;
            float speed = hasPreviousHead ? Vector3.Distance(head, previousHead) / Time.fixedDeltaTime : 0f;
            previousHead = head;
            hasPreviousHead = true;
            // Carried through the air it neither cleans nor makes a sound.
            IsScrubbing = settings != null && NumHolders > 0 && speed >= settings.minimumScrubSpeed && (Grip == null || Grip.IsTouching);
            if (!IsScrubbing)
            {
                return;
            }
            if (settings.noiseEnabled && Time.time >= nextNoise)
            {
                DMNoise.Report(head, settings.noiseRadius, gameObject, DMNoiseKind.Mop);
                DMSounds.PlayForEveryone(DMSoundCue.Mop, head);
                nextNoise = Time.time + Mathf.Max(0.01f, settings.noiseInterval);
            }
            if (settings.dirtEnabled && dirty.Value)
            {
                if (Time.time >= nextSmear && DMPhysics.Linecast(head + Vector3.up * 0.1f, head + Vector3.down * (settings.mopRadius + 0.3f), transform, out RaycastHit hit))
                {
                    field.ServerAdd(hit.point, hit.normal, settings.smearDiameter, dirtType, DMStainOrigin.Smear);
                    nextSmear = Time.time + Mathf.Max(0.01f, settings.smearInterval);
                }
                return;
            }
            field.FindStainsNear(head, settings.mopRadius, nearby);
            foreach (int index in nearby)
            {
                float removed = field.ServerScrub(index, settings.scrubPerSecond * Time.fixedDeltaTime, DMCleaningToolKind.Mop);
                if (removed > 0f && field[index].Remaining == 0 && LastHolder.HasValue)
                {
                    DMDeeds.Add(LastHolder.Value, DMDeed.Cleaned);
                }
                if (settings.dirtEnabled && removed > 0f)
                {
                    dirtType = field[index].TypeIndex;
                    dirt01.Value = Mathf.Clamp01(dirt01.Value + removed / Mathf.Max(0.01f, settings.dirtCapacity));
                    if (dirt01.Value >= 1f)
                    {
                        dirty.Value = true;
                        break;
                    }
                }
            }
        }

        /// <summary>Server: remove all accumulated dirt.</summary>
        public void ServerRinse()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }
            if (dirt01.Value > 0f)
            {
                DMSounds.PlayForEveryone(DMSoundCue.Rinsed, HeadPosition);
                DMRoundEffects.Moment(DMMoment.Rinsed, HeadPosition, Vector3.one * 0.3f);
            }
            dirt01.Value = 0f;
            dirty.Value = false;
        }
    }
}