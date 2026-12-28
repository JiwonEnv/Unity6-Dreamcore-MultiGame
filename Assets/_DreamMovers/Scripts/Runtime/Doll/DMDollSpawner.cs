using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Server: puts the players' dolls into the dream, turns a caught one into a cotton ball and brings it back.</summary>
    public class DMDollSpawner
    {
        readonly NetworkObject dollPrefab;
        readonly NetworkObject cottonBallPrefab;
        readonly Transform[] starts;

        public DMDollSpawner(NetworkObject dollPrefab, NetworkObject cottonBallPrefab, Transform[] starts)
        {
            this.dollPrefab = dollPrefab;
            this.cottonBallPrefab = cottonBallPrefab;
            this.starts = starts ?? new Transform[0];
        }

        static NetworkManager Net => NetworkManager.Singleton;

        /// <summary>Every connected player without a doll or a cotton ball gets a doll at a start.</summary>
        public void SpawnMissing()
        {
            int index = 0;
            foreach (ulong clientId in Net.ConnectedClientsIds)
            {
                if (DMCottonBall.ForClient(clientId) == null)
                {
                    SpawnAtStart(clientId, index);
                }
                ++index;
            }
        }

        /// <summary>Does nothing for a player who has a doll already.</summary>
        public void SpawnAtStart(ulong clientId, int index)
        {
            if (starts.Length == 0)
            {
                Spawn(clientId, Vector3.up, Quaternion.identity);
                return;
            }
            Transform start = starts[Mathf.Abs(index) % starts.Length];
            Spawn(clientId, start.position, start.rotation);
        }

        public void SpawnCottonBall(ulong clientId, Vector3 position, float yaw, DMCaughtCause cause)
        {
            NetworkObject ball = Object.Instantiate(cottonBallPrefab, position, Quaternion.Euler(0f, yaw, 0f));
            ball.GetComponent<DMCottonBall>().SetDownedPlayer(clientId, yaw, cause);
            ball.Spawn(true);
        }

        /// <summary>A fresh doll here (feet). False when the player is gone or already up.</summary>
        public bool Revive(ulong clientId, Vector3 location)
        {
            if (!Net.ConnectedClientsIds.Contains(clientId) || DMDoll.ForClient(clientId) != null)
            {
                return false;
            }
            Spawn(clientId, location, Quaternion.identity);
            DMSounds.PlayForEveryone(DMSoundCue.Revived, location);
            DMRoundEffects.Moment(DMMoment.Revived, location + Vector3.up * 0.6f, Vector3.one * 0.6f);
            return true;
        }

        void Spawn(ulong clientId, Vector3 position, Quaternion rotation)
        {
            if (DMDoll.ForClient(clientId) == null)
            {
                Object.Instantiate(dollPrefab, position, rotation).SpawnAsPlayerObject(clientId, true);
            }
        }
    }
}
