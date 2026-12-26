using System;
using System.Collections;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Takes a room's network down. A host tells its players first and waits for them to go; anyone else is done at once.
    /// Asked for by <see cref="DMSession.Leave(string)"/>, which then goes back to the menu.
    /// </summary>
    public static class DMRoomClosing
    {
        /// <summary>Longest a closing host waits for its players to receive "the room was closed".</summary>
        const float CloseRoomTimeoutSeconds = 6f;
        static Runner runner;

        /// <summary>The host is telling its players the room is closing.</summary>
        public static bool IsRunning { get; private set; }

        /// <summary>Static state survives entering play mode again when domain reload is off.</summary>
        internal static void Reset()
        {
            IsRunning = false;
            runner = null;
        }

        /// <param name="done">Called when the network is gone (at once unless there are players to tell).</param>
        internal static void Close(NetworkManager net, Action done)
        {
            ulong[] players = net.IsListening && net.IsServer
                ? net.ConnectedClientsIds.Where(id => id != NetworkManager.ServerClientId).ToArray()
                : Array.Empty<ulong>();
            if (players.Length == 0)
            {
                if (net.IsListening)
                {
                    net.Shutdown();
                }
                // A fresh one comes with the game scene next time.
                UnityEngine.Object.Destroy(net.gameObject);
                done();
                return;
            }
            // Tell everyone first, then let Netcode's own shutdown wait for them to go before the network is removed.
            foreach (ulong clientId in players)
            {
                net.DisconnectClient(clientId, DMConnectionMessages.HostClosedRoom);
            }
            net.Shutdown();
            IsRunning = true;
            if (runner == null)
            {
                runner = new GameObject("DM Room Closing").AddComponent<Runner>();
                UnityEngine.Object.DontDestroyOnLoad(runner.gameObject);
            }
            runner.StartCoroutine(Finish(net, done));
        }

        static IEnumerator Finish(NetworkManager net, Action done)
        {
            float until = Time.realtimeSinceStartup + CloseRoomTimeoutSeconds;
            while (net != null && net.ShutdownInProgress && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }
            if (net != null)
            {
                UnityEngine.Object.Destroy(net.gameObject);
            }
            IsRunning = false;
            done();
        }

        /// <summary>
        /// A scene that was still loading when the room ended cannot be called off: it comes up before the menu does, and
        /// the network it brings outlives it. Left there, the next room would open in the menu.
        /// </summary>
        internal static void RemoveLateNetwork()
        {
            foreach (NetworkManager late in UnityEngine.Object.FindObjectsByType<NetworkManager>(FindObjectsSortMode.None))
            {
                if (!late.IsListening)
                {
                    UnityEngine.Object.Destroy(late.gameObject);
                }
            }
        }

        /// <summary>Runs the closing wait; lives across scenes, does nothing else.</summary>
        class Runner : MonoBehaviour
        {
        }
    }
}
