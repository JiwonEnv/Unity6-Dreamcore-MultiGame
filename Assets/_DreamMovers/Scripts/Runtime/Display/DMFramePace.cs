using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// How many frames are drawn: the player's limit and vertical sync, and few of them while another window is in front, so
    /// the computer stays cool. The game itself goes on as fast as always (friends notice nothing).
    /// </summary>
    public static class DMFramePace
    {
        public static void Apply(DMSettings settings, bool focused)
        {
            // Batch runs keep the pace they were launched with.
            if (Application.isBatchMode)
            {
                return;
            }
            (int vSync, int frames) = Wanted(settings, focused || DMArgs.IsAutomated);
            QualitySettings.vSyncCount = vSync;
            Application.targetFrameRate = frames;
        }

        /// <summary>For Unity: its vertical sync count, and its frame rate (-1 = no limit; ignored while the sync is on).</summary>
        public static (int VSync, int Frames) Wanted(DMSettings settings, bool focused)
        {
            int limit = settings.frameLimit > 0 ? settings.frameLimit : -1;
            if (focused || !settings.slowInBackground)
            {
                return (settings.vSync ? 1 : 0, limit);
            }
            int away = DMScreenSettings.Current.framesInBackground;
            return (0, limit > 0 ? Mathf.Min(limit, away) : away);
        }
    }
}
