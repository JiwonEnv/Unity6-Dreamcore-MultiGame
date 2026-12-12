using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Rinses mop heads that remain inside its trigger on the server.</summary>
    [RequireComponent(typeof(Collider))]
    public class DMBucket : MonoBehaviour
    {
        readonly Dictionary<DMMop, float> rinseTimes = new Dictionary<DMMop, float>();
        readonly List<DMMop> stale = new List<DMMop>();
        Collider rinseArea;

        void Awake()
        {
            rinseArea = GetComponent<Collider>();
            rinseArea.isTrigger = true;
        }

        void FixedUpdate()
        {
            if (!DMNet.IsServer)
            {
                return;
            }
            DMStainField field = DMStainField.Instance;
            DMCleaningSettings settings = field != null ? field.Settings : null;
            if (settings == null)
            {
                rinseTimes.Clear();
                return;
            }
            stale.Clear();
            foreach (DMMop mop in rinseTimes.Keys)
            {
                if (mop == null || !mop.IsSpawned || !Contains(mop.HeadPosition))
                {
                    stale.Add(mop);
                }
            }
            foreach (DMMop mop in stale)
            {
                rinseTimes.Remove(mop);
            }
            foreach (DMValuable valuable in DMValuable.All)
            {
                if (!(valuable is DMMop mop) || !mop.IsSpawned || !Contains(mop.HeadPosition))
                {
                    continue;
                }
                rinseTimes.TryGetValue(mop, out float elapsed);
                elapsed += Time.fixedDeltaTime;
                if (elapsed >= settings.rinseSeconds)
                {
                    mop.ServerRinse();
                }
                rinseTimes[mop] = elapsed;
            }
        }

        bool Contains(Vector3 point)
        {
            return (rinseArea.ClosestPoint(point) - point).sqrMagnitude < 0.000001f;
        }
    }
}