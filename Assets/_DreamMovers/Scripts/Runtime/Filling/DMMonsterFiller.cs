using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The monsters of a dream and where they start.</summary>
    public sealed class DMMonsterFiller
    {
        readonly DMDreamGround ground;
        /// <summary>Null when the dream was not picked on the quest board.</summary>
        readonly DMQuestData quest;
        readonly NetworkObject butlerPrefab;
        readonly NetworkObject bellHorsePrefab;

        public DMMonsterFiller(DMDreamGround ground, DMQuestData quest, NetworkObject butlerPrefab, NetworkObject bellHorsePrefab)
        {
            this.ground = ground;
            this.quest = quest;
            this.butlerPrefab = butlerPrefab;
            this.bellHorsePrefab = bellHorsePrefab;
        }

        /// <summary>Once the navmesh is ready: the bell horse on its post, the butler on its round.</summary>
        public void Spawn()
        {
            List<DMSpot> posts = ground.SpotsFor(DMSpotKind.Guard);
            bool horse = posts.Count > 0 && (quest == null || quest.bellHorse);
            if (horse)
            {
                Object.Instantiate(bellHorsePrefab, posts[0].Pose.position, posts[0].Pose.rotation).Spawn(true);
            }

            List<Vector3> round = ground.ButlerRound(DMGameState.Instance.Settings.butlerVisitsAttic);
            bool butlerWalks = round.Count > 0 && (quest == null || quest.butler);
            if (butlerWalks)
            {
                NetworkObject butler = Object.Instantiate(butlerPrefab, round[0], Quaternion.identity);
                butler.GetComponent<DMButler>().SetPatrolPoints(round);
                butler.Spawn(true);
            }
            Debug.Log($"[DreamMovers] monsters of the dream: horse {(horse ? "yes" : "no")}, butler patrols {(butlerWalks ? round.Count : 0)} rooms");
        }
    }
}
