using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The player's options and profile, saved as JSON in the user's data folder (settings.json) and applied at start.
    /// Subtitles only take effect once something speaks; the language at the next start (<see cref="DMLanguageStart"/>).
    /// </summary>
    [Serializable]
    public class DMSettings : DMSave
    {
        static readonly string What = DMText.Key("설정");

        public const int MaxNicknameLength = 12;
        public static readonly int[] FrameLimits = { 0, 30, 60, 120, 144, 240 };

        // Display (applied only once the player picked them; otherwise the window stays as launched).
        public bool displaySaved;
        public int resolutionWidth;
        public int resolutionHeight;
        public FullScreenMode windowMode = FullScreenMode.FullScreenWindow;
        /// <summary>One of <see cref="DMGraphicsQuality"/>, empty = the default.</summary>
        public string quality = string.Empty;
        public bool vSync = true;
        /// <summary>The number of people at the bottom of the screen.</summary>
        public bool showRoomBar = true;
        /// <summary>Frames per second, 0 = no limit.</summary>
        public int frameLimit;

        /// <summary>How wide the view is, in degrees from left to right.</summary>
        public float fieldOfView = 90f;
        /// <summary>1 = as made (<see cref="DMPictureBrightness"/>).</summary>
        public float brightness = 1f;
        /// <summary>Fewer frames while another window is in front (<see cref="DMFramePace"/>).</summary>
        public bool slowInBackground = true;

        // Audio, 0..1.
        public float masterVolume = 1f;
        public float musicVolume = 0.8f;
        public float effectsVolume = 1f;
        public float voiceVolume = 1f;
        /// <summary>Silent while another window is in front.</summary>
        public bool muteInBackground;

        // Controls.
        public float mouseSensitivity = 1f;
        public bool invertY;
        /// <summary>The gamepad's own, 0.1..3.</summary>
        public float padSensitivity = 1f;
        public bool padInvertY;
        /// <summary>How far a stick has to be pushed before it counts, as a part of all the way.</summary>
        public float padDeadZone = 0.12f;
        /// <summary>The view goes a little slower over what can be taken or hit (<see cref="DMAimHelp"/>).</summary>
        public bool aimHelp = true;
        /// <summary>The gamepad shakes (<see cref="DMPadRumble"/>).</summary>
        public bool padRumble = true;
        /// <summary>How much of that shaking, 0..1.</summary>
        public float padRumbleStrength = 1f;
        public DMPadLook padLook = DMPadLook.Auto;
        /// <summary>Input System binding overrides (JSON), empty = default keys.</summary>
        public string bindingOverrides = string.Empty;

        // Voice chat.
        public DMVoiceMode voiceMode = DMVoiceMode.PushToTalk;
        /// <summary>How loud the others hear this player, 0..2.</summary>
        public float micVolume = 1f;
        /// <summary>Monsters may speak with this player's voice (<see cref="DMVoiceKeeper"/>). Only counts once they were asked.</summary>
        public bool voiceMimic = true;
        public bool voiceMimicAsked;
        /// <summary>Players whose own volume was changed.</summary>
        public List<DMVoicePerson> voicePeople = new List<DMVoicePerson>();

        // Accessibility.
        /// <summary>Pressed once instead of held (<see cref="DMLatchedMoves"/>); a gamepad always does the first two.</summary>
        public bool sprintToggle;
        public bool crouchToggle;
        /// <summary>The same for holding things (<see cref="DMLatchedGrab"/>).</summary>
        public bool grabToggle;
        /// <summary>How far the picture may fade toward the sketch when the dream is lost (1 = all the way).</summary>
        public float collapseIntensity = 1f;
        /// <summary>Writes down what is heard and from where (<see cref="DMSoundCaptions"/>).</summary>
        public bool soundCaptions;
        /// <summary>Which way the monster is that is noticing this player (<see cref="DMNoticeRing"/>).</summary>
        public bool noticeRing = true;
        /// <summary>How large the UI is drawn, 1..2 (<see cref="DMScreenScale"/>).</summary>
        public float uiSize = 1f;
        /// <summary>How large its texts are on top of that, 1..2.</summary>
        public float textSize = 1f;
        /// <summary>The edge of the screen kept free, as a part of it.</summary>
        public float screenMargin;
        /// <summary>What the keys do, beside the thing in the hand or aimed at.</summary>
        public bool showKeyHints = true;
        public bool highContrast;
        /// <summary>Screens and numbers change at once instead of moving.</summary>
        public bool reduceMotion;

        // Language and profile.
        public string language = DMTextTable.KeyColumn;
        public string nickname = string.Empty;
        /// <summary>The clothes worn last time; only counts once <see cref="lookPicked"/>.</summary>
        public DMLook look;
        public bool lookPicked;
        public string lastAddress = "127.0.0.1";
        /// <summary>The workshop played last (<see cref="DMWorkshopSlots"/>), from 0.</summary>
        public int workshopSlot;

        static DMSettings current;
        /// <summary>The display last asked of the window, so other options never resize it again.</summary>
        static (int Width, int Height, FullScreenMode Mode)? appliedDisplay;

        /// <summary>Tests point this at a temporary file so they never touch the player's settings.</summary>
        public static string PathOverride { get; set; }

        /// <summary>
        /// settings.json in the user's data folder. -dmprofile=NAME (dev builds) uses settings_NAME.json instead, so two
        /// copies on one PC keep their own nickname and keys.
        /// </summary>
        public static string FilePath
        {
            get
            {
                if (PathOverride != null)
                {
                    return PathOverride;
                }
                string file = DMArgs.TryGet("dmprofile=", out string profile) && IsSafeProfileName(profile) ? $"settings_{profile}.json" : "settings.json";
                return Path.Combine(Application.persistentDataPath, file);
            }
        }

        static bool IsSafeProfileName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > 16)
            {
                return false;
            }
            foreach (char c in name)
            {
                if (!char.IsLetterOrDigit(c) && c != '_' && c != '-')
                {
                    return false;
                }
            }
            return true;
        }

        public static DMSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Load();
                }
                return current;
            }
        }

        /// <summary>Raised after <see cref="Apply"/>, so open screens and the local doll pick up new values.</summary>
        public static event Action Changed;

        public static DMSettings Load()
        {
            var settings = DMSafeFile.Load<DMSettings>(FilePath, What);
            TakeFromCommandLine(settings);
            settings.Sanitize();
            return settings;
        }

        /// <summary>-dmuisize=200 -dmtextsize=150 -dmmargin=5 -dmcontrast (dev builds): the size options for one automatic run.</summary>
        static void TakeFromCommandLine(DMSettings settings)
        {
            settings.uiSize = Percent("dmuisize=", settings.uiSize);
            settings.textSize = Percent("dmtextsize=", settings.textSize);
            settings.screenMargin = Percent("dmmargin=", settings.screenMargin);
            settings.highContrast |= DMArgs.Has("dmcontrast");
            // A pretend microphone is nobody's voice.
            settings.voiceMimicAsked |= DMArgs.Has("dmfakevoice");
        }

        static float Percent(string flag, float otherwise) => DMArgs.TryGet(flag, out string text) && int.TryParse(text, out int percent) ? percent / 100f : otherwise;

        /// <summary>Forget the loaded copy (tests, after changing <see cref="PathOverride"/>).</summary>
        public static void Reload()
        {
            current = Load();
        }

        public void Save()
        {
            Sanitize();
            DMSafeFile.Write(FilePath, this, What);
        }

        /// <summary>Back to the defaults, keeping the profile (nickname, last address, workshop and clothes) and the answer about the own voice.</summary>
        public void ResetOptions()
        {
            var defaults = new DMSettings
            {
                nickname = nickname,
                lastAddress = lastAddress,
                workshopSlot = workshopSlot,
                look = look,
                lookPicked = lookPicked,
                voicePeople = voicePeople,
                voiceMimic = voiceMimic,
                voiceMimicAsked = voiceMimicAsked
            };
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(defaults), this);
        }

        public void Sanitize()
        {
            masterVolume = Mathf.Clamp01(masterVolume);
            musicVolume = Mathf.Clamp01(musicVolume);
            effectsVolume = Mathf.Clamp01(effectsVolume);
            voiceVolume = Mathf.Clamp01(voiceVolume);
            mouseSensitivity = Mathf.Clamp(mouseSensitivity, 0.1f, 3f);
            padSensitivity = Mathf.Clamp(padSensitivity, 0.1f, 3f);
            padDeadZone = Mathf.Clamp(padDeadZone, 0f, DMPadSettings.Current.largestDeadZone);
            padRumbleStrength = Mathf.Clamp01(padRumbleStrength);
            collapseIntensity = Mathf.Clamp01(collapseIntensity);
            frameLimit = Mathf.Max(0, frameLimit);
            fieldOfView = DMScreenSettings.Current.FitView(fieldOfView);
            brightness = DMScreenSettings.Current.FitBrightness(brightness);
            uiSize = DMScreenSettings.Current.Fit(uiSize);
            textSize = DMScreenSettings.Current.Fit(textSize);
            screenMargin = DMScreenSettings.Current.FitMargin(screenMargin);
            language = DMLanguages.Current.Fit(language);
            nickname = CleanNickname(nickname);
            bindingOverrides ??= string.Empty;
            micVolume = Mathf.Clamp(micVolume, 0f, 2f);
            voicePeople ??= new List<DMVoicePerson>();
            lastAddress = string.IsNullOrWhiteSpace(lastAddress) ? "127.0.0.1" : lastAddress.Trim();
        }

        /// <summary>Said yes to it: never assumed.</summary>
        public bool LetsVoiceBeMimicked => voiceMimicAsked && voiceMimic;

        /// <summary>Volume of one player's voice, 0..2 (0 when muted). People not changed are at 1.</summary>
        public float VolumeOf(string person) => IsMuted(person) ? 0f : SavedVolumeOf(person);

        /// <summary>The volume set for a player, also while they are muted.</summary>
        public float SavedVolumeOf(string person)
        {
            DMVoicePerson entry = FindPerson(person);
            return entry != null ? Mathf.Clamp(entry.volume, 0f, 2f) : 1f;
        }

        public bool IsMuted(string person)
        {
            DMVoicePerson entry = FindPerson(person);
            return entry != null && entry.muted;
        }

        DMVoicePerson FindPerson(string person)
        {
            for (int i = 0; i < voicePeople.Count; i++)
            {
                if (voicePeople[i].id == person)
                {
                    return voicePeople[i];
                }
            }
            return null;
        }

        /// <summary>The saved entry of one player, made when there is none yet.</summary>
        public DMVoicePerson PersonFor(string person)
        {
            DMVoicePerson known = FindPerson(person);
            if (known != null)
            {
                return known;
            }
            var added = new DMVoicePerson { id = person };
            voicePeople.Add(added);
            return added;
        }

        /// <summary>Trimmed, one line, at most <see cref="MaxNicknameLength"/> characters (empty stays empty).</summary>
        public static string CleanNickname(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }
            name = name.Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ').Trim();
            return name.Length > MaxNicknameLength ? name.Substring(0, MaxNicknameLength) : name;
        }

        /// <summary>The nickname, picking and saving a random one the first time.</summary>
        public string EnsureNickname()
        {
            if (string.IsNullOrEmpty(nickname))
            {
                nickname = DMText.With($"인형{UnityEngine.Random.Range(1000, 10000)}");
                Save();
            }
            return nickname;
        }

        /// <summary>The saved clothes, or any at random the first time (and when the saved ones are gone from the game).</summary>
        public DMLook EnsureLook()
        {
            if (!lookPicked || !DMWardrobeData.Current.Has(look))
            {
                SetLook(DMWardrobeData.Current.Random());
                Save();
            }
            look.extras = DMCollection.OnlyOwned(look.extras);
            return look;
        }

        public void SetLook(DMLook picked)
        {
            look = picked;
            lookPicked = true;
        }

        public void Apply()
        {
            ApplyVolume(Application.isFocused);
            DMPictureBrightness.Apply(brightness);
            DMControls.LoadOverrides(bindingOverrides);
            // The sticks themselves go by this, so the menus do, too.
            UnityEngine.InputSystem.InputSystem.settings.defaultDeadzoneMin = padDeadZone;
            // Batch runs (tests, the network check) keep their window and frame rate as launched.
            if (!Application.isBatchMode)
            {
                // The level first: it brings its own vertical sync.
                DMGraphicsQuality.Apply(quality);
                DMFramePace.Apply(this, Application.isFocused);
                if (displaySaved && resolutionWidth > 0 && resolutionHeight > 0)
                {
                    (int, int, FullScreenMode) wanted = (resolutionWidth, resolutionHeight, windowMode);
                    // Once per choice: the OS may give a window a little less than asked (title bar), which is fine.
                    if (appliedDisplay != wanted)
                    {
                        appliedDisplay = wanted;
                        if (Screen.width != resolutionWidth || Screen.height != resolutionHeight || Screen.fullScreenMode != windowMode)
                        {
                            Screen.SetResolution(resolutionWidth, resolutionHeight, windowMode);
                        }
                    }
                }
            }
            Changed?.Invoke();
        }

        static void OnFocus(bool focused)
        {
            ApplyVolume(focused);
            DMFramePace.Apply(Current, focused);
        }

        static void ApplyVolume(bool focused) =>
            AudioListener.volume = focused || !Current.muteInBackground || DMArgs.IsAutomated ? Current.masterVolume : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ApplyAtStartup()
        {
            Application.focusChanged -= OnFocus;
            Application.focusChanged += OnFocus;
            current = null;
            appliedDisplay = null;
            Current.Apply();
        }
    }
}
