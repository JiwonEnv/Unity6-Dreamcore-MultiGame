using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Keeps this machine's generated map in step with the server. The server's <see cref="DMGameMode"/> builds the
    /// layout and publishes the seed in <see cref="DMGameState"/>; clients build the same seed here (every machine builds
    /// the graybox locally, only the seed goes over the network). Dolls wait for <see cref="Ready"/> before they fall.
    /// Sits next to the generator, which stays disabled in the scene until a network role is known.
    /// </summary>
    [RequireComponent(typeof(PLGGenerator))]
    public class DMLevelSync : MonoBehaviour
    {
        static DMLevelSync instance;

        PLGGenerator generator;
        int builtBuild = -1;
        bool serverReady;

        /// <summary>This machine has floors to stand on (a generated map built here, or a scene without a generator).</summary>
        public static bool Ready => instance == null || instance.IsReady;

        /// <summary>The map this machine stands in, or null when there is none (yet).</summary>
        public static PLGGenerator Map => instance != null && instance.generator.IsGenerated ? instance.generator : null;

        bool IsReady => serverReady || (builtBuild >= 0 && generator.IsGenerated);

        /// <summary>Client: this machine tried to build the server's seed and got no map (the build runs at once).</summary>
        public static bool Failed => instance != null && !instance.serverReady && instance.builtBuild >= 0 && !instance.generator.IsGenerated;

        void Awake()
        {
            instance = this;
            generator = GetComponent<PLGGenerator>();
        }

        void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        /// <summary>Server: its own generation finished (successful or not).</summary>
        public void MarkServerBuilt(bool built)
        {
            serverReady = built;
            PutThingsIn();
        }

        /// <summary>What every machine adds to its own map by itself.</summary>
        void PutThingsIn()
        {
            if (generator.IsGenerated)
            {
                DMRoundSettings round = DMGameState.Instance.Settings;
                DMCarousel.PutIn(generator, round.carousel);
                DMDarkRoom.PutIn(generator, round.darkRoom);
                DMClockRoom.PutIn(generator, round.clockRoom);
                DMWallWords.PutIn(generator, round.wallWords);
                DMMapFromLayout.PutIn(generator, round.map);
            }
        }

        void Update()
        {
            NetworkManager manager = NetworkManager.Singleton;
            if (manager == null || !manager.IsListening || manager.IsServer)
            {
                return;
            }
            generator.IsAuthority = false;
            DMGameState state = DMGameState.Instance;
            if (state == null || state.LevelSeed == 0 || state.LevelBuild == builtBuild)
            {
                return;
            }
            builtBuild = state.LevelBuild;
            generator.ApplyServerSeed(state.LevelSeed);
            PutThingsIn();
            if (DMConnectionWatch.Instance != null)
            {
                DMConnectionWatch.Instance.ReportMapBuilt(builtBuild);
            }
            Debug.Log($"[DreamMovers] client built seed {state.LevelSeed} (build {builtBuild}), layout hash {generator.LayoutHash:x8}");
        }
    }
}
