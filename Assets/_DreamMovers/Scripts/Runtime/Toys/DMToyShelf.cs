using UnityEngine;

namespace DreamMovers
{
    /// <summary>Puts the toys out when the workshop is ready, one on each spot. In the Workshop scene; does its work on the server.</summary>
    public class DMToyShelf : MonoBehaviour
    {
        [SerializeField] DMToy prefab;
        [Tooltip("장난감이 놓이는 자리. 자리보다 장난감이 많으면 남는 것은 나오지 않는다.")]
        [SerializeField] Transform[] spots;

        void Update()
        {
            // Somebody may leave in the very moment it is ready.
            if (DMWaitingRoom.Instance == null || !DMWaitingRoom.Instance.IsReady || !DMRoomFlow.IsRoomOpen)
            {
                return;
            }
            enabled = false;
            DMToySettings settings = prefab.Settings;
            for (int i = 0; settings.enabled && i < settings.toys.Count && i < spots.Length; i++)
            {
                DMToy toy = Instantiate(prefab, spots[i].position, spots[i].rotation);
                toy.Init(settings.toys[i], spots[i]);
                toy.NetworkObject.Spawn(true);
            }
        }
    }
}
