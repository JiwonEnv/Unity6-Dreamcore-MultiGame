using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Wires the settings layout (UI_Settings.uxml) to <see cref="DMSettings"/>: every change applies at once, closing
    /// saves. Keys are changed by clicking one and pressing the new key (Esc cancels).
    /// </summary>
    public class DMSettingsScreen : IDisposable
    {
        static readonly string[] TabNames = { "graphics", "audio", "controls", "voice", "accessibility", "language" };
        static readonly (string Label, FullScreenMode Mode)[] WindowModes =
        {
            ("전체 화면", FullScreenMode.ExclusiveFullScreen),
            ("테두리 없는 전체 화면", FullScreenMode.FullScreenWindow),
            ("창 모드", FullScreenMode.Windowed),
        };
        static readonly string[] LanguageLabels = { "한국어", "English" };

        readonly VisualElement root;
        readonly DMOptionNote note;
        string shownTab;
        readonly List<Vector2Int> resolutions = new List<Vector2Int>();
        InputActionRebindingExtensions.RebindingOperation rebinding;
        int rebindEndedFrame = -10;
        /// <summary>Something changed since the last save (saved on close, and on scene change or quit if still open).</summary>
        bool dirty;
        /// <summary>The screen is going away: a key change it cancels must not turn the controls back on.</summary>
        bool disposing;
        Label rebindStatus;
        ScrollView bindingList;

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
        DropdownField voiceMode;
        SliderInt micVolume;
        Toggle showRoomBar;
        Slider collapseIntensity;
        Toggle subtitles;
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
        public bool EatsEscape => rebinding != null || Time.frameCount - rebindEndedFrame <= 1;

        public bool IsRebinding => rebinding != null;

        public DMSettingsScreen(VisualElement root)
        {
            this.root = root;
            foreach (string tab in TabNames)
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
            quality = Bind<DropdownField, string>("quality", _ => { Settings.qualityLevel = quality.index; Changed(); });
            vSync = Bind<Toggle, bool>("vsync", v => { Settings.vSync = v; Changed(); });
            frameLimit = Bind<DropdownField, string>("frame-limit", _ => { Settings.frameLimit = DMSettings.FrameLimits[Mathf.Max(0, frameLimit.index)]; Changed(); });

            showRoomBar = Bind<Toggle, bool>("show-room-bar", v => { Settings.showRoomBar = v; Changed(); });
            masterVolume = Bind<SliderInt, int>("master-volume", v => { Settings.masterVolume = v / 100f; Changed(); });
            musicVolume = Bind<SliderInt, int>("music-volume", v => { Settings.musicVolume = v / 100f; Changed(); });
            effectsVolume = Bind<SliderInt, int>("effects-volume", v => { Settings.effectsVolume = v / 100f; Changed(); });
            voiceVolume = Bind<SliderInt, int>("voice-volume", v => { Settings.voiceVolume = v / 100f; Changed(); });

            sensitivity = Bind<Slider, float>("sensitivity", v => { Settings.mouseSensitivity = v; Changed(); });
            invertY = Bind<Toggle, bool>("invert-y", v => { Settings.invertY = v; Changed(); });
            rebindStatus = root.Q<Label>("rebind-status");
            bindingList = root.Q<ScrollView>("bindings");
            Button resetBindings = root.Q<Button>("reset-bindings");
            if (resetBindings != null)
            {
                resetBindings.clicked += ResetBindings;
            }

            voiceMode = Bind<DropdownField, string>("voice-mode", _ => { Settings.voiceMode = (DMVoiceMode)Mathf.Max(0, voiceMode.index); Changed(); });
            micVolume = Bind<SliderInt, int>("mic-volume", v => { Settings.micVolume = v / 100f; Changed(); });

            collapseIntensity = Bind<Slider, float>("collapse-intensity", v => { Settings.collapseIntensity = v; Changed(); });
            subtitles = Bind<Toggle, bool>("subtitles", v => { Settings.subtitles = v; Changed(); });

            for (float size = 1f; size < DMScreenSettings.Current.largest + 0.001f; size += DMScreenSettings.Current.step)
            {
                sizes.Add(size);
            }
            uiSize = Bind<DropdownField, string>("ui-size", _ => { Settings.uiSize = sizes[Mathf.Max(0, uiSize.index)]; Changed(); TellSizes(); });
            textSize = Bind<DropdownField, string>("text-size", _ => { Settings.textSize = sizes[Mathf.Max(0, textSize.index)]; Changed(); TellSizes(); });
            sizeNote = root.Q<Label>("size-note");
            screenMargin = Bind<SliderInt, int>("screen-margin", v => { Settings.screenMargin = v / 100f; Changed(); });
            if (screenMargin != null)
            {
                screenMargin.highValue = Mathf.RoundToInt(DMScreenSettings.Current.largestMargin * 100f);
            }
            safeFrame = root.Q("safe-frame");
            showKeyHints = Bind<Toggle, bool>("show-key-hints", v => { Settings.showKeyHints = v; Changed(); });
            highContrast = Bind<Toggle, bool>("high-contrast", v => { Settings.highContrast = v; Changed(); });
            reduceMotion = Bind<Toggle, bool>("reduce-motion", v => { Settings.reduceMotion = v; Changed(); });

            language = Bind<DropdownField, string>("language", _ => { Settings.language = DMSettings.Languages[Mathf.Max(0, language.index)]; Changed(); });

            Button defaults = root.Q<Button>("defaults");
            if (defaults != null)
            {
                defaults.clicked += ResetAll;
            }
            note = new DMOptionNote(root);
            ShowTab(TabNames[0]);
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

        void Changed()
        {
            dirty = true;
            Settings.Apply();
        }

        /// <summary>Which page is up (tests).</summary>
        public string ShownTab => shownTab;

        /// <summary>The next (+1) or previous (-1) page, for Q and E. Not while a number is being typed.</summary>
        public void StepTab(int step)
        {
            if (rebinding == null && !(root.focusController?.focusedElement is VisualElement focused && (focused is TextField || focused.GetFirstAncestorOfType<TextField>() != null)))
            {
                ShowTab(TabNames[DMMyLook.Wrap(Array.IndexOf(TabNames, shownTab) + step, TabNames.Length)]);
            }
        }

        public void ShowTab(string name)
        {
            shownTab = name;
            foreach (string tab in TabNames)
            {
                VisualElement page = root.Q<VisualElement>($"page-{tab}");
                if (page != null)
                {
                    page.style.display = tab == name ? DisplayStyle.Flex : DisplayStyle.None;
                }
                root.Q<Button>($"tab-{tab}")?.EnableInClassList("tab--selected", tab == name);
            }
            DMScreenKit.SetVisible(safeFrame, name == "accessibility");
            note.ShowFirst(root.Q($"page-{name}"));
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
            SetChoices(quality, QualitySettings.names.ToList(), settings.qualityLevel >= 0 ? settings.qualityLevel : QualitySettings.GetQualityLevel());
            vSync?.SetValueWithoutNotify(settings.vSync);
            int limitIndex = Array.IndexOf(DMSettings.FrameLimits, settings.frameLimit);
            SetChoices(frameLimit, DMSettings.FrameLimits.Select(f => f == 0 ? "제한 없음" : $"{f} fps").ToList(), limitIndex < 0 ? 0 : limitIndex);

            masterVolume?.SetValueWithoutNotify(Mathf.RoundToInt(settings.masterVolume * 100f));
            musicVolume?.SetValueWithoutNotify(Mathf.RoundToInt(settings.musicVolume * 100f));
            effectsVolume?.SetValueWithoutNotify(Mathf.RoundToInt(settings.effectsVolume * 100f));
            voiceVolume?.SetValueWithoutNotify(Mathf.RoundToInt(settings.voiceVolume * 100f));

            sensitivity?.SetValueWithoutNotify(settings.mouseSensitivity);
            invertY?.SetValueWithoutNotify(settings.invertY);
            RefreshBindings();

            // In the order of DMVoiceMode.
            SetChoices(voiceMode, new List<string> { "누르고 말하기", "항상 켜기", "끄기" }, (int)settings.voiceMode);
            micVolume?.SetValueWithoutNotify(Mathf.RoundToInt(settings.micVolume * 100f));

            showRoomBar?.SetValueWithoutNotify(settings.showRoomBar);
            collapseIntensity?.SetValueWithoutNotify(settings.collapseIntensity);
            subtitles?.SetValueWithoutNotify(settings.subtitles);
            List<string> percents = sizes.Select(s => $"{s * 100f:0}%").ToList();
            SetChoices(uiSize, percents, Nearest(settings.uiSize));
            SetChoices(textSize, percents, Nearest(settings.textSize));
            TellSizes();
            screenMargin?.SetValueWithoutNotify(Mathf.RoundToInt(settings.screenMargin * 100f));
            showKeyHints?.SetValueWithoutNotify(settings.showKeyHints);
            highContrast?.SetValueWithoutNotify(settings.highContrast);
            reduceMotion?.SetValueWithoutNotify(settings.reduceMotion);

            int languageIndex = Array.IndexOf(DMSettings.Languages, settings.language);
            SetChoices(language, LanguageLabels.ToList(), languageIndex < 0 ? 0 : languageIndex);
        }

        int Nearest(float size) => Mathf.Max(0, sizes.FindIndex(s => Mathf.Abs(s - size) < DMScreenSettings.Current.step * 0.5f));

        /// <summary>Both sizes together have an end: say so when it is reached, or picking a larger text would seem broken.</summary>
        void TellSizes()
        {
            if (sizeNote == null)
            {
                return;
            }
            string most = $"둘을 합쳐 {DMScreenSettings.Current.largestTogether * 100f:0}%까지 커집니다.";
            bool held = DMScreenScale.Text < Settings.textSize - 0.001f;
            sizeNote.text = held ? $"{most} 지금 화면 크기에서는 글자를 {DMScreenScale.Text * 100f:0}%로 보여 줍니다." : most;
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
            CancelRebind();
            Settings.Save();
            dirty = false;
        }

        void ResetAll()
        {
            CancelRebind();
            Settings.ResetOptions();
            // The defaults say nothing about the window, which would stay as it is: put it back to the monitor's own size.
            Settings.displaySaved = true;
            Settings.resolutionWidth = Screen.currentResolution.width;
            Settings.resolutionHeight = Screen.currentResolution.height;
            Settings.windowMode = FullScreenMode.FullScreenWindow;
            Changed();
            Open();
        }

        // ---- Keys ----

        void RefreshBindings()
        {
            if (bindingList == null)
            {
                return;
            }
            bindingList.Clear();
            foreach (DMControls.Rebindable key in DMControls.Rebindables())
            {
                var row = new VisualElement();
                row.AddToClassList("key-row");
                row.Add(new Label(key.Label));
                var button = new Button { text = DMControls.KeyName(key) };
                button.AddToClassList("button--small");
                DMControls.Rebindable target = key;
                button.clicked += () => StartRebind(target, button);
                row.Add(button);
                bindingList.Add(row);
            }
            if (rebindStatus != null)
            {
                rebindStatus.text = "키를 누르면 바꿀 수 있습니다";
            }
        }

        void StartRebind(DMControls.Rebindable key, Button button)
        {
            if (rebinding != null)
            {
                return;
            }
            bool wasEnabled = DMControls.Map.enabled;
            DMControls.Map.Disable();
            string oldPath = key.Action.bindings[key.BindingIndex].effectivePath;
            button.text = "…";
            if (rebindStatus != null)
            {
                rebindStatus.text = $"{key.Label}: 새 키를 누르세요 (Esc 취소)";
            }
            // While waiting, clicks must not reach tabs or buttons (they would also become the new key).
            root.SetEnabled(false);
            InputActionRebindingExtensions.RebindingOperation operation = key.Action.PerformInteractiveRebinding(key.BindingIndex)
                .WithCancelingThrough("<Keyboard>/escape")
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithControlsExcluding("<Mouse>/scroll")
                .WithControlsExcluding("<Pointer>/position")
                // Synthetic copies of the left button would slip past the rule below and the duplicate check.
                .WithControlsExcluding("<Mouse>/press")
                .WithControlsExcluding("<Mouse>/clickCount")
                .WithControlsExcluding("<Pointer>/press")
                .OnMatchWaitForAnother(0.1f)
                .OnComplete(_ => EndRebind(wasEnabled, key, oldPath))
                .OnCancel(_ => EndRebind(wasEnabled, key, null));
            if (key.Action != DMControls.Grab)
            {
                // The left button is how a menu is clicked; only Grab (its default) may take it.
                operation.WithControlsExcluding("<Mouse>/leftButton");
            }
            rebinding = operation.Start();
        }

        void EndRebind(bool reenable, DMControls.Rebindable key, string oldPath)
        {
            rebinding?.Dispose();
            rebinding = null;
            rebindEndedFrame = Time.frameCount;
            root.SetEnabled(true);
            string note = oldPath != null ? ResolveDuplicate(key, oldPath) : null;
            Settings.bindingOverrides = DMControls.SaveOverrides();
            dirty = true;
            // Only while a doll is reading them (it may have been replaced during the change) and the screen stays.
            if (reenable && !disposing && DMDoll.Local != null)
            {
                DMControls.Map.Enable();
            }
            if (disposing)
            {
                return;
            }
            RefreshBindings();
            if (note != null && rebindStatus != null)
            {
                rebindStatus.text = note;
            }
        }

        const string LeftButton = "<Mouse>/leftButton";

        /// <summary>
        /// One key, one job: if another action already used the new key, it takes over this action's old key. The left
        /// button only ever belongs to Grab, so a swap that would hand it to something else undoes the change instead.
        /// Returns a line for the player, or null when there was no clash.
        /// </summary>
        public static string ResolveDuplicate(DMControls.Rebindable changed, string oldPath)
        {
            string newPath = changed.Action.bindings[changed.BindingIndex].effectivePath;
            if (string.IsNullOrEmpty(newPath) || newPath == oldPath)
            {
                return null;
            }
            foreach (DMControls.Rebindable other in DMControls.Rebindables())
            {
                if (other.Action == changed.Action && other.BindingIndex == changed.BindingIndex)
                {
                    continue;
                }
                if (other.Action.bindings[other.BindingIndex].effectivePath != newPath)
                {
                    continue;
                }
                if (oldPath == LeftButton && other.Action != DMControls.Grab)
                {
                    changed.Action.ApplyBindingOverride(changed.BindingIndex, oldPath);
                    return $"'{other.Label}'이(가) 쓰는 키입니다. 왼쪽 클릭은 잡기 전용이라 서로 바꿀 수 없어요. 그 키를 먼저 바꿔 주세요";
                }
                if (string.IsNullOrEmpty(oldPath))
                {
                    // Nothing to give in exchange: the other action would be left without a key.
                    changed.Action.ApplyBindingOverride(changed.BindingIndex, string.Empty);
                    return $"'{other.Label}'이(가) 쓰는 키입니다. 다른 키를 눌러 주세요";
                }
                other.Action.ApplyBindingOverride(other.BindingIndex, oldPath);
                string oldName = InputControlPath.ToHumanReadableString(oldPath, InputControlPath.HumanReadableStringOptions.OmitDevice);
                return $"같은 키를 쓰던 '{other.Label}'에는 원래 키({oldName})를 넣었습니다";
            }
            return null;
        }

        void CancelRebind()
        {
            rebinding?.Cancel();
        }

        void ResetBindings()
        {
            CancelRebind();
            dirty = true;
            DMControls.Map.RemoveAllBindingOverrides();
            Settings.bindingOverrides = string.Empty;
            Changed();
            RefreshBindings();
        }

        /// <summary>The scene is going away (room dropped, game quitting): keep what was changed.</summary>
        public void Dispose()
        {
            disposing = true;
            CancelRebind();
            rebinding?.Dispose();
            rebinding = null;
            if (dirty)
            {
                Settings.Save();
                dirty = false;
            }
        }
    }
}
