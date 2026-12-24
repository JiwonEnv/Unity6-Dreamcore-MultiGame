using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The player's options and profile, saved as JSON in the user's data folder (settings.json) and applied at start.
    /// Subtitles and language only take effect once something speaks and there is a translation; they are saved already.
    /// </summary>
    [Serializable]
    public class DMSettings
    {
        public const int MaxNicknameLength = 12;
        public static readonly int[] FrameLimits = { 0, 30, 60, 120, 144, 240 };
        public static readonly string[] Languages = { "ko", "en" };

        // Display (applied only once the player picked them; otherwise the window stays as launched).
        public bool displaySaved;
        public int resolutionWidth;
        public int resolutionHeight;
        public FullScreenMode windowMode = FullScreenMode.FullScreenWindow;
        /// <summary>-1 = the project's default quality level.</summary>
        public int qualityLevel = -1;
        public bool vSync = true;
        /// <summary>The number of people at the bottom of the screen.</summary>
        public bool showRoomBar = true;
        /// <summary>Frames per second, 0 = no limit.</summary>
        public int frameLimit;

        // Audio, 0..1.
        public float masterVolume = 1f;
        public float musicVolume = 0.8f;
        public float effectsVolume = 1f;
        public float voiceVolume = 1f;

        // Controls.
        public float mouseSensitivity = 1f;
        public bool invertY;
        /// <summary>Input System binding overrides (JSON), empty = default keys.</summary>
        public string bindingOverrides = string.Empty;

        // Voice chat.
        public DMVoiceMode voiceMode = DMVoiceMode.PushToTalk;
        /// <summary>How loud the others hear this player, 0..2.</summary>
        public float micVolume = 1f;
        /// <summary>Players whose own volume was changed.</summary>
        public List<DMVoicePerson> voicePeople = new List<DMVoicePerson>();

        // Accessibility.
        /// <summary>How far the picture may fade toward the sketch when the dream is lost (1 = all the way).</summary>
        public float collapseIntensity = 1f;
        public bool subtitles = true;
        /// <summary>How large the UI is drawn, 1..2 (<see cref="DMScreenScale"/>).</summary>
        public float uiSize = 1f;
        /// <summary>How large its texts are on top of that, 1..2.</summary>
        public float textSize = 1f;
        /// <summary>The edge of the screen kept free, as a part of it.</summary>
        public float screenMargin;
        /// <summary>What the keys do, beside the thing in the hand or aimed at.</summary>
        public bool showKeyHints = true;
        public bool highContrast;

        // Language and profile.
        public string language = "ko";
        public string nickname = string.Empty;
        /// <summary>The clothes worn last time; only counts once <see cref="lookPicked"/>.</summary>
        public DMLook look;
        public bool lookPicked;
        public string lastAddress = "127.0.0.1";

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
            var settings = new DMSettings();
            try
            {
                if (File.Exists(FilePath))
                {
                    JsonUtility.FromJsonOverwrite(File.ReadAllText(FilePath), settings);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DreamMovers] settings could not be read, using defaults: {e.Message}");
                settings = new DMSettings();
            }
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
            try
            {
                string folder = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(folder))
                {
                    Directory.CreateDirectory(folder);
                }
                File.WriteAllText(FilePath, JsonUtility.ToJson(this, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DreamMovers] settings could not be saved: {e.Message}");
            }
        }

        /// <summary>Back to the defaults, keeping the profile (nickname, last address and clothes).</summary>
        public void ResetOptions()
        {
            var defaults = new DMSettings
            {
                nickname = nickname,
                lastAddress = lastAddress,
                look = look,
                lookPicked = lookPicked,
                voicePeople = voicePeople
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
            collapseIntensity = Mathf.Clamp01(collapseIntensity);
            frameLimit = Mathf.Max(0, frameLimit);
            uiSize = DMScreenSettings.Current.Fit(uiSize);
            textSize = DMScreenSettings.Current.Fit(textSize);
            screenMargin = DMScreenSettings.Current.FitMargin(screenMargin);
            if (Array.IndexOf(Languages, language) < 0)
            {
                language = Languages[0];
            }
            nickname = CleanNickname(nickname);
            bindingOverrides ??= string.Empty;
            micVolume = Mathf.Clamp(micVolume, 0f, 2f);
            voicePeople ??= new List<DMVoicePerson>();
            lastAddress = string.IsNullOrWhiteSpace(lastAddress) ? "127.0.0.1" : lastAddress.Trim();
        }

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
                nickname = $"인형{UnityEngine.Random.Range(1000, 10000)}";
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
            AudioListener.volume = masterVolume;
            DMControls.LoadOverrides(bindingOverrides);
            // Batch runs (tests, the network check) keep their window and frame rate as launched.
            if (!Application.isBatchMode)
            {
                QualitySettings.vSyncCount = vSync ? 1 : 0;
                Application.targetFrameRate = frameLimit > 0 ? frameLimit : -1;
                if (qualityLevel >= 0 && qualityLevel < QualitySettings.names.Length && qualityLevel != QualitySettings.GetQualityLevel())
                {
                    QualitySettings.SetQualityLevel(qualityLevel, true);
                }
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ApplyAtStartup()
        {
            current = null;
            appliedDisplay = null;
            Current.Apply();
        }
    }
}
