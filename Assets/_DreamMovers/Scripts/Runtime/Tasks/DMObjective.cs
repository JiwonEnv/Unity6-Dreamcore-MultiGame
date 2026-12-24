using System;
using System.Collections.Generic;
using ProcLevelGen;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// One kind of task as a dream's settings: how likely it is drawn and how much it may ask for. Drawing turns it into
    /// <see cref="DMDreamTask"/> lines; measuring turns a line and the round's state into progress. It keeps no state of
    /// its own, so drawing or measuring again always gives the same answer.
    /// </summary>
    [Serializable]
    public abstract class DMObjective
    {
        [Tooltip("뽑힐 비중. 다른 종류보다 클수록 자주 나온다. 0 = 이 꿈에는 나오지 않는다.")]
        [SerializeField, Range(0, 10)] int weight;
        [Tooltip("켜면 비중과 상관없이 항상 나온다 (비중이 0이면 그래도 나오지 않는다).")]
        [SerializeField] bool always;

        protected DMObjective(int weight) { this.weight = weight; }

        public int Weight => weight;
        public bool Always => always;
        public abstract DMObjectiveKind Kind { get; }

        /// <summary>It can be done in the game. A kind that is still only a place in the settings is never drawn.</summary>
        public virtual bool IsMade => true;

        /// <summary>It may turn up in a dream with these antiques.</summary>
        public virtual bool CanBeDrawn(DMValuableSet antiques) => IsMade && weight > 0;

        /// <summary>Adds this kind's lines. Uses only the stream, so the same seed gives the same lines on every machine.</summary>
        public abstract void Draw(PLGRandomStream random, DMValuableSet antiques, List<DMDreamTask> lines);

        /// <summary>False when nobody could do this line any more (it is left out then).</summary>
        public virtual bool Measure(DMDreamTask line, in DMObjectiveContext context, out DMObjectiveProgress progress)
        {
            progress = default;
            return false;
        }

        /// <summary>For the quest board, all of this kind's lines in one.</summary>
        public abstract string Describe(IEnumerable<DMDreamTask> lines, int players);
    }
}
