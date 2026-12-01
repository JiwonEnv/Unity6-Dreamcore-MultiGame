using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace DreamMovers
{
    /// <summary>
    /// Every screen outside play: title, main menu, room create and join, settings, credits, the pause menu, the
    /// loading screen and pop-ups. One per scene (the menu scene and the game scene each have one); what to show
    /// follows <see cref="DMSession"/>. The look is in the UI_*.uxml and UI_OutGame.uss files; this only finds
    /// elements by name, so the layout can change in UI Builder as long as the names stay.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DMOutGameUI : MonoBehaviour
    {
        static readonly string[] Tips =
        {
            "무거운 골동품은 둘이 같이 잡아야 들립니다",
            "달리면 종 달린 말이 듣습니다",
            "촛대 집사의 촛불 빛 밖, 그림자로 다니세요",
            "골동품을 가져갈수록 꿈이 빨리 깹니다",
            "잡힌 친구는 솜뭉치가 됩니다. 오르골 침대로 데려가면 살아납니다",
        };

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
        [SerializeField] VisualTreeAsset characterSelectScreen;
        [SerializeField] VisualTreeAsset outfitScreen;
        [SerializeField] VisualTreeAsset loadingScreen;
        [SerializeField] VisualTreeAsset popupScreen;

        readonly Dictionary<DMOutGameScreen, VisualElement> screens = new Dictionary<DMOutGameScreen, VisualElement>();
        VisualElement loading;
        VisualElement popup;
        Label loadingText;
        Label loadingDetail;
        Button loadingCancel;
        Label popupTitle;
        Label popupMessage;
        Button popupOk;
        Button popupCancel;
        Action onPopupOk;
        Action onPopupCancel;
        TextField nicknameField;
        DropdownField maxPlayersField;
        DropdownField visibilityField;
        Label pauseKeys;
        Button inviteButton;
        DMCharacterSelectView characterSelectView;
        DMOutfitView outfitView;
        /// <summary>The doll turned round at the wardrobe (to see itself) and the way it faced before.</summary>
        bool turnedAtWardrobe;
        float yawBeforeWardrobe;
        Label pausePlayers;
        DMSettingsScreen settingsView;
        DMOutGameScreen current = DMOutGameScreen.None;
        DMOutGameScreen settingsReturn = DMOutGameScreen.Menu;
        bool built;
        int tip;
        /// <summary>
        /// The mouse was playing when only the loading screen took it (into the dream, back to the waiting room): give
        /// it back after. Static, because that loading spans a scene change and the next scene's UI does the giving.
        /// </summary>
        static bool relockAfterLoading;

        public static DMOutGameUI Instance { get; private set; }

        /// <summary>A screen, pop-up or the loading screen is up: the doll should not take the mouse.</summary>
        public static bool BlocksGameInput => Instance != null && Instance.Blocking;

        /// <summary>The loading screen covers everything (the HUD stays hidden).</summary>
        public static bool CoversScreen => Instance != null && Instance.LoadingVisible;

        public DMOutGameScreen Current => current;
        public bool PopupOpen { get; private set; }
        public bool LoadingVisible { get; private set; }
        public string PopupText => popupMessage != null ? popupMessage.text : string.Empty;
        public bool Blocking => current != DMOutGameScreen.None || PopupOpen || LoadingVisible;
        public DMSettingsScreen SettingsView => settingsView;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            titleShown = false;
            commandLineUsed = false;
            relockAfterLoading = false;
            Instance = null;
        }

        void Awake()
        {
            Instance = this;
            DMSteamLobby.JoinRequestedWhileInRoom += AskLeaveForFriend;
        }

        void OnDestroy()
        {
            DMSteamLobby.JoinRequestedWhileInRoom -= AskLeaveForFriend;
            settingsView?.Dispose();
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
            if (!string.IsNullOrEmpty(DMSession.MenuMessage) && !DMSession.InRoom)
            {
                ShowPopup("알림", DMSession.MenuMessage, "확인", null);
                DMSession.MenuMessage = null;
            }
            tip = UnityEngine.Random.Range(0, Tips.Length);
        }

        // ---- Building ----

        void Build()
        {
            if (built)
            {
                return;
            }
            built = true;
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.style.unityFontDefinition = FontDefinition.FromFont(DMHud.KoreanFont);
            // Drop-down lists open on the panel's own top element, above this root, and would fall back to the theme's
            // font, which has no Hangul ("친구만", "전체 화면" ...): give the whole panel the Korean font.
            if (root.panel != null)
            {
                root.panel.visualTree.style.unityFontDefinition = FontDefinition.FromFont(DMHud.KoreanFont);
            }
            else
            {
                root.RegisterCallback<AttachToPanelEvent>(e => ((IPanel)e.destinationPanel).visualTree.style.unityFontDefinition = FontDefinition.FromFont(DMHud.KoreanFont));
            }

            VisualElement title = Add(root, DMOutGameScreen.Title, titleScreen);
            VisualElement menu = Add(root, DMOutGameScreen.Menu, mainMenuScreen);
            VisualElement create = Add(root, DMOutGameScreen.CreateRoom, createRoomScreen);
            VisualElement join = Add(root, DMOutGameScreen.JoinRoom, joinRoomScreen);
            VisualElement credits = Add(root, DMOutGameScreen.Credits, creditsScreen);
            VisualElement pause = Add(root, DMOutGameScreen.Pause, pauseScreen);
            VisualElement settings = Add(root, DMOutGameScreen.Settings, settingsScreen);
            VisualElement characterSelect = Add(root, DMOutGameScreen.CharacterSelect, characterSelectScreen);
            VisualElement outfit = Add(root, DMOutGameScreen.Outfit, outfitScreen);
            loading = Holder(root, loadingScreen, "loading");
            popup = Holder(root, popupScreen, "popup");

            string version = $"v{Application.version}";
            SetText(title, "version", version);
            SetText(menu, "version", version);

            // Main menu
            nicknameField = menu?.Q<TextField>("nickname");
            if (nicknameField != null)
            {
                nicknameField.maxLength = DMSettings.MaxNicknameLength;
                nicknameField.RegisterCallback<FocusOutEvent>(_ => SaveNickname());
            }
            OnClick(menu, "solo", PlaySolo);
            OnClick(menu, "create-room", OpenCreateRoom);
            OnClick(menu, "join-room", () => Show(DMOutGameScreen.JoinRoom));
            OnClick(menu, "settings", () => OpenSettings(DMOutGameScreen.Menu));
            OnClick(menu, "credits", () => Show(DMOutGameScreen.Credits));
            OnClick(menu, "quit", AskQuit);

            // Create room
            maxPlayersField = create?.Q<DropdownField>("max-players");
            if (maxPlayersField != null)
            {
                // Two or more: playing alone is its own button.
                maxPlayersField.choices = Enumerable.Range(2, DMSession.MaxRoomSize - 1).Select(n => $"{n}명").ToList();
                maxPlayersField.index = maxPlayersField.choices.Count - 1;
            }
            visibilityField = create?.Q<DropdownField>("visibility");
            if (visibilityField != null)
            {
                visibilityField.choices = new List<string> { "친구만", "초대만" };
                visibilityField.index = 0;
            }
            OnClick(create, "back", () => Show(DMOutGameScreen.Menu));
            OnClick(create, "create", CreateRoom);

            // Join room
            OnClick(join, "back", () => Show(DMOutGameScreen.Menu));
            OnClick(join, "open-friends", OpenSteamFriends);

            OnClick(credits, "back", () => Show(DMOutGameScreen.Menu));

            // Pause
            pauseKeys = pause?.Q<Label>("keys");
            pausePlayers = pause?.Q<Label>("players");
            OnClick(pause, "resume", Resume);
            OnClick(pause, "settings", () => OpenSettings(DMOutGameScreen.Pause));
            OnClick(pause, "show-keys", ToggleKeyList);
            OnClick(pause, "invite", DMSteamLobby.OpenInvite);
            inviteButton = pause?.Q<Button>("invite");
            OnClick(pause, "leave", AskLeave);

            // Character select (the clowns themselves are on the waiting room's stage)
            if (characterSelect != null)
            {
                characterSelectView = new DMCharacterSelectView(characterSelect);
            }
            // Wardrobe (clothes only; the doll itself is the preview)
            if (outfit != null)
            {
                outfitView = new DMOutfitView(outfit, CloseOutfit);
            }

            // Settings
            if (settings != null)
            {
                settingsView = new DMSettingsScreen(settings);
                OnClick(settings, "close", CloseSettings);
            }

            // Loading and pop-up
            loadingText = loading?.Q<Label>("loading-text");
            loadingDetail = loading?.Q<Label>("loading-detail");
            loadingCancel = loading?.Q<Button>("cancel");
            if (loadingCancel != null)
            {
                loadingCancel.clicked += () => DMSession.Leave();
            }
            popupTitle = popup?.Q<Label>("popup-title");
            popupMessage = popup?.Q<Label>("popup-message");
            popupOk = popup?.Q<Button>("popup-ok");
            popupCancel = popup?.Q<Button>("popup-cancel");
            if (popupOk != null)
            {
                popupOk.clicked += () => ClosePopup(true);
            }
            if (popupCancel != null)
            {
                popupCancel.clicked += () => ClosePopup(false);
            }
            SetVisible(loading, false);
            SetVisible(popup, false);
        }

        VisualElement Add(VisualElement root, DMOutGameScreen screen, VisualTreeAsset asset)
        {
            VisualElement holder = Holder(root, asset, screen.ToString());
            if (holder != null)
            {
                screens[screen] = holder;
                SetVisible(holder, false);
            }
            return holder;
        }

        static VisualElement Holder(VisualElement root, VisualTreeAsset asset, string name)
        {
            if (asset == null)
            {
                Debug.LogWarning($"[DreamMovers] out-game screen '{name}' has no layout assigned");
                return null;
            }
            var holder = new VisualElement { name = $"{name}-holder", pickingMode = PickingMode.Ignore };
            holder.style.position = Position.Absolute;
            holder.style.left = 0;
            holder.style.top = 0;
            holder.style.right = 0;
            holder.style.bottom = 0;
            asset.CloneTree(holder);
            root.Add(holder);
            return holder;
        }

        static void OnClick(VisualElement screen, string name, Action action)
        {
            Button button = screen?.Q<Button>(name);
            if (button == null)
            {
                if (screen != null)
                {
                    Debug.LogWarning($"[DreamMovers] button '{name}' is missing from {screen.name}");
                }
                return;
            }
            button.clicked += action;
        }

        static void SetText(VisualElement screen, string name, string text)
        {
            Label label = screen?.Q<Label>(name);
            if (label != null)
            {
                label.text = text;
            }
        }

        static void SetVisible(VisualElement element, bool visible)
        {
            if (element != null)
            {
                element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        /// <summary>
        /// A clicked button keeps keyboard focus, and Enter or the arrow keys would then press it again even after its
        /// screen is gone (opening the Steam invite again, say). Every screen change starts without focus.
        /// </summary>
        void DropFocus()
        {
            UIDocument document = GetComponent<UIDocument>();
            Focusable focused = document != null && document.rootVisualElement != null ? document.rootVisualElement.focusController?.focusedElement : null;
            focused?.Blur();
        }

        // ---- Screens ----

        public void Show(DMOutGameScreen screen)
        {
            DropFocus();
            current = screen;
            foreach (KeyValuePair<DMOutGameScreen, VisualElement> entry in screens)
            {
                SetVisible(entry.Value, entry.Key == screen);
            }
            switch (screen)
            {
                case DMOutGameScreen.Title:
                    titleShown = true;
                    break;
                case DMOutGameScreen.Menu:
                    if (nicknameField != null)
                    {
                        nicknameField.SetValueWithoutNotify(DMSettings.Current.EnsureNickname());
                    }
                    break;
                case DMOutGameScreen.Pause:
                    if (pauseKeys != null)
                    {
                        pauseKeys.text = DMControls.Summary();
                        SetVisible(pauseKeys, false);
                    }
                    // Only rooms with a Steam lobby can invite (not solo, not dev rooms by address).
                    SetVisible(inviteButton, DMSteamLobby.CanInvite);
                    RefreshPlayers();
                    break;
                case DMOutGameScreen.CharacterSelect:
                    characterSelectView?.Open();
                    break;
            }
        }

        public void ShowPopup(string title, string message, string okText, Action onOk, string cancelText = null, Action onCancel = null)
        {
            if (popup == null)
            {
                Debug.Log($"[DreamMovers] {title}: {message}");
                onOk?.Invoke();
                return;
            }
            popupTitle.text = title;
            popupMessage.text = message;
            popupOk.text = okText;
            SetVisible(popupCancel, cancelText != null);
            if (cancelText != null)
            {
                popupCancel.text = cancelText;
            }
            onPopupOk = onOk;
            onPopupCancel = onCancel;
            PopupOpen = true;
            SetVisible(popup, true);
        }

        public void ClosePopup(bool ok)
        {
            if (!PopupOpen)
            {
                return;
            }
            PopupOpen = false;
            SetVisible(popup, false);
            DropFocus();
            Action action = ok ? onPopupOk : onPopupCancel;
            onPopupOk = null;
            onPopupCancel = null;
            action?.Invoke();
        }

        void SaveNickname()
        {
            if (nicknameField == null)
            {
                return;
            }
            DMSettings settings = DMSettings.Current;
            string name = DMSettings.CleanNickname(nicknameField.value);
            if (string.IsNullOrEmpty(name))
            {
                // Empty is not allowed: keep the old one.
                nicknameField.SetValueWithoutNotify(settings.EnsureNickname());
                return;
            }
            if (name != settings.nickname)
            {
                settings.nickname = name;
                settings.Save();
            }
            nicknameField.SetValueWithoutNotify(name);
        }

        /// <summary>Play alone: no Steam needed, nobody can join.</summary>
        public void PlaySolo()
        {
            SaveNickname();
            Show(DMOutGameScreen.None);
            DMSession.HostSolo();
        }

        void OpenCreateRoom()
        {
            if (NeedSteam())
            {
                Show(DMOutGameScreen.CreateRoom);
            }
        }

        /// <summary>Make a room for friends over Steam (its Steam lobby follows once the room is up).</summary>
        public void CreateRoom()
        {
            if (!NeedSteam())
            {
                return;
            }
            SaveNickname();
            int players = maxPlayersField != null && maxPlayersField.index >= 0 ? maxPlayersField.index + 2 : DMSession.MaxRoomSize;
            bool inviteOnly = visibilityField != null && visibilityField.index == 1;
            Show(DMOutGameScreen.None);
            DMSession.HostWithFriends(players, inviteOnly);
        }

        void OpenSteamFriends()
        {
            if (NeedSteam())
            {
                DMSteamLobby.OpenFriends();
            }
        }

        /// <summary>Playing with friends goes through Steam: say so when it is not running.</summary>
        bool NeedSteam()
        {
            if (DMSteam.TryStart())
            {
                return true;
            }
            ShowPopup("Steam 필요", $"{DMSteam.LastError}. 친구와 하려면 Steam을 켜고 로그인해 주세요. 혼자 하기는 Steam 없이 할 수 있습니다.", "확인", null);
            return false;
        }

        /// <summary>Steam asked to join a friend while this machine is in a room: leave it first, if the player agrees.</summary>
        void AskLeaveForFriend()
        {
            NetworkManager net = NetworkManager.Singleton;
            bool hostWithPlayers = net != null && net.IsServer && net.ConnectedClientsIds.Count > 1;
            string message = hostWithPlayers
                ? "친구의 방에 참가하려면 지금 방을 닫아야 합니다. 다른 사람도 모두 메뉴로 돌아갑니다. 참가할까요?"
                : "지금 게임을 나가고 친구의 방에 참가할까요?";
            ShowPopup("친구 방 참가", message, "참가", DMSteamLobby.AcceptAskedJoin, "취소", DMSteamLobby.CancelAskedJoin);
        }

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
            if (DMCharacterSelect.IsChoosing && characterSelectView != null)
            {
                // Closing the pause menu over the select screen goes back to it (the mouse stays free).
                Show(DMOutGameScreen.CharacterSelect);
                return;
            }
            Show(DMOutGameScreen.None);
            if (DMDoll.Local != null && Application.isFocused)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void ToggleKeyList()
        {
            if (pauseKeys != null)
            {
                SetVisible(pauseKeys, pauseKeys.resolvedStyle.display == DisplayStyle.None);
            }
        }

        void RefreshPlayers()
        {
            if (pausePlayers == null)
            {
                return;
            }
            DMGameState state = DMGameState.Instance;
            if (state == null)
            {
                pausePlayers.text = string.Empty;
                return;
            }
            var lines = new StringBuilder();
            NetworkManager net = NetworkManager.Singleton;
            foreach (DMPlayerEntry entry in state.Players)
            {
                lines.Append(entry.Name.ToString()).Append(" · ").Append(DMCharacters.Get(entry.Character).Name);
                if (entry.ClientId == NetworkManager.ServerClientId)
                {
                    lines.Append(" (방장)");
                }
                if (net != null && entry.ClientId == net.LocalClientId)
                {
                    lines.Append(" (나)");
                }
                lines.Append('\n');
            }
            pausePlayers.text = lines.ToString().TrimEnd();
        }

        /// <summary>The player pressed the interact key at the waiting room's wardrobe.</summary>
        public void OpenOutfit()
        {
            if (outfitView != null && current == DMOutGameScreen.None && !PopupOpen && !LoadingVisible && DMCharacterSelect.CanChangeOutfit)
            {
                // Turn round to face the room, as if into a mirror: the view of the own doll then has space in front.
                DMDoll doll = DMDoll.Local;
                DMOutfitWardrobe wardrobe = DMOutfitWardrobe.InReach(doll);
                turnedAtWardrobe = false;
                if (wardrobe != null)
                {
                    Vector3 away = doll.transform.position - wardrobe.transform.position;
                    away.y = 0f;
                    if (away.sqrMagnitude > 0.001f)
                    {
                        yawBeforeWardrobe = doll.transform.eulerAngles.y;
                        turnedAtWardrobe = true;
                        doll.OwnerTeleport(doll.transform.position, Quaternion.LookRotation(away).eulerAngles.y);
                    }
                }
                Show(DMOutGameScreen.Outfit);
            }
        }

        /// <summary>
        /// Done at the wardrobe: turn back to face it, as before, and play goes on (the clothes are saved as the room
        /// takes them). Facing it again also keeps the next press of the key on the wardrobe: facing away, the host's
        /// press would have started the dream instead.
        /// </summary>
        public void CloseOutfit()
        {
            if (current != DMOutGameScreen.Outfit)
            {
                return;
            }
            DMDoll doll = DMDoll.Local;
            if (turnedAtWardrobe && doll != null && DMCharacterSelect.CanChangeOutfit)
            {
                doll.OwnerTeleport(doll.transform.position, yawBeforeWardrobe);
            }
            turnedAtWardrobe = false;
            Resume();
        }

        void AskLeave()
        {
            NetworkManager net = NetworkManager.Singleton;
            bool host = net != null && net.IsServer;
            string message = host ? "방을 닫을까요? 다른 사람도 모두 메뉴로 돌아갑니다." : "방을 나갈까요?";
            ShowPopup("방 나가기", message, "나가기", () => DMSession.Leave(), "취소", null);
        }

        void AskQuit()
        {
            ShowPopup("종료", "게임을 끌까요?", "끄기", Quit, "취소", null);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---- Every frame ----

        void Update()
        {
            DMSession.Tick();
            DMSteamLobby.TickPendingJoin();
            bool inRoom = DMSession.InRoom;
            if (!inRoom && !PopupOpen && !DMSession.IsLoadingScene && !string.IsNullOrEmpty(DMSession.MenuMessage))
            {
                // Said while the menu was already up (a Steam join that failed); leaving a room shows it in Start.
                ShowPopup("알림", DMSession.MenuMessage, "확인", null);
                DMSession.MenuMessage = null;
            }

            // Menus close once a room is asked for; the pause menu only exists in a room.
            if (inRoom && current != DMOutGameScreen.None && current != DMOutGameScreen.Pause && current != DMOutGameScreen.Settings
                && current != DMOutGameScreen.CharacterSelect && current != DMOutGameScreen.Outfit)
            {
                Show(DMOutGameScreen.None);
            }
            else if (!inRoom && (current == DMOutGameScreen.None || current == DMOutGameScreen.Pause))
            {
                Show(titleShown ? DMOutGameScreen.Menu : DMOutGameScreen.Title);
            }

            if (DMSession.IsListening && DMLevelSync.Failed)
            {
                DMSession.Leave("이 PC에서 꿈(맵)을 만들지 못했습니다. 다시 참가해 주세요");
            }
            UpdateLoading();
            UpdateCharacterSelect(inRoom);
            if (current == DMOutGameScreen.Pause)
            {
                RefreshPlayers();
                SetVisible(inviteButton, DMSteamLobby.CanInvite);
            }
            HandleKeys();

            if (Blocking && Cursor.lockState != CursorLockMode.None)
            {
                // Only the loading screen (a new map between rounds): play resumes on its own afterwards.
                relockAfterLoading = LoadingVisible && current == DMOutGameScreen.None && !PopupOpen;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (current != DMOutGameScreen.None || PopupOpen)
            {
                relockAfterLoading = false;
            }
            else if (relockAfterLoading && !Blocking && DMDoll.Local != null && Application.isFocused)
            {
                relockAfterLoading = false;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        /// <summary>The select screen follows the room: up while this player is choosing, gone once they are ready.</summary>
        void UpdateCharacterSelect(bool inRoom)
        {
            DMCharacterSelect.Tick();
            bool choosing = inRoom && characterSelectView != null && DMCharacterSelect.IsChoosing && !LoadingVisible;
            if (choosing && current == DMOutGameScreen.None && !PopupOpen)
            {
                Show(DMOutGameScreen.CharacterSelect);
            }
            else if (!choosing && current == DMOutGameScreen.CharacterSelect)
            {
                // Under the loading screen (the room closing) just hide it; Resume would bring it straight back.
                if (LoadingVisible)
                {
                    Show(DMOutGameScreen.None);
                }
                else
                {
                    Resume();
                }
            }
            if (current == DMOutGameScreen.CharacterSelect)
            {
                characterSelectView.Tick(!PopupOpen);
            }
            if (current == DMOutGameScreen.Outfit)
            {
                // Closes by itself when the wardrobe is no longer usable (the dream starts, the room ends).
                if (!inRoom || !DMCharacterSelect.CanChangeOutfit || LoadingVisible || outfitView.Tick(!PopupOpen))
                {
                    CloseOutfit();
                }
            }
        }

        void UpdateLoading()
        {
            string text = null;
            string detail = null;
            bool canCancel = false;
            DMGameState state = DMGameState.Instance;
            if (DMSession.IsClosing)
            {
                text = "방을 닫는 중…";
                detail = "다른 사람에게 알리는 중";
            }
            else if (DMSession.IsLoadingScene)
            {
                text = "불러오는 중…";
            }
            else if (DMSteamLobby.IsJoining)
            {
                text = "친구의 방을 찾는 중…";
                detail = "Steam";
            }
            else if (DMSteamLobby.IsWaitingForRoom)
            {
                // Accepted an invite while the friends were in a dream: in the Steam lobby, not in the room yet.
                text = "친구들이 꿈에서 돌아오기를 기다리는 중…";
                detail = "판이 끝나고 대기실로 돌아오면 자동으로 들어갑니다";
                canCancel = true;
            }
            else if (DMRoomFlow.IsChangingScene)
            {
                text = DMRoomFlow.GoingToDream ? "꿈에 들어가는 중…" : "대기실로 돌아가는 중…";
                detail = Tips[tip % Tips.Length];
            }
            else if (DMSession.IsConnecting)
            {
                text = "접속하는 중…";
                detail = $"{DMSession.HostLabel} · {Mathf.FloorToInt(DMSession.ConnectingSeconds)}초";
                canCancel = true;
            }
            else if (DMSession.IsListening && WaitingForMap(state != null ? state.RoundState : (DMRoundState?)null, DMLevelSync.Ready, DMLevelSync.Failed))
            {
                // Preparing on the host, or this machine still building the map (joined mid-round, slow PC).
                text = "꿈을 짓는 중…";
                detail = Tips[tip % Tips.Length];
                canCancel = true;
            }
            bool show = text != null;
            if (show && !LoadingVisible)
            {
                tip = (tip + 1) % Tips.Length;
            }
            LoadingVisible = show && loading != null;
            SetVisible(loading, LoadingVisible);
            if (LoadingVisible)
            {
                loadingText.text = text;
                loadingDetail.text = detail ?? string.Empty;
                SetVisible(loadingCancel, canCancel);
            }
        }

        /// <summary>
        /// The loading screen covers the game while the round is being prepared or this machine is still building the
        /// map. Never for an aborted round (the HUD says why) or a build that already failed (the player is sent back).
        /// </summary>
        public static bool WaitingForMap(DMRoundState? round, bool mapReady, bool mapFailed)
        {
            if (round == null)
            {
                return true;
            }
            if (round == DMRoundState.Aborted || mapFailed)
            {
                return false;
            }
            return round == DMRoundState.Preparing || !mapReady;
        }

        void HandleKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (current == DMOutGameScreen.Title && !PopupOpen)
            {
                bool any = (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
                    || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
                if (any)
                {
                    Show(DMOutGameScreen.Menu);
                }
                return;
            }
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame || (settingsView != null && settingsView.EatsEscape))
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
                case DMOutGameScreen.CharacterSelect:
                    // Settings and leaving are in the pause menu; choosing comes back when it closes.
                    OpenPause();
                    break;
                case DMOutGameScreen.Outfit:
                    CloseOutfit();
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
