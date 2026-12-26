using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Something to throw about in the workshop: carried and thrown like an antique, but it cannot break, be sold or be put
    /// away. Remembers from where it was last let go (<see cref="DMToyBasket"/>), and goes home when nobody cares for it.
    /// </summary>
    public class DMToy : DMValuable
    {
        [SerializeField] DMToySettings settings;

        static PhysicsMaterial rubber;

        Vector3 home;
        Quaternion homeRotation;
        float homeAt = float.PositiveInfinity;
        Vector3? letGoFrom;

        public DMToySettings Settings => settings;
        public override bool CanExtract => false;
        public override bool ShowsPrice => false;

        /// <summary>Server, before Spawn: this one, and where it belongs.</summary>
        public void Init(DMValuableData data, Transform spot)
        {
            InitFromData(data);
            home = spot.position;
            homeRotation = spot.rotation;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (rubber == null)
            {
                rubber = new PhysicsMaterial("DM Toy") { bounceCombine = PhysicsMaterialCombine.Maximum };
            }
            rubber.bounciness = settings.bounciness;
            foreach (Collider part in GetComponentsInChildren<Collider>())
            {
                part.sharedMaterial = rubber;
            }
        }

        public override void AddHolder()
        {
            base.AddHolder();
            letGoFrom = null;
            homeAt = float.PositiveInfinity;
        }

        public override void RemoveHolder()
        {
            base.RemoveHolder();
            if (NumHolders > 0)
            {
                return;
            }
            DMDoll thrower = LastHolder.HasValue ? DMDoll.ForClient(LastHolder.Value) : null;
            letGoFrom = thrower != null ? thrower.transform.position : (Vector3?)null;
            GoHomeIn(settings.homeSeconds > 0f ? settings.homeSeconds : float.PositiveInfinity);
        }

        /// <summary>Server: where the one who threw it stood. Only once for every throw; false when nobody threw it.</summary>
        public bool TakeThrow(out Vector3 from)
        {
            from = letGoFrom ?? Vector3.zero;
            bool thrown = letGoFrom.HasValue && NumHolders == 0;
            if (thrown)
            {
                letGoFrom = null;
            }
            return thrown;
        }

        /// <summary>Server: unless somebody takes it before.</summary>
        public void GoHomeIn(float seconds) => homeAt = Time.time + seconds;

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || NumHolders > 0 || (Time.time < homeAt && transform.position.y > settings.lostBelow))
            {
                return;
            }
            homeAt = float.PositiveInfinity;
            letGoFrom = null;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            ServerPlace(home, homeRotation);
        }
    }
}
