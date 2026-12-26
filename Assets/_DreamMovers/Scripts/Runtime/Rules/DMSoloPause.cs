using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Playing alone, the pause menu (or another window in front) really stops the game: physics and
    /// monsters in a dream, the merchant's visit in the workshop. With friends in the room nothing stops. On the game state's object.
    /// </summary>
    [RequireComponent(typeof(DMGameState))]
    public class DMSoloPause : MonoBehaviour
    {
        bool paused;
        bool lostFocus;

        /// <summary>Pausing stops time right now (alone, in a running round or in the workshop).</summary>
        public static bool StopsTime => DMSession.IsSolo && !DMSession.IsClosing && DMGameState.Instance != null
            && (DMGameState.Instance.RoundState == DMRoundState.Playing || DMRoomFlow.InWorkshop);

        // The event, not Application.isFocused: a batch run or an automated check never has focus and must not stand still.
        void OnApplicationFocus(bool focused) => lostFocus = !focused && !Application.isBatchMode && !DMArgs.IsAutomated;

        void Update()
        {
            DMOutGameUI ui = DMOutGameUI.Instance;
            bool menu = ui != null && (ui.Current == DMOutGameScreen.Pause || ui.Current == DMOutGameScreen.Settings || ui.Current == DMOutGameScreen.Photo || ui.PopupOpen);
            Set(StopsTime && (menu || lostFocus));
        }

        void OnDisable() => Set(false);

        void Set(bool value)
        {
            if (paused == value)
            {
                return;
            }
            paused = value;
            Time.timeScale = value ? 0f : 1f;
        }
    }
}
