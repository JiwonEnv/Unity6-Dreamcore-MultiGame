using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>A local visual for one replicated stain.</summary>
    public interface IDMStainView : IDisposable
    {
        /// <param name="strength">How clearly it is seen, 0..1.</param>
        /// <param name="scale">Of its size; 0 hides it.</param>
        void Refresh(DMStainState state, Color color, float strength, float scale);
    }
}
