using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Every room scene carries a network object, switched off. When the scene opens a room (from the menu, or played
    /// straight in the editor and tests) it is switched on; when the room is already running and the host moves
    /// everyone here, the running one stays and this copy is thrown away. Netcode keeps only one network object
    /// alive across scenes and does not sort out a second one by itself.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class DMNetworkBootstrap : MonoBehaviour
    {
        [Tooltip("The scene's network object, kept inactive in the scene.")]
        [SerializeField] GameObject network;

        void Awake()
        {
            if (network == null)
            {
                return;
            }
            if (NetworkManager.Singleton != null)
            {
                Destroy(network);
                return;
            }
            // Netcode refuses a parented network object.
            network.transform.SetParent(null, false);
            network.SetActive(true);
        }
    }
}
