using UnityEngine;

namespace DreamMovers
{
    /// <summary>Who has the mouse: the menus while one is up, play otherwise.</summary>
    public static class DMMenuCursor
    {
        /// <summary>
        /// The mouse was playing when only the loading screen took it (into the dream, back to the waiting room): give
        /// it back after. Static, because that loading spans a scene change and the next scene's UI does the giving.
        /// </summary>
        static bool relockAfterLoading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            relockAfterLoading = false;
        }

        /// <summary>Every frame. "asking": a screen or pop-up the player has to answer, not only the loading screen.</summary>
        public static void Tick(bool blocking, bool loading, bool asking)
        {
            if (blocking && Cursor.lockState != CursorLockMode.None)
            {
                // Only the loading screen (a new map between rounds): play resumes on its own afterwards.
                relockAfterLoading = loading && !asking;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (Cursor.lockState != CursorLockMode.Locked && Cursor.visible == DMLastInput.IsPad)
            {
                // Playing with a gamepad nobody moves the pointer: out of the picture until the mouse is.
                Cursor.visible = !DMLastInput.IsPad;
            }
            if (asking)
            {
                relockAfterLoading = false;
            }
            else if (relockAfterLoading && !blocking && GiveToPlay())
            {
                relockAfterLoading = false;
            }
        }

        /// <summary>False when there is no doll to play yet or the window is not in front.</summary>
        public static bool GiveToPlay() => DMDoll.Local != null && Lock();

        /// <summary>For flying the camera (<see cref="DMPhotoView"/>), with or without a doll.</summary>
        public static bool GiveToCamera() => Lock();

        static bool Lock()
        {
            if (!Application.isFocused)
            {
                return false;
            }
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            return true;
        }
    }
}
