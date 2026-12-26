using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Every screen outside play: title, main menu, room create and join, settings, credits, the pause menu, the
    /// loading screen and pop-ups. One per scene (the menu scene and the game scene each have one); what to show
    /// follows <see cref="DMSession"/>. The look is in the UI_*.uxml and UI_OutGame.uss files; this only finds
    /// elements by name, so the layout can change in UI Builder as long as the names stay. This class decides which
    /// screen is up and what the keys do; the parts of a screen and what the pop-ups say are in the Menu folder.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DMOutGameUI : MonoBehaviour
    {
        static bool titleShown;
        static bool commandLineUsed;

        [Header("Screens (Art/UI/OutGame)")]
        [SerializeField] VisualTreeAsset titleScreen;
        [SerializeField] VisualTreeAsset mainMenuScreen;
        [SerializeField] VisualTreeAsset createRoomScreen;
        [SerializeField] VisualTreeAsset joinRoomScreen;
        [SerializeField] VisualTreeAsset settingsScreen;
        [SerializeField] VisualTreeAsset creditsScreen;
        [SerializeField] VisualTreeAsset pauseScreen;
        [SerializeField] VisualTreeAsset photoScreen;
        [SerializeField] VisualTreeAsset outfitScreen;
        [SerializeField] VisualTreeAsset loadingScreen;
        [SerializeField] VisualTreeAsset popupScreen;

        readonly Dictionary<DMOutGameScreen, VisualElement> screens = new Dictionary<DMOutGameScreen, VisualElement>();
        readonly DMPopup popup = new DMPopup();
        readonly DMMenuFocus focus = new DMMenuFocus();
        /// <summary>The frame a drop-down list was last seen open: the key that closes it is not for the screen.</summary>
        int listWasOpen = -10;
        readonly DMLoadingView loading = new DMLoadingView();
        DMRoomForms forms;
        DMPauseView pause;
        DMPhotoView photo;
        DMOutfitView outfitView;
        DMSettingsScreen settingsView;
        DMOutGameScreen current = DMOutGameScreen.None;
        DMOutGameScreen settingsReturn = DMOutGameScreen.Menu;
        bool built;

        public static DMOutGameUI Instance { get; private set; }

        /// <summary>A screen, pop-up or the loading screen is up: the doll should not take the mouse.</summary>
        public static bool BlocksGameInput => Instance != null && Instance.Blocking;

        /// <summary>Letters go into a name right now, so no key means anything else (push to talk).</summary>
        public static bool IsTyping => Instance != null && Instance.current == DMOutGameScreen.Outfit && Instance.outfitView != null && Instance.outfitView.IsTyping;

        /// <summary>The loading screen covers everything (the HUD stays hidden).</summary>
        public static bool CoversScreen => Instance != null && Instance.LoadingVisible;

        public DMOutGameScreen Current => current;
        public bool PopupOpen => popup.IsOpen;
        public bool LoadingVisible => loading.Visible;
        public string PopupText => popup.Text;
        /// <summary>The workshop's own screens count, too: they need the mouse as much.</summary>
        public bool Blocking => current != DMOutGameScreen.None || PopupOpen || LoadingVisible || DMStationScreens.IsAnyOpen;
        public DMSettingsScreen SettingsView => settingsView;
        public DMOutfitView OutfitView => outfitView;
        public DMPhotoView PhotoView => photo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            titleShown = false;
            commandLineUsed = false;
            Instance = null;
        }

        void Awake()
        {
            Instance = this;
            DMSteamLobby.JoinRequestedWhileInRoom += AskLeaveForFriend;
            DMLastInput.PadLost += OnPadLost;
        }

        void OnDestroy()
        {
            DMSteamLobby.JoinRequestedWhileInRoom -= AskLeaveForFriend;
            DMLastInput.PadLost -= OnPadLost;
            settingsView?.Dispose();
            focus.StopListening();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Start()
        {
            Build();
            if (DMSession.Pending != DMSessionRole.None)
            {
                // The menu asked for a room and this is the game scene.
                DMSession.StartPending();
            }
            else if (!commandLineUsed && !DMSession.IsListening)
            {
                commandLineUsed = true;
                if (DMSession.AskFromCommandLine())
                {
                    titleShown = true;
                    DMSession.EnterAskedRoom();
                }
            }

            if (DMSession.InRoom)
            {
                Show(DMOutGameScreen.None);
            }
            else
            {
                Show(titleShown ? DMOutGameScreen.Menu : DMOutGameScreen.Title);
            }
            if (!DMSession.InRoom)
            {
                DMRoomQuestions.TellMenuMessage(popup);
            }
        }

        // ---- Building ----

        void Build()
        {
            if (built)
            {
                return;
            }
            built = true;
            var document = GetComponent<UIDocument>();
            VisualElement root = document.rootVisualElement;
            DMUISounds.Attach(root);
            VisualElement title = Add(root, DMOutGameScreen.Title, titleScreen);
            VisualElement menu = Add(root, DMOutGameScreen.Menu, mainMenuScreen);
            VisualElement create = Add(root, DMOutGameScreen.CreateRoom, createRoomScreen);
            VisualElement join = Add(root, DMOutGameScreen.JoinRoom, joinRoomScreen);
            VisualElement credits = Add(root, DMOutGameScreen.Credits, creditsScreen);
            VisualElement paused = Add(root, DMOutGameScreen.Pause, pauseScreen);
            VisualElement pictures = Add(root, DMOutGameScreen.Photo, photoScreen);
            VisualElement settings = Add(root, DMOutGameScreen.Settings, settingsScreen);
            VisualElement outfit = Add(root, DMOutGameScreen.Outfit, outfitScreen);
            loading.Bind(DMScreenKit.Holder(root, loadingScreen, "loading"));
            popup.Bind(DMScreenKit.Holder(root, popupScreen, "popup"));
            foreach (VisualElement screen in screens.Values)
            {
                focus.Add(screen);
            }
            focus.Add(popup.Root);
            focus.Listen(root);

            // Now that every screen is in.
            DMScreenScale.Attach(document);

            string version = $"v{Application.version}";
            DMScreenKit.SetText(title, "version", version);
            DMScreenKit.SetText(menu, "version", version);

            // Main menu
            forms = new DMRoomForms(menu, create);
            DMScreenKit.OnClick(menu, "solo", PlaySolo);
            DMScreenKit.OnClick(menu, "create-room", OpenCreateRoom);
            DMScreenKit.OnClick(menu, "join-room", () => Show(DMOutGameScreen.JoinRoom));
            DMScreenKit.OnClick(menu, "settings", () => OpenSettings(DMOutGameScreen.Menu));
            DMScreenKit.OnClick(menu, "credits", () => Show(DMOutGameScreen.Credits));
            DMScreenKit.OnClick(menu, "quit", () => DMRoomQuestions.AskQuit(popup));

            // Create room
            DMScreenKit.OnClick(create, "back", () => Show(DMOutGameScreen.Menu));
            DMScreenKit.OnClick(create, "create", CreateRoom);

            // Join room
            DMScreenKit.OnClick(join, "back", () => Show(DMOutGameScreen.Menu));
            DMScreenKit.OnClick(join, "open-friends", OpenSteamFriends);

            DMScreenKit.OnClick(credits, "back", () => Show(DMOutGameScreen.Menu));

            // Pause
            pause = paused != null ? new DMPauseView(paused, AskKick) : null;
            DMScreenKit.OnClick(paused, "resume", Resume);
            DMScreenKit.OnClick(paused, "settings", () => OpenSettings(DMOutGameScreen.Pause));
            photo = pictures != null ? new DMPhotoView(pictures, this) : null;
            DMScreenKit.OnClick(paused, "take-photo", () => Show(DMOutGameScreen.Photo));
            DMScreenKit.OnClick(paused, "leave", () => DMRoomQuestions.AskLeave(popup));

            // Wardrobe (the dressing room's figure is the preview)
            if (outfit != null)
            {
                outfitView = new DMOutfitView(outfit, CloseOutfit);
            }

            // Settings
            if (settings != null)
            {
                settingsView = new DMSettingsScreen(settings);
                DMScreenKit.OnClick(settings, "close", CloseSettings);
            }
        }

        VisualElement Add(VisualElement root, DMOutGameScreen screen, VisualTreeAsset asset)
        {
            VisualElement holder = DMScreenKit.Holder(root, asset, screen.ToString());
            if (holder != null)
            {
                screens[screen] = holder;
                DMScreenKit.SetVisible(holder, false);
            }
            return holder;
        }

        // ---- Screens ----

        public void Show(DMOutGameScreen screen)
        {
            DMScreenKit.DropFocus(GetComponent<UIDocument>().rootVisualElement);
            bool opened = current != screen;
            current = screen;
            foreach (KeyValuePair<DMOutGameScreen, VisualElement> entry in screens)
            {
                if (entry.Key == screen)
                {
                    if (opened)
                    {
                        DMMotion.Enter(entry.Value);
                    }
                }
                else if (screen == DMOutGameScreen.None)
                {
                    DMMotion.Show(entry.Value, false);
                }
                else
                {
                    // Another one comes in its place: two moving over each other are hard to read.
                    DMMotion.Hide(entry.Value);
                }
            }
            photo?.SetOpen(screen == DMOutGameScreen.Photo);
            switch (screen)
            {
                case DMOutGameScreen.Title:
                    titleShown = true;
                    break;
                case DMOutGameScreen.Menu:
                    forms?.ShowNickname();
                    break;
                case DMOutGameScreen.Pause:
                    pause?.Open();
                    break;
                case DMOutGameScreen.Outfit:
                    outfitView?.Open();
                    break;
            }
        }

        public void ShowPopup(string title, string message, string okText, Action onOk, string cancelText = null, Action onCancel = null)
        {
            popup.Show(title, message, okText, onOk, cancelText, onCancel);
        }

        public void ClosePopup(bool ok)
        {
            popup.Close(ok);
        }

        /// <summary>Play alone: no Steam needed, nobody can join.</summary>
        public void PlaySolo()
        {
            forms.SaveNickname();
            Show(DMOutGameScreen.None);
            DMSession.HostSolo();
        }

        void OpenCreateRoom()
        {
            if (DMRoomQuestions.NeedSteam(popup))
            {
                Show(DMOutGameScreen.CreateRoom);
            }
        }

        /// <summary>Make a room for friends over Steam (its Steam lobby follows once the room is up).</summary>
        public void CreateRoom()
        {
            if (!DMRoomQuestions.NeedSteam(popup))
            {
                return;
            }
            forms.SaveNickname();
            Show(DMOutGameScreen.None);
            DMSession.HostWithFriends(forms.Players, forms.InviteOnly, forms.JoinDuringRound);
        }

        void OpenSteamFriends()
        {
            if (DMRoomQuestions.NeedSteam(popup))
            {
                DMSteamLobby.OpenFriends();
            }
        }

        /// <summary>The gamepad ran out of battery: the doll must not go on by itself while its player looks for the cable.</summary>
        void OnPadLost()
        {
            if (current == DMOutGameScreen.None && DMSession.InRoom && !Blocking)
            {
                OpenPause();
            }
        }

        void AskLeaveForFriend() => DMRoomQuestions.AskLeaveForFriend(popup);

        void OpenSettings(DMOutGameScreen returnTo)
        {
            settingsReturn = returnTo;
            settingsView?.Open();
            Show(DMOutGameScreen.Settings);
        }

        public void CloseSettings()
        {
            settingsView?.Close();
            Show(DMSession.InRoom ? (settingsReturn == DMOutGameScreen.Pause ? DMOutGameScreen.Pause : DMOutGameScreen.None) : DMOutGameScreen.Menu);
        }

        public void OpenPause()
        {
            Show(DMOutGameScreen.Pause);
        }

        public void Resume()
        {
            Show(DMOutGameScreen.None);
            DMMenuCursor.GiveToPlay();
        }

        public void AskKick(ulong clientId, string name) => DMRoomQuestions.AskKick(popup, clientId, name);

        /// <summary>The player pressed the interact key at the waiting room's wardrobe.</summary>
        public void OpenOutfit()
        {
            if (outfitView != null && current == DMOutGameScreen.None && !PopupOpen && !LoadingVisible && DMMyLook.CanChange)
            {
                // Into the dressing room (DMDressingRoom): the doll itself stays at the wardrobe, facing it.
                Show(DMOutGameScreen.Outfit);
            }
        }

        /// <summary>
        /// Done at the wardrobe: back out of the dressing room, still facing the wardrobe, and play goes on (the clothes
        /// are saved as they are picked).
        /// </summary>
        public void CloseOutfit()
        {
            if (current != DMOutGameScreen.Outfit)
            {
                return;
            }
            outfitView.Close();
            Resume();
        }

        // ---- Every frame ----

        void Update()
        {
            DMSession.Tick();
            DMSteamLobby.TickPendingJoin();
            bool inRoom = DMSession.InRoom;
            if (!inRoom && !PopupOpen && !DMSession.IsLoadingScene)
            {
                // Said while the menu was already up (a Steam join that failed); leaving a room shows it in Start.
                DMRoomQuestions.TellMenuMessage(popup);
            }
            if (!PopupOpen && !LoadingVisible)
            {
                DMRoomQuestions.TellAboutFiles(popup);
            }

            // Menus close once a room is asked for; the pause menu only exists in a room.
            if (inRoom && current != DMOutGameScreen.None && current != DMOutGameScreen.Pause && current != DMOutGameScreen.Settings
                && current != DMOutGameScreen.Outfit && current != DMOutGameScreen.Photo)
            {
                Show(DMOutGameScreen.None);
            }
            else if (!inRoom && (current == DMOutGameScreen.None || current == DMOutGameScreen.Pause || current == DMOutGameScreen.Photo))
            {
                Show(titleShown ? DMOutGameScreen.Menu : DMOutGameScreen.Title);
            }

            if (DMSession.IsListening && DMLevelSync.Failed)
            {
                DMSession.Leave(DMConnectionMessages.MapFailed);
            }
            loading.Tick();
            UpdateOutfit(inRoom);
            UpdatePhoto();
            if (current == DMOutGameScreen.Pause)
            {
                pause?.Tick();
            }
            else
            {
                pause?.SaveChanges();
            }
            HandleKeys();

            DMMenuCursor.Tick(Blocking && current != DMOutGameScreen.Photo, LoadingVisible, current != DMOutGameScreen.None || PopupOpen);
        }

        void UpdateOutfit(bool inRoom)
        {
            // Closes by itself when the wardrobe is no longer usable (the dream starts, the room ends).
            if (current == DMOutGameScreen.Outfit && (!inRoom || !DMMyLook.CanChange || LoadingVisible || outfitView.Tick(!PopupOpen)))
            {
                CloseOutfit();
            }
        }

        void UpdatePhoto()
        {
            if (current != DMOutGameScreen.Photo)
            {
                return;
            }
            if (LoadingVisible)
            {
                // The round goes on without waiting for a picture.
                Show(DMOutGameScreen.None);
                return;
            }
            photo.Tick();
        }

        void HandleKeys()
        {
            // The wardrobe has keys of its own.
            VisualElement top = PopupOpen ? popup.Root : current == DMOutGameScreen.Outfit ? outfitView.FocusRoot
                : screens.TryGetValue(current, out VisualElement shown) ? shown : DMStationScreens.TopRoot;
            focus.SetTop(LoadingVisible ? null : top, PopupOpen ? popup.FirstChoice : null);
            if (!Blocking)
            {
                focus.LetGo();
            }
            if (current == DMOutGameScreen.Title && !PopupOpen)
            {
                if (DMMenuKeys.Any)
                {
                    Show(DMOutGameScreen.Menu);
                }
                return;
            }
            // The people in the room are on the pause screen; a key of their own is there for who sets one.
            if (DMControls.People.WasPressedThisFrame() && !PopupOpen)
            {
                if (current == DMOutGameScreen.None && DMSession.IsListening && !LoadingVisible && !DMStationScreens.IsAnyOpen)
                {
                    OpenPause();
                    return;
                }
                if (current == DMOutGameScreen.Pause)
                {
                    Resume();
                    return;
                }
            }
            if (focus.IsListOpen)
            {
                listWasOpen = Time.frameCount;
                return;
            }
            if (!PopupOpen && DMMenuKeys.TabStep != 0)
            {
                if (current == DMOutGameScreen.Settings)
                {
                    settingsView?.StepTab(DMMenuKeys.TabStep);
                }
                else if (current == DMOutGameScreen.None && DMStationScreens.IsAnyOpen)
                {
                    DMStationScreens.Instance.StepTab(DMMenuKeys.TabStep);
                }
            }
            bool nothingOpen = current == DMOutGameScreen.None && !PopupOpen && !DMStationScreens.IsAnyOpen;
            if (!(nothingOpen ? DMMenuKeys.Pause : DMMenuKeys.Back) || (settingsView != null && settingsView.EatsEscape) || Time.frameCount - listWasOpen <= 1)
            {
                return;
            }
            if (PopupOpen)
            {
                ClosePopup(false);
                return;
            }
            switch (current)
            {
                case DMOutGameScreen.Settings:
                    CloseSettings();
                    break;
                case DMOutGameScreen.CreateRoom:
                case DMOutGameScreen.JoinRoom:
                case DMOutGameScreen.Credits:
                    Show(DMOutGameScreen.Menu);
                    break;
                case DMOutGameScreen.Pause:
                    Resume();
                    break;
                case DMOutGameScreen.Photo:
                    OpenPause();
                    break;
                case DMOutGameScreen.Outfit:
                    CloseOutfit();
                    break;
                case DMOutGameScreen.None when DMStationScreens.IsAnyOpen:
                    DMStationScreens.Instance.Close();
                    break;
                case DMOutGameScreen.None:
                    if (DMSession.IsListening && !LoadingVisible)
                    {
                        OpenPause();
                    }
                    break;
            }
        }
    }
}
