using UnityEngine;

namespace DreamMovers
{
    /// <summary>Something to achieve that gives a cosmetic. A new kind of challenge is a new class; nothing else changes.</summary>
    public abstract class DMChallenge : ScriptableObject
    {
        /// <summary>The line in the collection.</summary>
        public abstract string Description { get; }
        public abstract int Needed { get; }
        /// <summary>How far this player is, of <see cref="Needed"/>.</summary>
        public abstract int Progress(DMCollectionSave save);

        public bool IsMet(DMCollectionSave save) => Progress(save) >= Needed;
    }
}
