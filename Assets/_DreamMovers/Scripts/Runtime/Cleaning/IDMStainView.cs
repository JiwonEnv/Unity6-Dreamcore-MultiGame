using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>A local visual for one replicated stain.</summary>
    public interface IDMStainView : IDisposable
    {
        void Refresh(DMStainState state, Color color, float disappearingScale);
    }
}
