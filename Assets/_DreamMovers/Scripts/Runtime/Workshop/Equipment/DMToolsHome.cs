using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part of the room's state object: after a dream that went well, the tools (<see cref="DMTakeHome"/>) at the way out go
    /// home with the dolls: in a hand, in a pocket or on the floor there. Everything else stays behind. Without this part no
    /// tool ever comes home.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMWorkshop))]
    public class DMToolsHome : MonoBehaviour
    {
        DMWorkshop workshop;

        void Awake() => workshop = GetComponent<DMWorkshop>();

        void OnEnable() => workshop.Settling += OnSettling;

        void OnDisable() => workshop.Settling -= OnSettling;

        /// <summary>Only the server settles.</summary>
        void OnSettling(DMDreamSettling dream)
        {
            if (!dream.Finished || dream.Lost)
            {
                return;
            }
            foreach (DMTakeHome part in DMTakeHome.All)
            {
                if (part.Item != null && part.Tool.IsSpawned && IsAtTheWayOut(part.Tool))
                {
                    dream.Home.Add(part.Item);
                }
            }
        }

        /// <summary>With whoever stands there, or lying there. A dream without a way out ends where they are.</summary>
        static bool IsAtTheWayOut(DMValuable tool)
        {
            DMEscapePoint exit = DMEscapePoint.Instance;
            foreach (DMDoll doll in DMDoll.All)
            {
                if (doll.Grab.HeldValuable == tool || (doll.Pocket != null && doll.Pocket.SlotOf(tool) != DMPocket.None))
                {
                    return !doll.IsDowned && (exit == null || exit.Contains(doll.Center));
                }
            }
            return exit != null && !tool.IsPocketed && exit.Contains(tool.transform.position);
        }
    }
}
