using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Every screen outside play: title, main menu, room create and join, settings (with the credits), the pause menu, the
    /// loading screen and pop-ups. One per scene (the menu scene and the game scene each have one); what to show
    /// follows <see cref="DMSession"/>. The look is in the UI_*.uxml and UI_OutGame.uss files; this only finds
    /// elements by name, so the layout can change in UI Builder as long as the names stay. This class decides which
    /// screen is up; what the keys do is in <see cref="DMOutGameKeys"/>, the parts of a screen and what the pop-ups say are in the Menu folder.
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
        [SerializeField] VisualTreeAsset pauseScreen;
        [SerializeField] VisualTreeAsset photoScreen;
        [SerializeField] VisualTreeAsset workshopsScreen;
        [SerializeField] VisualTreeAsset outfitScreen;
        [SerializeField] VisualTreeAsset loadingScreen;
        [SerializeField] VisualTreeAsset popupScreen;

        readonly Dictionary<DMOutGameScreen, VisualElement> screens = new Dictionary<DMOutGameScreen, VisualElement>();
        readonly DMPopup popup = new DMPopup();
        readonly DMMenuFocus focus = new DMMenuFocus();
        DMOutGameKeys keys;
        readonly DMLoadingView loading = new DMLoadingView();
        DMRoomForms forms;
        DMPauseView pause;
        DMPhotoView photo;
        DMWorkshopPicker picker;
        DMOutGameScreen workshopsReturn;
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
        public DMWorkshopPicker Picker => picker;
        /// <summary>The main menu's buttons, one of them lit.</summary>
        public DMMenuLines MenuLines { get; private set; }
        /// <summary>The title's only button.</summary>
        public DMMenuLines TitleLines { get; private set; }
        /// <summary>The long cloth the main menu lies on.</summary>
        public DMMenuBanner Banner { get; private set; }
        /// <summary>Where the screen that is up has room for the doll behind it; null when it does not say.</summary>
        public VisualElement DollRoom => screens.TryGetValue(current, out VisualElement screen) ? screen.Q("doll-room") : null;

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
                if (DMRoomFromCommandLine.Ask())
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
            VisualElement workshops = Add(root, DMOutGameScreen.Workshops, workshopsScreen);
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
            keys = new DMOutGameKeys(this, focus);

            // Now that every screen is in.
            DMScreenScale.Attach(document);

            string version = $"v{Application.version}";
            DMScreenKit.SetText(title, "version", version);
            DMScreenKit.SetText(menu, "version", version);

            // Title
            TitleLines = title?.Q<DMMenuLines>();
            DMScreenKit.OnClick(title, "start", () => Show(DMOutGameScreen.Menu));

            // Main menu
            MenuLines = menu?.Q<DMMenuLines>();
            Banner = menu?.Q<DMMenuBanner>();
            forms = new DMRoomForms(menu, create);
            DMScreenKit.OnClick(menu, "solo", () => AskWorkshop(PlaySolo));
            DMScreenKit.OnClick(menu, "create-room", OpenCreateRoom);
            DMScreenKit.OnClick(menu, "join-room", () => Show(DMOutGameScreen.JoinRoom));
            DMScreenKit.OnClick(menu, "settings", () => OpenSettings(DMOutGameScreen.Menu));
            DMScreenKit.OnClick(menu, "quit", () => DMRoomQuestions.AskQuit(popup));

            // Create room
            DMScreenKit.OnClick(create, "back", () => Show(DMOutGameScreen.Menu));
            DMScreenKit.OnClick(create, "create", () => AskWorkshop(CreateRoom));

            // Which workshop, before either
            picker = workshops != null ? new DMWorkshopPicker(workshops, popup) : null;
            DMScreenKit.OnClick(workshops, "back", CloseWorkshops);

            // Join room
            DMScreenKit.OnClick(join, "back", () => Show(DMOutGameScreen.Menu));
            DMScreenKit.OnClick(join, "open-friends", OpenSteamFriends);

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
            bool fromTitle = current == DMOutGameScreen.Title;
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
                    if (fromTitle)
                    {
                        Banner?.Unroll();
                    }
                    else if (opened)
                    {
                        // Back from another screen: it has been seen already.
                        Banner?.Finish();
                    }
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

        /// <summary>Which workshop to go on with; without any there is nothing to ask.</summary>
        public void AskWorkshop(Action goOn)
        {
            if (picker == null || !DMWorkshopSlots.AnyStarted)
            {
                goOn();
                return;
            }
            workshopsReturn = current;
            picker.Open(goOn);
            Show(DMOutGameScreen.Workshops);
        }

        public void CloseWorkshops() => Show(workshopsReturn);

        /// <summary>Play alone: no Steam needed, nobody can join.</summary>
        public void PlaySolo() => PlaySolo(!DMRoomFlowSettings.Current.soloSkipsWaitingRoom);

        /// <param name="fromWaitingRoom">Begin in the waiting room, or straight in the workshop.</param>
        public void PlaySolo(bool fromWaitingRoom)
        {
            forms.SaveNickname();
            Show(DMOutGameScreen.None);
            DMSession.HostSolo(fromWaitingRoom);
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
            DMSession.HostWithFriends(forms.Players, forms.InviteOnly);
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

        /// <summary>What the arrow keys and the gamepad choose in: the pop-up, the screen on show or the workshop's own.</summary>
        public VisualElement TopLayer
        {
            get
            {
                if (LoadingVisible)
                {
                    return null;
                }
                // The wardrobe has keys of its own.
                return PopupOpen ? popup.Root : current == DMOutGameScreen.Outfit ? outfitView.FocusRoot
                    : screens.TryGetValue(current, out VisualElement shown) ? shown : DMStationScreens.TopRoot;
            }
        }

        public VisualElement PopupFirstChoice => PopupOpen ? popup.FirstChoice : null;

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
            keys.Tick();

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
    }
}
