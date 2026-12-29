using UnityEngine;

namespace DreamMovers
{
    /// <summary>A tool that works with one end of it (a mop's head), for the parts beside it.</summary>
    public interface IDMWorkingEnd
    {
        Vector3 WorkingEnd { get; }
    }
}
