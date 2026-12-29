using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Wires the settings layout (UI_Settings.uxml) to <see cref="DMSettings"/>: every change applies at once, closing
    /// saves. The keys and buttons are in <see cref="DMKeyList"/>.
    /// </summary>
    public class DMSettingsScreen : IDisposable
    {
        const string LanguageTab = "language";
        static readonly string[] AllTabs = { "graphics", "audio", "controls", "voice", "accessibility", LanguageTab, "credits" };
        static readonly (string Label, FullScreenMode Mode)[] WindowModes =
        {
            (DMText.Of("전체 화면"), FullScreenMode.ExclusiveFullScreen),
            (DMText.Of("테두리 없는 전체 화면"), FullScreenMode.FullScreenWindow),
            (DMText.Of("창 모드"), FullScreenMode.Windowed),
        };

        readonly VisualElement root;
        readonly DMOptionNote note;
        readonly DMBrightnessTry brightnessTry;
        string shownTab;
        readonly List<Vector2Int> resolutions = new List<Vector2Int>();
        /// <summary>Something changed since the last save (saved on close, and on scene change or quit if still open).</summary>
        bool dirty;

        DropdownField resolution;
        DropdownField windowMode;
        DropdownField quality;
        Toggle vSync;
        DropdownField frameLimit;
        SliderInt masterVolume;
        SliderInt musicVolume;
        SliderInt effectsVolume;
        SliderInt voiceVolume;
        Slider sensitivity;
        Toggle invertY;
        Slider padSensitivity;
        Toggle padInvertY;
        SliderInt padDeadZone;
        Toggle aimHelp;
        Toggle padRumble;
        SliderInt padRumbleStrength;
        DropdownField padLook;
        readonly DMKeyList keys;
        DropdownField voiceMode;
        SliderInt micVolume;
        readonly DMMicRow mic;
        Toggle showRoomBar;
        Slider collapseIntensity;
        Toggle soundCaptions;
        Toggle noticeRing;
        Toggle sprintToggle;
        Toggle crouchToggle;
        Toggle grabToggle;
        Toggle muteInBackground;
        SliderInt fieldOfView;
        SliderInt brightness;
        Toggle slowInBackground;
        DropdownField uiSize;
        DropdownField textSize;
        Label sizeNote;
        SliderInt screenMargin;
        VisualElement safeFrame;
        Toggle showKeyHints;
        Toggle highContrast;
        Toggle reduceMotion;
        /// <summary>What the size lists offer, in their order.</summary>
        readonly List<float> sizes = new List<float>();
        DropdownField language;

        static DMSettings Settings => DMSettings.Current;

        /// <summary>Esc belongs to a key change in progress (or the one that just ended), not to the screens.</summary>
        public bool EatsEscape => keys.EatsEscape;

        public bool IsRebinding => keys.IsRebinding;

        public DMSettingsScreen(VisualElement root)
        {
            this.root = root;
            DMScreenKit.SetVisible(root.Q($"tab-{LanguageTab}"), Tabs.Contains(LanguageTab));
            foreach (string tab in AllTabs)
            {
                Button button = root.Q<Button>($"tab-{tab}");
                if (button != null)
                {
                    string name = tab;
                    button.clicked += () => ShowTab(name);
                }
            }

            resolution = Bind<DropdownField, string>("resolution", OnResolution);
            windowMode = Bind<DropdownField, string>("window-mode", _ => OnWindowMode());
            quality = Bind<DropdownField, string>("quality", _ => { Settings.quality = DMGraphicsQuality.NameAt(quality.index); Changed(); });
            vSync = Bind<Toggle, bool>("vsync", v => { Settings.vSync = v; Changed(); });
            frameLimit = Bind<DropdownField, string>("frame-limit", _ => { Settings.frameLimit = DMSettings.FrameLimits[Mathf.Max(0, frameLimit.index)]; Changed(); });

            showRoomBar = Bind<Toggle, bool>("show-room-bar", v => { Settings.showRoomBar = v; Changed(); });
            masterVolume = Bind<SliderInt, int>("master-volume", v => { Settings.masterVolume = v / 100f; Changed(); });
            musicVolume = Bind<SliderInt, int>("music-volume", v => { Settings.musicVolume = v / 100f; Changed(); });
            effectsVolume = Bind<SliderInt, int>("effects-volume", v => { Settings.effectsVolume = v / 100f; Changed(); });
            voiceVolume = Bind<SliderInt, int>("voice-volume", v => { Settings.voiceVolume = v / 100f; Changed(); });

            sensitivity = Bind<Slider, float>("sensitivity", v => { Settings.mouseSensitivity = v; Changed(); });
            invertY = Bind<Toggle, bool>("invert-y", v => { Settings.invertY = v; Changed(); });
            keys = new DMKeyList(root, () => dirty = true);
            DMScreenKit.OnClick(root, "controls-keys", () => ShowControls(false));
            DMScreenKit.OnClick(root, "controls-pad", () => ShowControls(true));
            padSensitivity = Bind<Slider, float>("pad-sensitivity", v => { Settings.padSensitivity = v; Changed(); });
            padInvertY = Bind<Toggle, bool>("pad-invert-y", v => { Settings.padInvertY = v; Changed(); });
            padDeadZone = Bind<SliderInt, int>("pad-dead-zone", v => { Settings.padDeadZone = v / 100f; Changed(); });
            if (padDeadZone != null)
            {
                padDeadZone.highValue = Mathf.RoundToInt(DMPadSettings.Current.largestDeadZone * 100f);
            }
            aimHelp = Bind<Toggle, bool>("aim-help", v => { Settings.aimHelp = v; Changed(); });
            // Felt at once, so nobody has to be caught to try it.
            padRumble = Bind<Toggle, bool>("pad-rumble", v => { Settings.padRumble = v; Changed(); DMPadRumble.Caught(); });
            padRumbleStrength = Bind<SliderInt, int>("pad-rumble-strength", v => { Settings.padRumbleStrength = v / 100f; Changed(); DMPadRumble.Caught(); });
            padLook = Bind<DropdownField, string>("pad-look", _ => { Settings.padLook = (DMPadLook)Mathf.Max(0, padLook.index); Changed(); keys.Fill(); });

            voiceMode = Bind<DropdownField, string>("voice-mode", _ => { Settings.voiceMode = (DMVoiceMode)Mathf.Max(0, voiceMode.index); Changed(); });
            micVolume = Bind<SliderInt, int>("mic-volume", v => { Settings.micVolume = v / 100f; Changed(); });
            mic = new DMMicRow(root, Changed);

            collapseIntensity = Bind<Slider, float>("collapse-intensity", v => { Settings.collapseIntensity = v; Changed(); });
            fieldOfView = Bind<SliderInt, int>("field-of-view", v => { Settings.fieldOfView = v; Changed(); });
            if (fieldOfView != null)
            {
                fieldOfView.lowValue = Mathf.RoundToInt(DMScreenSettings.Current.narrowestView);
                fieldOfView.highValue = Mathf.RoundToInt(DMScreenSettings.Current.widestView);
            }
            brightnessTry = new DMBrightnessTry(root);
            brightness = Bind<SliderInt, int>("brightness", v => { Settings.brightness = v / 100f; brightnessTry.Show(Settings.brightness); Changed(); });
            if (brightness != null)
            {
                brightness.lowValue = Mathf.RoundToInt(DMScreenSettings.Current.darkest * 100f);
                brightness.highValue = Mathf.RoundToInt(DMScreenSettings.Current.brightest * 100f);
            }
            slowInBackground = Bind<Toggle, bool>("slow-in-background", v => { Settings.slowInBackground = v; Changed(); });
            muteInBackground = Bind<Toggle, bool>("mute-in-background", v => { Settings.muteInBackground = v; Changed(); });
            // The list of keys says how each is used.
            sprintToggle = Bind<Toggle, bool>("sprint-toggle", v => { Settings.sprintToggle = v; Changed(); keys.Fill(); });
            crouchToggle = Bind<Toggle, bool>("crouch-toggle", v => { Settings.crouchToggle = v; Changed(); keys.Fill(); });
            grabToggle = Bind<Toggle, bool>("grab-toggle", v => { Settings.grabToggle = v; Changed(); keys.Fill(); });
            noticeRing = Bind<Toggle, bool>("notice-ring", v => { Settings.noticeRing = v; Changed(); });
            soundCaptions = Bind<Toggle, bool>("sound-captions", v => { Settings.soundCaptions = v; Changed(); });

            for (float size = 1f; size < DMScreenSettings.Current.largest + 0.001f; size += DMScreenSettings.Current.step)
            {
                sizes.Add(size);
            }
            uiSize = Bind<DropdownField, string>("ui-size", _ => { Settings.uiSize = sizes[Mathf.Max(0, uiSize.index)]; Changed(); TellSizes(); });
            textSize = Bind<DropdownField, string>("text-size", _ => { Settings.textSize = sizes[Mathf.Max(0, textSize.index)]; Changed(); TellSizes(); });
            sizeNote = root.Q<Label>("size-note");
            screenMargin = Bind<SliderInt, int>("screen-margin", v => { Settings.screenMargin = v / 100f; Changed(); ShowSafeFrame(); });
            if (screenMargin != null)
            {
                screenMargin.highValue = Mathf.RoundToInt(DMScreenSettings.Current.largestMargin * 100f);
            }
            safeFrame = root.Q("safe-frame");
            showKeyHints = Bind<Toggle, bool>("show-key-hints", v => { Settings.showKeyHints = v; Changed(); });
            highContrast = Bind<Toggle, bool>("high-contrast", v => { Settings.highContrast = v; Changed(); });
            reduceMotion = Bind<Toggle, bool>("reduce-motion", v => { Settings.reduceMotion = v; Changed(); });

            language = Bind<DropdownField, string>("language", _ => { Settings.language = DMLanguages.Current.Ready[Mathf.Max(0, language.index)].code; Changed(); });

            Button defaults = root.Q<Button>("defaults");
            if (defaults != null)
            {
                defaults.clicked += ResetAll;
            }
            note = new DMOptionNote(root);
            note.Turned += ShowSafeFrame;
            ShowTab(AllTabs[0]);
        }

        TField Bind<TField, TValue>(string name, Action<TValue> onChange) where TField : BaseField<TValue>
        {
            var field = root.Q<TField>(name);
            if (field == null)
            {
                Debug.LogWarning($"[DreamMovers] settings field '{name}' is missing from the layout");
                return null;
            }
            field.RegisterValueChangedCallback(e => onChange(e.newValue));
            return field;
        }

        /// <summary>How far in the margin goes, seen only while it is being chosen. Without a margin it would be a line along the edge of the screen.</summary>
        void ShowSafeFrame() => DMScreenKit.SetVisible(safeFrame, screenMargin != null && note.About == screenMargin && Settings.screenMargin > 0f);

        void Changed()
        {
            dirty = true;
            Settings.Apply();
        }

        /// <summary>The pages there are. Without a second language there is nothing to choose, so no page for it.</summary>
        public static List<string> Tabs => AllTabs.Where(tab => tab != LanguageTab || DMLanguages.Current.Ready.Count > 1).ToList();

        /// <summary>The rows about the microphone (tests, pictures).</summary>
        public DMMicRow Mic => mic;

        /// <summary>Which page is up (tests).</summary>
        public string ShownTab => shownTab;

        /// <summary>The next (+1) or previous (-1) page, for Q and E. Not while a number is being typed.</summary>
        public void StepTab(int step)
        {
            if (!IsRebinding && !(root.focusController?.focusedElement is VisualElement focused && (focused is TextField || focused.GetFirstAncestorOfType<TextField>() != null)))
            {
                List<string> tabs = Tabs;
                ShowTab(tabs[DMMyLook.Wrap(tabs.IndexOf(shownTab) + step, tabs.Count)]);
            }
        }

        public void ShowTab(string name)
        {
            shownTab = name;
            mic.Stop();
            mic.Watch(name == "voice");
            foreach (string tab in AllTabs)
            {
                VisualElement page = root.Q<VisualElement>($"page-{tab}");
                if (page != null)
                {
                    page.style.display = tab == name ? DisplayStyle.Flex : DisplayStyle.None;
                }
                root.Q<Button>($"tab-{tab}")?.EnableInClassList("tab--selected", tab == name);
            }
            if (name == "controls")
            {
                ShowControls(DMLastInput.IsPad);
            }
            else
            {
                note.ShowFirst(root.Q($"page-{name}"));
            }
        }

        /// <summary>The controls page has two sides: keyboard and mouse, and the gamepad.</summary>
        public void ShowControls(bool pad)
        {
            DMScreenKit.SetVisible(root.Q("keys-options"), !pad);
            DMScreenKit.SetVisible(root.Q("pad-options"), pad);
            root.Q<Button>("controls-keys")?.EnableInClassList("tab--selected", !pad);
            root.Q<Button>("controls-pad")?.EnableInClassList("tab--selected", pad);
            keys.Show(pad);
            if (shownTab == "controls")
            {
                note.ShowFirst(root.Q(pad ? "pad-options" : "keys-options"));
            }
        }

        /// <summary>Fill every field from the saved settings.</summary>
        public void Open()
        {
            DMSettings settings = Settings;

            resolutions.Clear();
            foreach (Resolution r in Screen.resolutions)
            {
                var size = new Vector2Int(r.width, r.height);
                if (!resolutions.Contains(size))
                {
                    resolutions.Add(size);
                }
            }
            var currentSize = new Vector2Int(settings.displaySaved && settings.resolutionWidth > 0 ? settings.resolutionWidth : Screen.width,
                settings.displaySaved && settings.resolutionHeight > 0 ? settings.resolutionHeight : Screen.height);
            if (!resolutions.Contains(currentSize))
            {
                resolutions.Add(currentSize);
            }
            resolutions.Sort((a, b) => b.x != a.x ? b.x.CompareTo(a.x) : b.y.CompareTo(a.y));
            SetChoices(resolution, resolutions.Select(r => $"{r.x} × {r.y}").ToList(), resolutions.IndexOf(currentSize));

            FullScreenMode mode = settings.displaySaved ? settings.windowMode : Screen.fullScreenMode;
            int modeIndex = Array.FindIndex(WindowModes, m => m.Mode == mode);
            SetChoices(windowMode, WindowModes.Select(m => m.Label).ToList(), modeIndex < 0 ? 1 : modeIndex);
            SetChoices(quality, DMGraphicsQuality.Labels, DMGraphicsQuality.IndexOf(settings.quality));
            vSync?.SetValueWithoutNotify(settings.vSync);
            int limitIndex = Array.IndexOf(DMSettings.FrameLimits, settings.frameLimit);
            SetChoices(frameLimit, DMSettings.FrameLimits.Select(f => f == 0 ? DMText.Of("제한 없음") : $"{f} fps").ToList(), limitIndex < 0 ? 0 : limitIndex);

            masterVolume?.SetValueWithoutNotify(Mathf.RoundToInt(settings.masterVolume * 100f));
            musicVolume?.SetValueWithoutNotify(Mathf.RoundToInt(settings.musicVolume * 100f));
            effectsVolume?.SetValueWithoutNotify(Mathf.RoundToInt(settings.effectsVolume * 100f));
            voiceVolume?.SetValueWithoutNotify(Mathf.RoundToInt(settings.voiceVolume * 100f));

            sensitivity?.SetValueWithoutNotify(settings.mouseSensitivity);
            invertY?.SetValueWithoutNotify(settings.invertY);
            padSensitivity?.SetValueWithoutNotify(settings.padSensitivity);
            padInvertY?.SetValueWithoutNotify(settings.padInvertY);
            padDeadZone?.SetValueWithoutNotify(Mathf.RoundToInt(settings.padDeadZone * 100f));
            aimHelp?.SetValueWithoutNotify(settings.aimHelp);
            padRumble?.SetValueWithoutNotify(settings.padRumble);
            padRumbleStrength?.SetValueWithoutNotify(Mathf.RoundToInt(settings.padRumbleStrength * 100f));
            // In the order of DMPadLook.
            SetChoices(padLook, new List<string> { DMText.Of("자동"), "Xbox", "PlayStation" }, (int)settings.padLook);
            ShowControls(DMLastInput.IsPad);

            // In the order of DMVoiceMode.
            SetChoices(voiceMode, new List<string> { DMText.Of("누르고 말하기"), DMText.Of("항상 켜기"), DMText.Of("끄기") }, (int)settings.voiceMode);
            micVolume?.SetValueWithoutNotify(Mathf.RoundToInt(settings.micVolume * 100f));
            mic.Show();

            showRoomBar?.SetValueWithoutNotify(settings.showRoomBar);
            collapseIntensity?.SetValueWithoutNotify(settings.collapseIntensity);
            fieldOfView?.SetValueWithoutNotify(Mathf.RoundToInt(settings.fieldOfView));
            brightness?.SetValueWithoutNotify(Mathf.RoundToInt(settings.brightness * 100f));
            brightnessTry.Show(settings.brightness);
            slowInBackground?.SetValueWithoutNotify(settings.slowInBackground);
            muteInBackground?.SetValueWithoutNotify(settings.muteInBackground);
            sprintToggle?.SetValueWithoutNotify(settings.sprintToggle);
            crouchToggle?.SetValueWithoutNotify(settings.crouchToggle);
            grabToggle?.SetValueWithoutNotify(settings.grabToggle);
            noticeRing?.SetValueWithoutNotify(settings.noticeRing);
            soundCaptions?.SetValueWithoutNotify(settings.soundCaptions);
            List<string> percents = sizes.Select(s => $"{s * 100f:0}%").ToList();
            SetChoices(uiSize, percents, Nearest(settings.uiSize));
            SetChoices(textSize, percents, Nearest(settings.textSize));
            TellSizes();
            screenMargin?.SetValueWithoutNotify(Mathf.RoundToInt(settings.screenMargin * 100f));
            showKeyHints?.SetValueWithoutNotify(settings.showKeyHints);
            highContrast?.SetValueWithoutNotify(settings.highContrast);
            reduceMotion?.SetValueWithoutNotify(settings.reduceMotion);

            List<DMLanguage> languages = DMLanguages.Current.Ready;
            SetChoices(language, languages.ConvertAll(l => l.label), Mathf.Max(0, languages.FindIndex(l => l.code == settings.language)));
        }

        int Nearest(float size) => Mathf.Max(0, sizes.FindIndex(s => Mathf.Abs(s - size) < DMScreenSettings.Current.step * 0.5f));

        /// <summary>Both sizes together have an end: say so when it is reached, or picking a larger text would seem broken.</summary>
        void TellSizes()
        {
            if (sizeNote == null)
            {
                return;
            }
            string most = DMText.With($"둘을 합쳐 {DMScreenSettings.Current.largestTogether * 100f:0}%까지 커집니다.");
            bool held = DMScreenScale.Text < Settings.textSize - 0.001f;
            sizeNote.text = held ? DMText.With($"{most} 지금 화면 크기에서는 글자를 {DMScreenScale.Text * 100f:0}%로 보여 줍니다.") : most;
        }

        static void SetChoices(DropdownField field, List<string> choices, int index)
        {
            if (field == null)
            {
                return;
            }
            field.choices = choices;
            field.SetValueWithoutNotify(choices.Count > 0 ? choices[Mathf.Clamp(index, 0, choices.Count - 1)] : string.Empty);
        }

        void OnWindowMode()
        {
            Settings.windowMode = WindowModes[Mathf.Max(0, windowMode.index)].Mode;
            if (Settings.resolutionWidth <= 0 || Settings.resolutionHeight <= 0)
            {
                // A fixed size to aim at; the live window size changes once the mode does (title bar, task bar).
                Settings.resolutionWidth = Screen.width;
                Settings.resolutionHeight = Screen.height;
            }
            Settings.displaySaved = true;
            Changed();
        }

        void OnResolution(string _)
        {
            if (resolution.index < 0 || resolution.index >= resolutions.Count)
            {
                return;
            }
            Vector2Int size = resolutions[resolution.index];
            Settings.resolutionWidth = size.x;
            Settings.resolutionHeight = size.y;
            if (!Settings.displaySaved)
            {
                Settings.windowMode = Screen.fullScreenMode;
                Settings.displaySaved = true;
            }
            Changed();
        }

        /// <summary>Saves (the screen is closing).</summary>
        public void Close()
        {
            keys.Cancel();
            mic.Stop();
            mic.Watch(false);
            Settings.Save();
            dirty = false;
        }

        void ResetAll()
        {
            keys.Cancel();
            Settings.ResetOptions();
            // The defaults say nothing about the window, which would stay as it is: put it back to the monitor's own size.
            Settings.displaySaved = true;
            Settings.resolutionWidth = Screen.currentResolution.width;
            Settings.resolutionHeight = Screen.currentResolution.height;
            Settings.windowMode = FullScreenMode.FullScreenWindow;
            Changed();
            Open();
        }

        /// <summary>The scene is going away (room dropped, game quitting): keep what was changed.</summary>
        public void Dispose()
        {
            keys.Dispose();
            mic.Stop();
            if (dirty)
            {
                Settings.Save();
                dirty = false;
            }
        }
    }
}
