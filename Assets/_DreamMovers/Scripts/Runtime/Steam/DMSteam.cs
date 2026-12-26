using System;
using Steamworks;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Owns the Steam connection for the whole run: starts it once when the game starts, pumps its callbacks every frame
    /// and closes it when the game quits. Rooms come and go (and their network transport with them) without touching it,
    /// so lobbies and invites keep working in the menu after leaving a room.
    /// Without a running Steam client the game still starts; only the Steam features are missing (<see cref="LastError"/>).
    /// Batch runs (tests, the two-process check) skip Steam unless -dmsteam asks for it.
    /// </summary>
    public static class DMSteam
    {
        /// <summary>Valve's shared test app ("Spacewar"). Replace with the game's own App ID once it is registered on Steamworks.</summary>
        public const uint AppId = 480;

        static Pump pump;

        /// <summary>Steam is running, signed in, and this game is connected to it.</summary>
        public static bool IsReady => SteamClient.IsValid;

        /// <summary>Why Steam could not start (empty when it did, or was not asked to).</summary>
        public static string LastError { get; private set; } = string.Empty;

        public static ulong MySteamId => IsReady ? SteamClient.SteamId.Value : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void StartWithGame()
        {
            if (Application.isBatchMode && !DMArgs.Has("dmsteam"))
            {
                return;
            }
            TryStart();
        }

        /// <summary>Connect to Steam if not connected yet. False (with <see cref="LastError"/>) when Steam is not available.</summary>
        public static bool TryStart()
        {
            if (!IsReady)
            {
                try
                {
                    SteamClient.Init(AppId, false);
                }
                catch (Exception e)
                {
                    LastError = DMText.Of("Steam이 실행 중이 아니거나 로그인되어 있지 않습니다");
                    Debug.LogWarning($"[DreamMovers] Steam did not start: {e.Message}");
                    return false;
                }
                // Starts the relay setup now so the first room does not wait for it.
                SteamNetworkingUtils.InitRelayNetworkAccess();
                Debug.Log($"[DreamMovers] Steam started: app {AppId}, user {SteamClient.Name} ({SteamClient.SteamId.Value})");
            }
            LastError = string.Empty;
            if (pump == null)
            {
                pump = new GameObject("DM Steam").AddComponent<Pump>();
                UnityEngine.Object.DontDestroyOnLoad(pump.gameObject);
            }
            DMSteamLobby.HookSteam();
            return true;
        }

        /// <summary>Runs Steam's callbacks on the main thread and closes Steam when the game (or play mode) ends.</summary>
        class Pump : MonoBehaviour
        {
            void Update()
            {
                if (SteamClient.IsValid)
                {
                    SteamClient.RunCallbacks();
                    DMSteamTransport.CloseOldSockets(false);
                    DMSteamPresence.Tick(Time.unscaledTime);
                }
            }

            void OnApplicationQuit()
            {
                if (SteamClient.IsValid)
                {
                    DMSteamTransport.CloseOldSockets(true);
                    SteamClient.Shutdown();
                }
                pump = null;
            }
        }
    }
}
