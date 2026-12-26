using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Whether this player is the only one still up while every friend is caught, and since when. Every machine sees it for
    /// itself. <see cref="DMDreamPrompts"/> says it.
    /// </summary>
    public class DMLastStanding
    {
        /// <summary>Checks: as if it were so, without friends in the room.</summary>
        public static bool Forced { get; set; }

        readonly List<ulong> players = new List<ulong>();
        float since;
        bool was;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Forced = false;

        /// <summary>Someone alone in the dream from the start is not the last one, only alone.</summary>
        public static bool IsLast(ulong me, IReadOnlyList<ulong> players, Func<ulong, bool> isCaught)
        {
            int friends = 0;
            foreach (ulong id in players)
            {
                bool caught = isCaught(id);
                if (id == me ? caught : !caught)
                {
                    return false;
                }
                friends += id == me ? 0 : 1;
            }
            return friends > 0;
        }

        /// <summary>Every frame of the round. How long it has been so (s), or null.</summary>
        public float? Update(DMGameState state)
        {
            bool now = state.RoundState == DMRoundState.Playing && DMDoll.Local != null && (Forced || IsLastIn(state));
            if (now && !was)
            {
                since = Time.time;
            }
            was = now;
            return now ? Time.time - since : (float?)null;
        }

        bool IsLastIn(DMGameState state)
        {
            players.Clear();
            for (int i = 0; i < state.Players.Count; i++)
            {
                players.Add(state.Players[i].ClientId);
            }
            return IsLast(NetworkManager.Singleton.LocalClientId, players, id => DMCottonBall.ForClient(id) != null);
        }
    }
}
