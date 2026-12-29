using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Server-owned stain ledger and local stain visuals.</summary>
    public class DMStainField : NetworkBehaviour
    {
        public static DMStainField Instance { get; private set; }

        [Tooltip("청소 설정")]
        [SerializeField]
        DMCleaningSettings settings;
        [Tooltip("무작위 배치 영역 중심 (로컬)")]
        [SerializeField]
        Vector3 spawnCenter = Vector3.zero;
        [Tooltip("무작위 배치 영역 크기 (m)")]
        [SerializeField]
        Vector3 spawnSize = new Vector3(10f, 4f, 10f);
        [Tooltip("얼룩 사이 최소 간격 (m)"), Min(0f)]
        [SerializeField]
        float minimumSpacing = 0.5f;
        [Tooltip("스폰 지점에서 표면까지 최대 거리 (m)"), Min(0.01f)]
        [SerializeField]
        float spawnRayDistance = 5f;
        [Tooltip("무작위 배치 씨앗. 0 = 판마다 다르게, 그 밖의 값 = 항상 같은 배치 (비교·재현용)")]
        [SerializeField]
        int randomSeed;
        NetworkList<DMStainState> stains;
        readonly List<float> amounts = new List<float>();
        readonly List<float> initialAmounts = new List<float>();
        readonly List<IDMStainView> visuals = new List<IDMStainView>();
        readonly List<DMDoll> staleDolls = new List<DMDoll>();
        readonly Dictionary<DMDoll, Footsteps> footsteps = new Dictionary<DMDoll, Footsteps>();
        readonly List<int> nearby = new List<int>();
        System.Random random = new System.Random();
        bool randomSpawned;
        const float FadeSeconds = 0.25f;
        readonly List<float> fade = new List<float>();
        class Footsteps
        {
            public int left;
            public int type;
            public Vector3 last;
            public bool armed = true;
        }

        public DMCleaningSettings Settings => settings;
        public int Count => stains == null ? 0 : stains.Count;

        public int CleanedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Count; i++)
                {
                    if (stains[i].Remaining == 0)
                    {
                        n++;
                    }
                }

                return n;
            }
        }

        public DMStainState this[int index] => stains[index];
        void Awake()
        {
            stains = new NetworkList<DMStainState>();
            Instance = this;
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            stains.OnListChanged += OnStainsChanged;
            for (int i = 0; i < Count; i++)
            {
                RefreshVisual(i, false);
            }

            if (!IsServer)
            {
                return;
            }

            foreach (DMStainMarker marker in FindObjectsByType<DMStainMarker>(FindObjectsSortMode.None))
            {
                if (marker.gameObject.scene != gameObject.scene)
                {
                    continue;
                }

                int type = settings != null && settings.stainTypes != null ? settings.stainTypes.IndexOf(marker.stainType) : -1;
                if (type < 0)
                {
                    Debug.LogWarning($"[DreamMovers] stain marker {marker.name}: type missing from settings; using type 0", marker);
                    type = 0;
                }

                ServerAdd(marker.transform.position, marker.transform.up, marker.diameter, type, DMStainOrigin.Placed);
            }
        }

        public override void OnNetworkDespawn()
        {
            stains.OnListChanged -= OnStainsChanged;
            if (Instance == this)
            {
                Instance = null;
            }

            foreach (IDMStainView visual in visuals)
            {
                visual.Dispose();
            }

            visuals.Clear();
            fade.Clear();
            footsteps.Clear();
        }

        public override void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            base.OnDestroy();
        }

        DMStainType TypeAt(int index) => settings != null && settings.stainTypes != null && index >= 0 && index < settings.stainTypes.Count ? settings.stainTypes[index] : null;
        public int ServerAdd(Vector3 position, Vector3 normal, float diameter, int typeIndex, DMStainOrigin origin)
        {
            if (!IsServer || !IsSpawned || settings == null || Count >= Mathf.Min(settings.maxStains, 65536) || typeIndex < 0 || typeIndex > byte.MaxValue || TypeAt(typeIndex) == null)
            {
                return -1;
            }

            DMStainType type = TypeAt(typeIndex);
            float amount = origin == DMStainOrigin.Smear ? settings.smearAmount : origin == DMStainOrigin.Footprint ? settings.footprintAmount : settings.stainAmount;
            amount = Mathf.Max(0.0001f, amount * Mathf.Max(0.01f, type.toughness));
            int index = Count;
            amounts.Add(amount);
            initialAmounts.Add(amount);
            stains.Add(new DMStainState { Id = (ushort)index, Position = position, Normal = normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.up, Diameter = Mathf.Max(0.01f, diameter), TypeIndex = (byte)typeIndex, Remaining = 100, Origin = origin });
            return index;
        }

        /// <summary>How much there is to wipe off a whole stain of this kind; a smear or a footprint is only a part of one.</summary>
        public float WholeStain(int typeIndex) => Mathf.Max(0.0001f, settings.stainAmount * Mathf.Max(0.01f, TypeAt(typeIndex).toughness));

        /// <summary>Server: one more of any kind that turns up in this dream, here.</summary>
        public int ServerAddRandom(Vector3 position, Vector3 normal)
        {
            int typeIndex = RandomType();
            return typeIndex < 0 ? -1 : ServerAdd(position, normal, RandomDiameter(TypeAt(typeIndex)), typeIndex, DMStainOrigin.Spawned);
        }

        float RandomDiameter(DMStainType type) => Mathf.Max(0.01f, type.diameter + ((float)random.NextDouble() * 2f - 1f) * type.diameterVariation);

        /// <summary>Of a stain. More than <see cref="DMUses"/> rounds away, so the last use does not end just before it is clean.</summary>
        const float LastBit = 0.005f;

        public float ServerScrub(int index, float amount, DMCleaningToolKind tool)
        {
            if (!IsServer || !IsSpawned || index < 0 || index >= Count || amount <= 0f)
            {
                return 0f;
            }

            DMStainState state = stains[index];
            DMStainType type = TypeAt(state.TypeIndex);
            if (type == null || (type.allowedTools & tool) == 0 || amounts[index] <= 0f)
            {
                return 0f;
            }

            // The last bit goes with the rest: rounding must not leave a stain nobody can see.
            float removed = amounts[index] - amount < initialAmounts[index] * LastBit ? amounts[index] : amount;
            amounts[index] -= removed;
            byte percent = (byte)(amounts[index] <= 0f ? 0 : Mathf.Clamp(Mathf.CeilToInt(amounts[index] / initialAmounts[index] * 100f), 1, 100));
            if (percent != state.Remaining)
            {
                state.Remaining = percent;
                stains[index] = state;
            }

            return removed;
        }

        public int FindStainsNear(Vector3 point, float radius, List<int> result)
        {
            result.Clear();
            for (int i = 0; i < Count; i++)
            {
                DMStainState s = stains[i];
                if (s.Remaining > 0 && Vector3.Distance(point, s.Position) <= Mathf.Max(0f, radius) + s.Diameter * 0.5f)
                {
                    result.Add(i);
                }
            }

            return result.Count;
        }

        public void ServerSpawnRandom(int players)
        {
            if (!IsServer || !IsSpawned || randomSpawned || settings == null)
            {
                return;
            }

            randomSpawned = true;
            if (randomSeed != 0)
            {
                random = new System.Random(randomSeed);
            }

            int count = Mathf.Max(0, settings.baseStainCount + settings.stainsPerExtraPlayer * Mathf.Max(0, players - 1));
            var points = new List<DMStainSpawnPoint>(GetComponentsInChildren<DMStainSpawnPoint>());
            for (int i = points.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (points[i], points[j]) = (points[j], points[i]);
            }

            for (int i = 0; i < count; i++)
            {
                int typeIndex = RandomType();
                DMStainType type = TypeAt(typeIndex);
                if (type == null)
                {
                    break;
                }

                for (int attempt = 0; attempt < 30; attempt++)
                {
                    Vector3 origin, direction;
                    if (attempt == 0 && i < points.Count)
                    {
                        origin = points[i].transform.position;
                        direction = -points[i].transform.up;
                    }
                    else
                    {
                        Vector3 offset = new Vector3(((float)random.NextDouble() - 0.5f) * spawnSize.x, spawnSize.y * 0.5f, ((float)random.NextDouble() - 0.5f) * spawnSize.z);
                        origin = transform.TransformPoint(spawnCenter + offset);
                        direction = -transform.up;
                    }

                    float distance = attempt == 0 && i < points.Count ? spawnRayDistance : Mathf.Max(0.01f, spawnSize.y);
                    if (!Physics.Raycast(origin, direction, out RaycastHit hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        continue;
                    }

                    bool clear = true;
                    for (int k = 0; k < Count; k++)
                    {
                        if (Vector3.Distance(hit.point, stains[k].Position) < minimumSpacing)
                        {
                            clear = false;
                            break;
                        }
                    }

                    if (!clear)
                    {
                        continue;
                    }

                    ServerAdd(hit.point, hit.normal, RandomDiameter(type), typeIndex, DMStainOrigin.Spawned);
                    break;
                }
            }
        }

        int RandomType()
        {
            if (settings.stainTypes == null)
            {
                return -1;
            }

            float total = 0f;
            int limit = Mathf.Min(256, settings.stainTypes.Count);
            for (int i = 0; i < limit; i++)
            {
                if (TypeAt(i) != null)
                {
                    total += Mathf.Max(0f, TypeAt(i).spawnWeight);
                }
            }

            if (total <= 0f)
            {
                return -1;
            }

            float choice = (float)random.NextDouble() * total;
            for (int i = 0; i < limit; i++)
            {
                DMStainType t = TypeAt(i);
                if (t == null)
                {
                    continue;
                }

                choice -= Mathf.Max(0f, t.spawnWeight);
                if (choice < 0f)
                {
                    return i;
                }
            }

            return -1;
        }

        void OnStainsChanged(NetworkListEvent<DMStainState> change)
        {
            if (change.Index >= 0 && change.Index < Count)
            {
                RefreshVisual(change.Index, true);
            }
            else
            {
                for (int i = 0; i < Count; i++)
                {
                    RefreshVisual(i, false);
                }
            }
        }

        void RefreshVisual(int index, bool animate)
        {
            while (visuals.Count <= index)
            {
                IDMStainView view = settings != null && settings.drawMode == DMStainDrawMode.Decal ? (IDMStainView)new DMStainDecalView(transform, TypeAt(stains[visuals.Count].TypeIndex)?.decalMaterial ?? settings.decalMaterial) : new DMStainQuadView(transform, settings != null ? settings.quadMaterial : null);
                visuals.Add(view);
                fade.Add(0f);
            }

            DMStainState state = stains[index];
            fade[index] = state.Remaining == 0 && animate ? FadeSeconds : 0f;
            Draw(index);
            if (fade[index] > 0f && state.Origin != DMStainOrigin.Footprint && state.Origin != DMStainOrigin.Smear)
            {
                // Every machine sees the last of it go by itself: nothing to send.
                DMRoundEffects.MomentHere(DMMoment.Cleaned, state.Position + state.Normal * 0.05f, Vector3.one * (state.Diameter * 0.5f));
                DMSounds.Play(DMSoundCue.Cleaned, state.Position);
            }
        }

        /// <summary>How clearly it is seen, 0..1: paler as it is scrubbed, but never hard to find.</summary>
        public float StrengthOf(int index) => Mathf.Lerp(settings != null ? settings.faintest : 0f, 1f, stains[index].Remaining * 0.01f);

        /// <summary>The last of it shrinks away.</summary>
        void Draw(int index)
        {
            DMStainState state = stains[index];
            DMStainType type = TypeAt(state.TypeIndex);
            visuals[index].Refresh(state, type != null ? type.color : Color.black, StrengthOf(index), state.Remaining > 0 ? 1f : fade[index] / FadeSeconds);
        }

        void Update()
        {
            for (int i = 0; i < fade.Count; i++)
            {
                if (fade[i] <= 0f)
                {
                    continue;
                }

                fade[i] = Mathf.Max(0f, fade[i] - Time.deltaTime);
                Draw(i);
            }

            if (IsServer && IsSpawned && settings != null && settings.footprintsEnabled)
            {
                UpdateFootprints();
            }
        }

        void UpdateFootprints()
        {
            staleDolls.Clear();
            foreach (DMDoll doll in footsteps.Keys)
            {
                if (doll == null || !doll.IsSpawned || !DMDoll.All.Contains(doll))
                {
                    staleDolls.Add(doll);
                }
            }

            foreach (DMDoll doll in staleDolls)
            {
                footsteps.Remove(doll);
            }

            foreach (DMDoll doll in DMDoll.All)
            {
                if (doll == null || !doll.IsSpawned || doll.IsHiding)
                {
                    continue;
                }

                if (!footsteps.TryGetValue(doll, out Footsteps step))
                {
                    step = new Footsteps();
                    footsteps.Add(doll, step);
                }

                Vector3 foot = doll.transform.position;
                bool touching = false;
                int type = 0;
                FindStainsNear(foot, 0.1f, nearby);
                foreach (int index in nearby)
                {
                    DMStainState s = stains[index];
                    if (s.Origin != DMStainOrigin.Footprint && Vector3.Dot(s.Normal, Vector3.up) > 0.7f && Mathf.Abs(foot.y - s.Position.y) < 0.3f)
                    {
                        touching = true;
                        type = s.TypeIndex;
                        break;
                    }
                }

                if (!touching)
                {
                    step.armed = true;
                }

                if (touching && step.armed && step.left == 0)
                {
                    step.left = settings.footprintCount;
                    step.type = type;
                    step.last = foot;
                    step.armed = false;
                }

                if (step.left <= 0)
                {
                    continue;
                }

                Vector3 delta = foot - step.last;
                delta.y = 0f;
                if (delta.magnitude < Mathf.Max(0.01f, settings.footprintSpacing))
                {
                    continue;
                }

                if (DMPhysics.Linecast(foot + Vector3.up * 0.2f, foot + Vector3.down * 0.4f, doll.transform, out RaycastHit hit) && Vector3.Dot(hit.normal, Vector3.up) > 0.7f)
                {
                    ServerAdd(hit.point, hit.normal, settings.footprintDiameter, step.type, DMStainOrigin.Footprint);
                    step.left--;
                    step.last = foot;
                }
            }
        }
    }
}
