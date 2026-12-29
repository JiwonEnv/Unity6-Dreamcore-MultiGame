using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// What the keyboard and the gamepad do to the screens outside play: opening the pause screen, going back one step,
    /// turning tabs. The keys themselves are in <see cref="DMMenuKeys"/>, choosing within a screen in <see cref="DMMenuFocus"/>.
    /// </summary>
    public class DMOutGameKeys
    {
        readonly DMOutGameUI ui;
        readonly DMMenuFocus focus;
        /// <summary>The frame a drop-down list was last seen open: the key that closes it is not for the screen.</summary>
        int listWasOpen = -10;
        /// <summary>The last frame the main menu was not on top: the Enter that closed something is not for the menu.</summary>
        int menuWasCovered = -10;

        public DMOutGameKeys(DMOutGameUI ui, DMMenuFocus focus)
        {
            this.ui = ui;
            this.focus = focus;
        }

        /// <summary>Every frame, after the screens.</summary>
        public void Tick()
        {
            focus.SetTop(ui.TopLayer, ui.PopupFirstChoice);
            if (!ui.Blocking)
            {
                focus.LetGo();
            }
            if (ui.Current == DMOutGameScreen.Title && !ui.PopupOpen)
            {
                // Only what presses a button; once it has the focus it takes these itself.
                if (DMMenuKeys.Confirm && focus.IsNothingFocused)
                {
                    ui.TitleLines?.Press();
                }
                return;
            }
            if (ui.Current != DMOutGameScreen.Menu || ui.PopupOpen)
            {
                menuWasCovered = Time.frameCount;
            }
            else if (DMMenuKeys.Enter && Time.frameCount - menuWasCovered > 1 && focus.IsNothingFocused)
            {
                // The marked line looks chosen, so Enter has to press it.
                ui.MenuLines?.Press();
                return;
            }
            // The people in the room are on the pause screen; a key of their own is there for who sets one.
            if (DMControls.People.WasPressedThisFrame() && !ui.PopupOpen)
            {
                if (ui.Current == DMOutGameScreen.None && DMSession.IsListening && !ui.LoadingVisible && !DMStationScreens.IsAnyOpen)
                {
                    ui.OpenPause();
                    return;
                }
                if (ui.Current == DMOutGameScreen.Pause)
                {
                    ui.Resume();
                    return;
                }
            }
            if (focus.IsListOpen)
            {
                listWasOpen = Time.frameCount;
                return;
            }
            if (!ui.PopupOpen && DMMenuKeys.TabStep != 0)
            {
                if (ui.Current == DMOutGameScreen.Settings)
                {
                    ui.SettingsView?.StepTab(DMMenuKeys.TabStep);
                }
                else if (ui.Current == DMOutGameScreen.None && DMStationScreens.IsAnyOpen)
                {
                    DMStationScreens.Instance.StepTab(DMMenuKeys.TabStep);
                }
            }
            bool nothingOpen = ui.Current == DMOutGameScreen.None && !ui.PopupOpen && !DMStationScreens.IsAnyOpen;
            if (!(nothingOpen ? DMMenuKeys.Pause : DMMenuKeys.Back) || (ui.SettingsView != null && ui.SettingsView.EatsEscape) || Time.frameCount - listWasOpen <= 1)
            {
                return;
            }
            if (ui.PopupOpen)
            {
                ui.ClosePopup(false);
                return;
            }
            switch (ui.Current)
            {
                case DMOutGameScreen.Settings:
                    ui.CloseSettings();
                    break;
                case DMOutGameScreen.CreateRoom:
                case DMOutGameScreen.JoinRoom:
                    ui.Show(DMOutGameScreen.Menu);
                    break;
                case DMOutGameScreen.Workshops:
                    ui.CloseWorkshops();
                    break;
                case DMOutGameScreen.Pause:
                    ui.Resume();
                    break;
                case DMOutGameScreen.Photo:
                    ui.OpenPause();
                    break;
                case DMOutGameScreen.Outfit:
                    ui.CloseOutfit();
                    break;
                case DMOutGameScreen.None when DMStationScreens.IsAnyOpen:
                    DMStationScreens.Instance.Close();
                    break;
                case DMOutGameScreen.None:
                    if (DMSession.IsListening && !ui.LoadingVisible)
                    {
                        ui.OpenPause();
                    }
                    break;
            }
        }
    }
}
