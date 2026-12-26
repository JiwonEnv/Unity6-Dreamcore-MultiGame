using UnityEngine;

namespace DreamMovers
{
    /// <summary>One mark for what a player points at: what it is, who points and how far. It fades at the end.</summary>
    public class DMPointMark : DMSpotMark
    {
        DMPointed shown;

        /// <param name="who">Who points; empty for this player.</param>
        public void Show(DMPointed pointed, string who, DMPointSettings settings, Camera view)
        {
            Show(pointed.Name, who, pointed.Position, view);
            if (pointed != shown)
            {
                shown = pointed;
                EnableInClassList("point--danger", pointed.IsDanger);
                DMMotion.Pop(this);
            }
            style.opacity = Mathf.Clamp01((settings.seconds - (Time.time - pointed.StartedAt)) / settings.fade);
        }
    }
}
