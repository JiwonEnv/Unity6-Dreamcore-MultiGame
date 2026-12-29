using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A held tool that wipes stains; the server does the wiping. How dirty it gets is a part of its own (<see cref="DMSoils"/>):
    /// too dirty, it smears instead.
    /// </summary>
    public class DMMop : DMValuable, IDMWorkingEnd
    {
        [Tooltip("손에 들었을 때 나오는 이름")]
        [SerializeField] string toolName = "대걸레";
        [Tooltip("대걸레 머리 위치 (로컬)")]
        [SerializeField] Vector3 headOffset = new Vector3(0f, -0.65f, 0f);

        static readonly Color Clean = new Color(0.85f, 0.82f, 0.72f);
        static readonly Color Full = new Color(0.24f, 0.21f, 0.18f);
        /// <summary>It darkens as it fills up, and jumps the rest of the way when it cleans no more.</summary>
        const float MostBeforeFull = 0.6f;

        readonly List<int> nearby = new List<int>();
        MeshRenderer headRenderer;
        DMSoils soils;
        DMUses uses;
        Vector3 previousHead;
        bool hasPreviousHead;
        float nextSmear;
        float nextNoise;
        int dirtType;

        public override string DisplayName => toolName;
        public override bool CanExtract => false;
        public override bool ShowsPrice => false;
        protected override int InitialValue => 0;
        public Vector3 HeadPosition => transform.TransformPoint(headOffset);
        public Vector3 WorkingEnd => HeadPosition;
        public bool IsScrubbing { get; private set; }

        protected override void Awake()
        {
            shape = DMShape.Cylinder;
            size = new Vector3(0.06f, 1.2f, 0.06f);
            massKg = 2f;
            tint = new Color(0.55f, 0.36f, 0.2f);
            base.Awake();
            soils = GetComponent<DMSoils>();
            headRenderer = DMShapes.AddPart(transform, "MopHead", DMShape.Cube, headOffset,
                new Vector3(0.5f, 0.12f, 0.25f), Clean);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            uses = TryGetComponent(out DMUses part) ? part : null;
            if (soils != null)
            {
                soils.Changed += ApplyHeadColor;
                ApplyHeadColor();
            }
            hasPreviousHead = false;
        }

        public override void OnNetworkDespawn()
        {
            if (soils != null)
            {
                soils.Changed -= ApplyHeadColor;
            }
            base.OnNetworkDespawn();
        }

        void ApplyHeadColor()
        {
            if (headRenderer != null)
            {
                DMShapes.Tint(headRenderer, soils.IsDirty ? Full : Color.Lerp(Clean, Full, soils.Dirt01 * MostBeforeFull));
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
            if (settings.dirtEnabled && soils != null && soils.IsDirty)
            {
                if (Time.time >= nextSmear && DMPhysics.Linecast(head + Vector3.up * 0.1f, head + Vector3.down * (settings.mopRadius + 0.3f), transform, out RaycastHit hit))
                {
                    field.ServerAdd(hit.point, hit.normal, settings.smearDiameter, dirtType, DMStainOrigin.Smear);
                    nextSmear = Time.time + Mathf.Max(0.01f, settings.smearInterval);
                }
                return;
            }
            if (uses != null && !uses.HasLeft)
            {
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
                if (uses != null && removed > 0f)
                {
                    uses.ServerTake(removed / field.WholeStain(field[index].TypeIndex));
                }
                if (settings.dirtEnabled && soils != null && removed > 0f)
                {
                    dirtType = field[index].TypeIndex;
                    soils.ServerSoil(removed / field.WholeStain(dirtType));
                    if (soils.IsDirty)
                    {
                        break;
                    }
                }
            }
        }
    }
}
