using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: a place that gets dirty tools clean (the bucket). A tool whose working end stays inside the trigger long enough is
    /// clean, if this is a way that works on it (<see cref="DMCleanMethod"/>). The server decides.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class DMCleanStation : MonoBehaviour
    {
        static readonly List<DMCleanStation> All = new List<DMCleanStation>();

        [Tooltip("이곳에서 되는 방법. 도구의 '깨끗하게 하는 방법'에 같은 에셋이 있어야 깨끗해진다.")]
        [SerializeField] DMCleanMethod gives;

        readonly Dictionary<DMSoils, float> times = new Dictionary<DMSoils, float>();
        Collider area;

        public DMCleanMethod Gives { get => gives; set => gives = value; }

        /// <summary>The one this point is in, or null.</summary>
        public static DMCleanStation At(Vector3 point) => All.Find(station => station.Contains(point));

        void Awake()
        {
            area = GetComponent<Collider>();
            area.isTrigger = true;
        }

        void OnEnable() => All.Add(this);

        void OnDisable()
        {
            All.Remove(this);
            times.Clear();
        }

        void FixedUpdate()
        {
            if (!DMNet.IsServer || gives == null)
            {
                return;
            }
            foreach (DMSoils tool in DMSoils.All)
            {
                if (!tool.IsCleanedBy(gives) || !Contains(tool.End))
                {
                    times.Remove(tool);
                    continue;
                }
                times.TryGetValue(tool, out float inside);
                times[tool] = inside += Time.fixedDeltaTime;
                if (inside >= gives.seconds && tool.ServerClean())
                {
                    DMSounds.PlayForEveryone(gives.sound, tool.End);
                    DMRoundEffects.Moment(DMMoment.Rinsed, tool.End, Vector3.one * 0.3f);
                }
            }
        }

        bool Contains(Vector3 point) => (area.ClosestPoint(point) - point).sqrMagnitude < 0.000001f;
    }
}
