using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Something the players carry on the thread: a name, a weight, a look and a value. Physics and value live on the
    /// server; clients only see the synced result (NetworkTransform + NetworkRigidbody make the body kinematic there).
    /// Everything else is a part beside it, and each may be missing (Scripts/Runtime/Parts/README.md): cracking and
    /// breaking, bump noise, shards, being turned, a price tag, being banked. Ported from the UE5 ADMValuable.
    /// The look is a child "Shape" sized from the spec, so the root stays unscaled for the network transform.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class DMValuable : NetworkBehaviour
    {
        // Angular damping while held keeps an off-center grab from spinning the item like a propeller.
        const float HeldAngularDamping = 8f;
        const float FreeAngularDamping = 0.1f;

        /// <summary>Every spawned antique on this machine (cotton balls too).</summary>
        public static readonly List<DMValuable> All = new List<DMValuable>();

        [Header("Valuable (items placed by hand; spawned ones take the spec)")]
        [SerializeField] string displayName = "골동품";
        [SerializeField, Min(0)] int baseValue = 1000;
        [Tooltip("Heavier than one player's grab strength (DMGrab.MaxLiftKg) means it needs two.")]
        [SerializeField, Min(0.1f)] protected float massKg = 2f;
        [Tooltip("이미 모델과 콜라이더가 있는 오브젝트: 도형을 만들지 않고 그대로 쓴다.")]
        [SerializeField] protected bool keepOwnModel;
        [SerializeField] protected DMShape shape = DMShape.Cube;
        [SerializeField] protected Vector3 size = new Vector3(0.3f, 0.3f, 0.3f);
        [SerializeField] protected Color tint = new Color(0.9f, 0.75f, 0.45f);
        [SerializeField, Range(0f, 1f)] protected float roughness = 0.6f;
        [SerializeField, Range(0f, 1f)] protected float metallic;

        readonly NetworkVariable<int> currentValue = new NetworkVariable<int>();
        readonly NetworkVariable<int> numHolders = new NetworkVariable<int>();
        /// <summary>People a strap around it stands in for.</summary>
        readonly NetworkVariable<byte> strapHelp = new NetworkVariable<byte>();
        /// <summary>In somebody's pocket (<see cref="DMPocket"/>): out of sight, touching nothing.</summary>
        readonly NetworkVariable<bool> pocketed = new NetworkVariable<bool>();
        /// <summary>Unset for items placed by hand, which carry their look in the fields above.</summary>
        readonly NetworkVariable<DMValuableSpec> spec = new NetworkVariable<DMValuableSpec>();
        /// <summary>Set before Spawn, sent with it: a network value cannot be written earlier.</summary>
        DMValuableSpec startSpec;

        Rigidbody body;
        DMBreakable breakable;
        DMDeliverable deliverable;
        DMPriceTag priceTag;
        DMQuirky quirky;
        Renderer[] looks = System.Array.Empty<Renderer>();
        /// <summary>What was switched off when it went into a pocket, to be switched on again.</summary>
        readonly List<Renderer> hidden = new List<Renderer>();
        readonly List<Collider> untouchable = new List<Collider>();
        Transform shapeTransform;
        bool extracted;

        public Rigidbody Body => body;
        public virtual string DisplayName => displayName;
        /// <summary>Frightened: it has to be calmed before anything else can be done with it (<see cref="DMFear"/>).</summary>
        public bool IsScared => Fear != null && Fear.IsScared;
        /// <summary>Its name as the screen shows it.</summary>
        public string Title => IsScared ? DMText.With($"겁먹은 {DisplayName}")
            : Quirk != null ? DMText.With($"{Quirk.displayName} {DisplayName}") : DMText.Of(DisplayName);
        /// <summary>What makes it harder to carry, or null.</summary>
        public DMQuirk Quirk => quirky != null ? quirky.Quirk : null;
        public virtual bool CanExtract => deliverable != null && deliverable.enabled && !IsScared;
        /// <summary>Can be thrown off the thread (<see cref="DMThrow"/>).</summary>
        public virtual bool CanThrow => true;
        /// <summary>It is somebody, not a thing: never pocketed or strapped, and shown as a friend.</summary>
        public virtual bool IsFriend => false;
        public virtual bool ShowsPrice => priceTag != null && priceTag.enabled;
        protected virtual int InitialValue => baseValue;
        public int CurrentValue => currentValue.Value;
        public int Cracks => breakable != null ? breakable.Cracks : 0;
        public int MaxCracks => breakable != null ? breakable.MaxCracks : 0;
        /// <summary>How a holder may turn it, or null when it cannot be turned.</summary>
        public DMRotatable Rotatable { get; private set; }
        /// <summary>Null for what hangs on the thread by the point it was grabbed at.</summary>
        public DMToolGrip Grip { get; private set; }
        /// <summary>Null when it can never be frightened.</summary>
        public DMFear Fear { get; private set; }
        public int NumHolders => numHolders.Value;
        public float MassKg => massKg;
        public int Padding => breakable != null ? breakable.Padding : 0;
        /// <summary>One the dream asks for: it cannot crack.</summary>
        public bool IsSturdy => breakable != null && breakable.IsSturdy;
        public bool IsStrapped => strapHelp.Value > 0;
        public bool IsPocketed => pocketed.Value;

        /// <summary>How many have to pull together to lift it, each this strong.</summary>
        public virtual int PeopleNeeded(float maxLiftKg) => Mathf.Max(1, Mathf.CeilToInt(massKg / maxLiftKg) - strapHelp.Value);

        /// <summary>How much stronger each holder pulls on it than on a bare item: a strap, wheels.</summary>
        public virtual float PullScale(float maxLiftKg) => (float)Mathf.Max(1, Mathf.CeilToInt(massKg / maxLiftKg)) / PeopleNeeded(maxLiftKg);

        /// <summary>The pull of one thread as this item takes it.</summary>
        public virtual Vector3 LimitPull(Vector3 force) => force;

        /// <summary>Server: tied up so that this many fewer people are needed.</summary>
        public void ServerStrap(int helpers) => strapHelp.Value = (byte)Mathf.Clamp(helpers, 0, byte.MaxValue);
        public bool IsExtracted => extracted;
        /// <summary>Full size of the shape in meters (for price tags and spawn checks).</summary>
        public Vector3 Size => size;

        /// <summary>Name, look, weight and full value as they are now (also for one placed by hand).</summary>
        public DMValuableSpec CurrentSpec
        {
            get
            {
                if (spec.Value.IsSet)
                {
                    return spec.Value;
                }
                var fixedName = new FixedString64Bytes();
                fixedName.CopyFromTruncated(displayName);
                return new DMValuableSpec
                {
                    Name = fixedName, Shape = shape, Size = size, MassKg = massKg, Value = baseValue,
                    Tint = tint, Roughness = roughness, Metallic = metallic
                };
            }
        }

        protected virtual void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.angularDamping = FreeAngularDamping;
            breakable = GetComponent<DMBreakable>();
            deliverable = GetComponent<DMDeliverable>();
            priceTag = GetComponent<DMPriceTag>();
            Rotatable = GetComponent<DMRotatable>();
            Grip = GetComponent<DMToolGrip>();
            Fear = GetComponent<DMFear>();
            quirky = GetComponent<DMQuirky>();
            if (breakable != null)
            {
                breakable.Cracked += OnCracked;
                breakable.Broke += OnBroke;
                breakable.CracksChanged += ApplyLook;
            }
        }

        /// <summary>
        /// Server, before Spawn: turns a default item into this antique. The look and weight go to everyone with the
        /// spawn; break, noise and shard numbers are only needed here, where they are decided.
        /// </summary>
        public void InitFromData(DMValuableData data)
        {
            startSpec = data.ToSpec();
            if (breakable != null)
            {
                breakable.Configure(data.breakPreset, data.crackSpeed);
            }
            if (DMWeather.Now is DMDreamWeather weather)
            {
                MakeWorth(weather.value);
                if (breakable != null)
                {
                    breakable.Configure(null, breakable.CrackSpeed * weather.sturdiness);
                }
            }
            if (data.noisePreset != null && TryGetComponent(out DMBumpNoise bumpNoise))
            {
                bumpNoise.Preset = data.noisePreset;
            }
            if (TryGetComponent(out DMShardBurst shards))
            {
                shards.Configure(data.shardPreset, data.tint, data.size);
            }
            ApplySpec(startSpec);
        }

        /// <summary>Server, before Spawn: worth this many times as much, in tens.</summary>
        public void MakeWorth(float times) => startSpec.Value = Mathf.RoundToInt(startSpec.Value * times / 10f) * 10;

        /// <summary>Server, before Spawn: nothing will crack this one.</summary>
        public void MakeSturdy()
        {
            if (breakable != null)
            {
                breakable.MakeSturdy();
            }
        }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            if (IsServer && startSpec.IsSet)
            {
                spec.Value = startSpec;
            }
            spec.OnValueChanged += OnSpecChanged;
            pocketed.OnValueChanged += OnPocketedChanged;
            ApplySpec(spec.Value);
            if (IsServer)
            {
                currentValue.Value = InitialValue;
            }
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
            spec.OnValueChanged -= OnSpecChanged;
            pocketed.OnValueChanged -= OnPocketedChanged;
        }

        void OnSpecChanged(DMValuableSpec previous, DMValuableSpec current) => ApplySpec(current);

        void ApplySpec(in DMValuableSpec s)
        {
            if (s.IsSet)
            {
                displayName = s.Name.ToString();
                baseValue = s.Value;
                massKg = s.MassKg;
                shape = s.Shape;
                size = s.Size;
                tint = s.Tint;
                roughness = s.Roughness;
                metallic = s.Metallic;
            }
            BuildShape();
            ApplyLook();
            ApplyPocketed();
        }

        // ---- In a pocket ----

        void OnPocketedChanged(bool before, bool now) => ApplyPocketed();

        /// <summary>Server: into a pocket, or out of it. Nobody may be holding it.</summary>
        public void ServerPocket(bool into)
        {
            if (into && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.isKinematic = into;
            pocketed.Value = into;
            ApplyPocketed();
        }

        /// <summary>Server: there at once, without gliding over on the others' screens.</summary>
        public void ServerPlace(Vector3 at, Quaternion rotation)
        {
            transform.SetPositionAndRotation(at, rotation);
            body.position = at;
            body.rotation = rotation;
            if (TryGetComponent(out NetworkTransform sync))
            {
                sync.Teleport(at, rotation, transform.localScale);
            }
            Physics.SyncTransforms();
        }

        void ApplyPocketed()
        {
            foreach (Renderer look in hidden)
            {
                if (look != null)
                {
                    look.enabled = true;
                }
            }
            hidden.Clear();
            foreach (Collider part in untouchable)
            {
                if (part != null)
                {
                    part.enabled = true;
                }
            }
            untouchable.Clear();
            if (shapeTransform != null)
            {
                shapeTransform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            if (!IsPocketed)
            {
                return;
            }
            foreach (Renderer look in GetComponentsInChildren<Renderer>())
            {
                if (look.enabled)
                {
                    look.enabled = false;
                    hidden.Add(look);
                }
            }
            foreach (Collider part in GetComponentsInChildren<Collider>())
            {
                if (part.enabled)
                {
                    part.enabled = false;
                    untouchable.Add(part);
                }
            }
        }

        /// <summary>This machine, every frame it is the chosen thing of a pocket: only its look, there.</summary>
        public void ShowInHand(Vector3 at, Quaternion rotation)
        {
            if (shapeTransform == null)
            {
                return;
            }
            foreach (Renderer look in hidden)
            {
                // What hangs on the shape (a ribbon) comes along; other parts of the item stay away.
                if (look != null && look.transform.IsChildOf(shapeTransform))
                {
                    look.enabled = true;
                }
            }
            shapeTransform.SetPositionAndRotation(at, rotation);
        }

        /// <summary>Still in the pocket, but no longer in the hand.</summary>
        public void PutOutOfSight() => ApplyPocketed();

        /// <summary>Where the parts of its look hang; null with a model of its own.</summary>
        protected Transform ShapeRoot => shapeTransform;

        /// <summary>The child that holds the mesh and the collider, rebuilt when the shape changes.</summary>
        void BuildShape()
        {
            body.mass = massKg;
            if (keepOwnModel)
            {
                looks = GetComponentsInChildren<Renderer>();
                return;
            }
            if (shapeTransform == null)
            {
                var child = new GameObject("Shape");
                child.transform.SetParent(transform, false);
                shapeTransform = child.transform;
                child.AddComponent<MeshFilter>();
                var shapeRenderer = child.AddComponent<MeshRenderer>();
                shapeRenderer.sharedMaterial = DMShapes.SharedMaterial;
                looks = new Renderer[] { shapeRenderer };
            }
            shapeTransform.localScale = DMShapes.ScaleFor(shape, size);
            Mesh mesh = DMShapes.GetMesh(shape);
            shapeTransform.GetComponent<MeshFilter>().sharedMesh = mesh;
            foreach (Collider old in shapeTransform.GetComponents<Collider>())
            {
                Destroy(old);
            }
            if (shape == DMShape.Cube)
            {
                shapeTransform.gameObject.AddComponent<BoxCollider>();
            }
            else
            {
                var hull = shapeTransform.gameObject.AddComponent<MeshCollider>();
                hull.sharedMesh = mesh;
                hull.convex = true;
            }
        }

        void ApplyLook()
        {
            // Each crack darkens it, so damage reads at a glance before the HUD number does. A cracked surface loses its shine.
            float damage = breakable != null ? breakable.Damage : 0f;
            if (keepOwnModel && damage <= 0f)
            {
                // A model with its own materials keeps them as they are until it cracks.
                return;
            }
            Color color = Color.Lerp(keepOwnModel ? Color.white : tint, new Color(0.08f, 0.06f, 0.06f), damage * 0.8f);
            foreach (Renderer look in looks)
            {
                DMShapes.Tint(look, color, Mathf.Lerp(roughness, 0.8f, damage), metallic);
            }
        }

        /// <summary>Server: the player who took it last, for what comes of it afterwards; null when nobody has.</summary>
        public ulong? LastHolder { get; private set; }
        float letGoAt;
        /// <summary>Broken this soon (s) after it left a hand, it was dropped or thrown.</summary>
        const float StillTheirs = 5f;

        public void SetLastHolder(ulong clientId) => LastHolder = clientId;

        /// <summary>Server: called by grabs as players start and stop holding this.</summary>
        public virtual void AddHolder()
        {
            numHolders.Value++;
            body.angularDamping = HeldAngularDamping;
            body.WakeUp();
        }

        public virtual void RemoveHolder()
        {
            numHolders.Value = Mathf.Max(0, numHolders.Value - 1);
            letGoAt = Time.time;
            if (numHolders.Value == 0)
            {
                body.angularDamping = FreeAngularDamping;
            }
        }

        /// <summary>Server: bank the current value and remove the item.</summary>
        public virtual void Extract()
        {
            if (!IsServer || extracted || !CanExtract)
            {
                return;
            }
            extracted = true;
            if (DMGameState.Instance != null)
            {
                DMGameState.Instance.Bank(this);
            }
            if (LastHolder.HasValue)
            {
                DMDeeds.Add(LastHolder.Value, DMDeed.Delivered);
            }
            NetworkObject.Despawn(true);
        }

        /// <summary>For subclasses that leave through the extraction zone without banking value.</summary>
        protected void MarkExtracted() => extracted = true;

        /// <summary>Server: a crack that did not break it costs this share of its full value.</summary>
        void OnCracked(float loss, Vector3 at)
        {
            currentValue.Value = Mathf.Max(0, currentValue.Value - Mathf.RoundToInt(baseValue * loss));
        }

        /// <summary>Server: gone for good; the part despawns it right after.</summary>
        void OnBroke()
        {
            currentValue.Value = 0;
            extracted = true;
            if (DMGameState.Instance != null)
            {
                DMGameState.Instance.AddBroken(baseValue);
            }
            if (LastHolder.HasValue && (NumHolders > 0 || Time.time - letGoAt < StillTheirs))
            {
                DMDeeds.Add(LastHolder.Value, DMDeed.Broke);
            }
        }
    }
}
