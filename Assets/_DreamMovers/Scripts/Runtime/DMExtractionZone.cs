using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The music box bed. Items let go of inside the box are banked; items still on a thread are not, so players can
    /// carry through it without cashing in by accident. Banking runs on the server; every machine sees the pad.
    /// Ported from the UE5 ADMExtractionZone (3 x 3 x 2 m).
    /// </summary>
    public class DMExtractionZone : MonoBehaviour
    {
        public static DMExtractionZone Instance { get; private set; }

        [Tooltip("Zone size in meters, centered on this object.")]
        [SerializeField] Vector3 size = new Vector3(3f, 2f, 3f);
        [SerializeField, Min(0.05f)] float checkInterval = 0.2f;

        readonly Collider[] inside = new Collider[64];
        readonly HashSet<DMValuable> found = new HashSet<DMValuable>();
        float nextCheck;

        public Vector3 Size => size;
        public DMDeliveryPad Pad { get; private set; }
        /// <summary>Where delivered items go in: the middle of the floor.</summary>
        public Vector3 Mouth => transform.TransformPoint(new Vector3(0f, -size.y * 0.5f, 0f));

        void Awake()
        {
            Instance = this;
            // A floor pad, so that the zone can be seen until it has real art.
            Pad = DMDeliveryPad.Create(this);
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>The item's center is inside the zone.</summary>
        public bool Contains(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.y) <= size.y * 0.5f && Mathf.Abs(local.z) <= size.z * 0.5f;
        }

        void Update()
        {
            if (!DMNet.IsServer || Time.time < nextCheck)
            {
                return;
            }
            // After the round (the summary seconds) nothing is banked: items would vanish without counting.
            DMGameState state = DMGameState.Instance;
            if (state != null && state.RoundState != DMRoundState.Playing)
            {
                return;
            }
            nextCheck = Time.time + checkInterval;
            BankItemsInside();
        }

        void BankItemsInside()
        {
            found.Clear();
            int count = Physics.OverlapBoxNonAlloc(transform.position, size * 0.5f, inside, transform.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
            {
                DMValuable valuable = inside[i].GetComponentInParent<DMValuable>();
                if (valuable != null && valuable.IsSpawned)
                {
                    found.Add(valuable);
                }
            }
            foreach (DMValuable valuable in found)
            {
                if (valuable.CanExtract && valuable.NumHolders == 0)
                {
                    valuable.Extract();
                }
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.95f, 0.75f, 0.35f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
