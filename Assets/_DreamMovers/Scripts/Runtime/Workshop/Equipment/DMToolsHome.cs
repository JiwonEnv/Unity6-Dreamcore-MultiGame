using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part of the room's state object: after a dream that went well, the things taken out in it (<see cref="DMTakeHome"/>) that are
    /// at the way out go home with the dolls: in a hand, in a pocket or on the floor there, or tied to an antique that was
    /// handed over. Everything else stays behind. Without this part nothing that was taken out ever comes home.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMWorkshop))]
    public class DMToolsHome : MonoBehaviour
    {
        DMWorkshop workshop;
        DMGameState state;
        /// <summary>Server: what was tied to the antiques handed over in this dream.</summary>
        readonly List<DMEquipmentData> handedOver = new List<DMEquipmentData>();

        void Awake()
        {
            workshop = GetComponent<DMWorkshop>();
            state = GetComponent<DMGameState>();
        }

        void OnEnable()
        {
            workshop.Settling += OnSettling;
            state.Banked += OnBanked;
        }

        void OnDisable()
        {
            workshop.Settling -= OnSettling;
            state.Banked -= OnBanked;
        }

        void OnBanked(DMValuable valuable)
        {
            if (valuable.TryGetComponent(out DMTakeHome part) && part.Item != null)
            {
                handedOver.Add(part.Item);
            }
        }

        /// <summary>Only the server settles.</summary>
        void OnSettling(DMDreamSettling dream)
        {
            if (!dream.Finished || dream.Lost)
            {
                handedOver.Clear();
                return;
            }
            dream.Home.AddRange(handedOver);
            handedOver.Clear();
            foreach (DMTakeHome part in DMTakeHome.All)
            {
                if (part.Item != null && part.Tool.IsSpawned && !part.Tool.IsExtracted && IsAtTheWayOut(part.Tool))
                {
                    dream.Home.Add(part.Item);
                }
            }
        }

        /// <summary>On their feet there. A dream without a way out ends where they are. Null (caught, or gone): no.</summary>
        public static bool IsAtTheWayOut(DMDoll doll) =>
            doll != null && !doll.IsDowned && (DMEscapePoint.Instance == null || DMEscapePoint.Instance.Contains(doll.Center));

        /// <summary>With whoever stands there, or lying there.</summary>
        static bool IsAtTheWayOut(DMValuable tool)
        {
            DMEscapePoint exit = DMEscapePoint.Instance;
            foreach (DMDoll doll in DMDoll.All)
            {
                if (doll.Grab.HeldValuable == tool || (doll.Pocket != null && doll.Pocket.SlotOf(tool) != DMPocket.None))
                {
                    return IsAtTheWayOut(doll);
                }
            }
            return exit != null && !tool.IsPocketed && exit.Contains(tool.transform.position);
        }
    }
}
