using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Kinds of dream tasks (GDD 2.5: carrying, purifying, cleaning, exterminating, weighted per dream).
    /// Only carrying exists so far; a new kind adds a value here, a <see cref="DMObjective"/> class and a field in
    /// <see cref="DMObjectiveSet"/>. Synced as a byte, so append new kinds at the end.
    /// </summary>
    public enum DMObjectiveKind : byte
    {
        Carry
    }

    /// <summary>What the server knows about the round when it measures the objectives.</summary>
    public readonly struct DMObjectiveContext
    {
        /// <summary>Players in the dream (at least 1).</summary>
        public readonly int Players;
        /// <summary>Value of everything on the map when the round was set up.</summary>
        public readonly int MapValue;
        /// <summary>Value banked in the extraction zone so far.</summary>
        public readonly int CollectedValue;

        public DMObjectiveContext(int players, int mapValue, int collectedValue)
        {
            Players = Mathf.Max(1, players);
            MapValue = mapValue;
            CollectedValue = collectedValue;
        }
    }

    /// <summary>
    /// One task of a dream, server only. It holds the dream's settings for the task and turns the round's state into
    /// progress; <see cref="DMGameMode"/> measures every active task and syncs the result through <see cref="DMGameState"/>.
    /// It keeps no state of its own between measurements, so measuring again always gives the current answer.
    /// </summary>
    [Serializable]
    public abstract class DMObjective
    {
        [Tooltip("Off: this dream does not have this task.")]
        [SerializeField] bool active = true;

        public bool Active => active;
        public abstract DMObjectiveKind Kind { get; }
        public abstract DMObjectiveProgress Measure(in DMObjectiveContext context);
    }

    /// <summary>Carry antiques to the extraction zone until the banked value reaches a share of the map's value.</summary>
    [Serializable]
    public class DMCarryObjective : DMObjective
    {
        [Tooltip("Target = map value x (Base + Per Player x players): 30% solo, 60% for four.")]
        [SerializeField, Range(0f, 1f)] float baseTargetShare = 0.2f;
        [SerializeField, Range(0f, 1f)] float targetSharePerPlayer = 0.1f;

        public override DMObjectiveKind Kind => DMObjectiveKind.Carry;

        public override DMObjectiveProgress Measure(in DMObjectiveContext context)
        {
            float share = Mathf.Min(1f, baseTargetShare + targetSharePerPlayer * context.Players);
            return new DMObjectiveProgress
            {
                Kind = Kind,
                Current = context.CollectedValue,
                // A map with nothing on it has no target (0), and a task without a target is never complete.
                Target = Mathf.RoundToInt(context.MapValue * share)
            };
        }
    }
}
