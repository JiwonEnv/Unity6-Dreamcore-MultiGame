using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: a thing in a dream that can be taken home (<see cref="DMToolsHome"/>). It knows what it is on the workshop's
    /// shelf. A tool without this part stays in the dream. What has no body of its own there (a strap) goes along with the
    /// thing it is tied to.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMValuable))]
    public class DMTakeHome : MonoBehaviour
    {
        /// <summary>Every one there is right now.</summary>
        public static readonly List<DMTakeHome> All = new List<DMTakeHome>();

        [Tooltip("공방에 들고 오면 장비 선반의 이것이 된다.")]
        [SerializeField] DMEquipmentData item;

        public DMEquipmentData Item => item;
        public DMValuable Tool { get; private set; }

        void Awake() => Tool = GetComponent<DMValuable>();

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        /// <summary>Server: from now on this goes wherever that thing goes.</summary>
        public static void Tie(DMValuable to, DMEquipmentData item) => to.gameObject.AddComponent<DMTakeHome>().item = item;

        /// <summary>Server: it came off the shelf, so that is what it is again at home.</summary>
        public static void Mark(Component tool, DMEquipmentData from)
        {
            if (from != null && tool.TryGetComponent(out DMTakeHome part))
            {
                part.item = from;
            }
        }
    }
}
