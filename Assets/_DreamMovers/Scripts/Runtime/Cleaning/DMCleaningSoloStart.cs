using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Starts a solo room when a cleaning sandbox is opened directly.</summary>
    public class DMCleaningSoloStart : MonoBehaviour
    {
        IEnumerator Start()
        {
            yield return null;
            if (NetworkManager.Singleton != null && !NetworkManager.Singleton.IsListening && !DMSession.InRoom)
            {
                DMSession.HostSolo();
            }
        }
    }
}