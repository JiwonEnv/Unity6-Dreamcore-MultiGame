using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace DreamMovers
{
    /// <summary>
    /// The doll's input actions, shared by the local doll and the key settings, with the player's saved rebindings.
    /// Every action has its key and its gamepad button side by side, told apart by their group; Pad/ has what a gamepad
    /// does otherwise. Esc is not here: it always opens the pause menu (and cancels a rebinding).
    /// </summary>
    public static class DMControls
    {
        /// <summary>One key the player can change: an action and the binding inside it (WASD is four parts of Move).</summary>
        public struct Rebindable
        {
            public InputAction Action;
            public int BindingIndex;
            public string Label;

            /// <summary>A button of the gamepad.</summary>
            public bool IsPad => Action.bindings[BindingIndex].groups == PadGroup;
        }

        const string KeyGroup = "Keyboard";
        const string PadGroup = "Gamepad";

        static readonly Dictionary<string, string> ActionLabels = new Dictionary<string, string>
        {
            { "Move", DMText.Of("이동") },
            { "Jump", DMText.Of("점프 · 잡혔을 때 내 자리로") },
            { "Sprint", DMText.Of("달리기") },
            { "Grab", DMText.Of("잡기 (누르고 있기) · 무기 쓰기") },
            { "Rotate", DMText.Of("잡은 물건 돌리기 (누르고 있기)") },
            { "Throw", DMText.Of("잡은 물건 던지기 (누를수록 세게)") },
            { "Point", DMText.Of("친구에게 가리키기") },
            { "Talk", DMText.Of("말하기 (누르고 있기)") },
            { "Emote", DMText.Of("몸짓 바퀴 (누르고 있기)") },
            { "Say", DMText.Of("빠른 말 바퀴 (누르고 있기)") },
            { "People", DMText.Of("참가자 목록 (Esc 화면)") },
            { "Crouch", DMText.Of("웅크리기 (누르고 있기)") },
            { "Pocket1", DMText.Of("주머니 1") },
            { "Pocket2", DMText.Of("주머니 2") },
            { "Pocket3", DMText.Of("주머니 3") },
            { "Pocket4", DMText.Of("주머니 4") },
            { "SlotBack", DMText.Of("주머니 앞 칸 · 실 짧게") },
            { "SlotNext", DMText.Of("주머니 다음 칸 · 실 길게") },
            { "Drop", DMText.Of("손에 든 것 바닥에 놓기") },
            { "UseFirst", DMText.Of("장비 1 쓰기") },
            { "UseSecond", DMText.Of("장비 2 쓰기") },
            { "Interact", DMText.Of("주머니에 넣기 · 서랍장 숨기 · 나오기 / 대기실에서 꿈 시작 (방장)") },
        };

        static readonly Dictionary<string, string> PartLabels = new Dictionary<string, string>
        {
            { "up", DMText.Of("앞") },
            { "down", DMText.Of("뒤") },
            { "left", DMText.Of("왼쪽") },
            { "right", DMText.Of("오른쪽") },
        };

        static readonly Dictionary<string, string> MouseNames = new Dictionary<string, string>
        {
            { "<Mouse>/leftButton", DMText.Of("마우스 왼쪽") },
            { "<Mouse>/rightButton", DMText.Of("마우스 오른쪽") },
            { "<Mouse>/middleButton", DMText.Of("마우스 휠 단추") },
        };

        /// <summary>Key names by path. Asking the input system takes a tenth of a millisecond or more each time.</summary>
        static readonly Dictionary<string, string> KeyNames = new Dictionary<string, string>();

        static InputActionMap map;

        public static InputActionMap Map
        {
            get
            {
                if (map == null)
                {
                    map = Build();
                    // Another keyboard, or another language on it, may call its keys something else.
                    InputSystem.onDeviceChange -= ForgetKeyNames;
                    InputSystem.onDeviceChange += ForgetKeyNames;
                    LoadOverrides(DMSettings.Current.bindingOverrides);
                    LearnKeyNames();
                }
                return map;
            }
        }

        public static InputAction Move => Map["Move"];
        /// <summary>The mouse, in pixels. The stick is an angle a second instead: <see cref="LookStick"/>.</summary>
        public static InputAction Look => Map["Look"];
        public static InputAction LookStick => Map["LookStick"];
        public static InputAction Jump => Map["Jump"];
        public static InputAction Sprint => Map["Sprint"];
        public static InputAction Grab => Map["Grab"];
        public static InputAction HoldDistance => Map["HoldDistance"];
        public static InputAction Rotate => Map["Rotate"];
        public static InputAction Throw => Map["Throw"];
        public static InputAction Point => Map["Point"];
        public static InputAction Talk => Map["Talk"];
        public static InputAction Emote => Map["Emote"];
        public static InputAction Say => Map["Say"];
        public static InputAction People => Map["People"];
        public static InputAction Crouch => Map["Crouch"];
        public static InputAction Interact => Map["Interact"];
        public static InputAction UseFirst => Map["UseFirst"];
        public static InputAction UseSecond => Map["UseSecond"];

        public static InputAction Drop => Map["Drop"];

        /// <summary>What the wheel does, on a gamepad: along the pocket, or the length of the thread.</summary>
        public static InputAction SlotBack => Map["SlotBack"];
        public static InputAction SlotNext => Map["SlotNext"];

        /// <summary>For whoever waits, caught: the doll switched everything off when it went.</summary>
        public static void EnableForWaiting()
        {
            if (Look.enabled)
            {
                return;
            }
            Look.Enable();
            LookStick.Enable();
            Move.Enable();
            Jump.Enable();
            SlotBack.Enable();
            SlotNext.Enable();
            Say.Enable();
            Emote.Enable();
            Crouch.Enable();
        }

        public const int PocketKeys = 4;
        static readonly string[] PocketNames = { "Pocket1", "Pocket2", "Pocket3", "Pocket4" };

        /// <summary>The key of a pocket slot (0 is the first), or null: there are more slots than keys.</summary>
        public static InputAction Pocket(int slot) => slot < PocketKeys ? Map[PocketNames[slot]] : null;

        /// <summary>All of them with the first screen: the first few take long enough to stop the picture when a dream begins.</summary>
        static void LearnKeyNames()
        {
            foreach (Rebindable key in Rebindables())
            {
                KeyName(key);
            }
        }

        static void ForgetKeyNames(InputDevice device, InputDeviceChange change) => KeyNames.Clear();

        /// <summary>All actions with their first keys and buttons. Public so a test can build them as the next start of the game does.</summary>
        public static InputActionMap Build()
        {
            var actions = new InputActionMap("DreamMovers");
            InputAction move = actions.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w", KeyGroup).With("Down", "<Keyboard>/s", KeyGroup)
                .With("Left", "<Keyboard>/a", KeyGroup).With("Right", "<Keyboard>/d", KeyGroup);
            move.AddBinding("<Gamepad>/leftStick", groups: PadGroup);
            actions.AddAction("Look", InputActionType.Value).AddBinding("<Mouse>/delta", groups: KeyGroup);
            actions.AddAction("LookStick", InputActionType.Value).AddBinding("<Gamepad>/rightStick", groups: PadGroup);
            actions.AddAction("HoldDistance", InputActionType.Value).AddBinding("<Mouse>/scroll/y", groups: KeyGroup);
            Button(actions, "Jump", "<Keyboard>/space", "buttonSouth");
            Button(actions, "Sprint", "<Keyboard>/leftShift", "leftStickPress");
            Button(actions, "Grab", "<Mouse>/leftButton", "rightTrigger");
            Button(actions, "Rotate", "<Keyboard>/r", "leftTrigger");
            Button(actions, "Throw", "<Mouse>/rightButton", "dpad/down");
            // A gamepad has no button left: the one that turns things, while there is nothing to turn (DMDollControls).
            Button(actions, "Point", "<Mouse>/middleButton", null);
            Button(actions, "Talk", "<Keyboard>/v", "rightStickPress");
            Button(actions, "Emote", "<Keyboard>/t", "dpad/up");
            // On a gamepad the shoulder buttons lead there from the wheel of emotes.
            Button(actions, "Say", "<Keyboard>/c", null);
            // No key at first: the list is on the pause screen. The empty binding is there for the settings screen to fill.
            Button(actions, "People", string.Empty, "select");
            Button(actions, "Crouch", "<Keyboard>/leftCtrl", "buttonEast");
            Button(actions, "Interact", "<Keyboard>/e", "buttonWest");
            Button(actions, "UseFirst", "<Keyboard>/q", "dpad/left");
            Button(actions, "UseSecond", "<Keyboard>/f", "dpad/right");
            for (int i = 0; i < PocketKeys; i++)
            {
                Button(actions, PocketNames[i], $"<Keyboard>/{i + 1}", null);
            }
            Button(actions, "SlotBack", null, "leftShoulder");
            Button(actions, "SlotNext", null, "rightShoulder");
            Button(actions, "Drop", "<Keyboard>/g", "buttonNorth");
            NameBindings(actions);
            return actions;
        }

        /// <param name="key">Null: the keyboard does this another way. Empty: it can be given a key.</param>
        /// <param name="button">Null: the gamepad does this another way.</param>
        static void Button(InputActionMap actions, string name, string key, string button)
        {
            InputAction action = actions.AddAction(name, InputActionType.Button);
            if (key != null)
            {
                action.AddBinding(key, groups: KeyGroup);
            }
            if (button != null)
            {
                action.AddBinding("<Gamepad>/" + button, groups: PadGroup);
            }
        }

        /// <summary>
        /// Saved changes find their binding by its id. One made in code gets another at every start, so each gets one here
        /// that follows from what it is: the action, the device and the part.
        /// </summary>
        static void NameBindings(InputActionMap actions)
        {
            using var md5 = System.Security.Cryptography.MD5.Create();
            foreach (InputAction action in actions.actions)
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    InputBinding binding = action.bindings[i];
                    string what = $"{action.name}/{binding.groups}/{binding.name}";
                    binding.id = new System.Guid(md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(what)));
                    action.ChangeBinding(i).To(binding);
                }
            }
        }

        public static void LoadOverrides(string json)
        {
            if (map == null)
            {
                // Built (with these overrides) the first time something asks for it.
                return;
            }
            map.RemoveAllBindingOverrides();
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    map.LoadBindingOverridesFromJson(json);
                }
                catch (System.Exception e)
                {
                    UnityEngine.Debug.LogWarning($"[DreamMovers] saved key bindings could not be read, using defaults: {e.Message}");
                    map.RemoveAllBindingOverrides();
                }
            }
        }

        public static string SaveOverrides() => Map.SaveBindingOverridesAsJson();

        /// <summary>Every key the settings screen lists, in order; with pad, every button. The sticks stay what they are.</summary>
        public static List<Rebindable> Rebindables(bool pad = false)
        {
            var list = new List<Rebindable>();
            foreach (KeyValuePair<string, string> entry in ActionLabels)
            {
                InputAction action = Map[entry.Key];
                for (int i = 0; i < action.bindings.Count; ++i)
                {
                    InputBinding binding = action.bindings[i];
                    if (binding.isComposite || (binding.groups == PadGroup) != pad || (pad && action == Move))
                    {
                        continue;
                    }
                    string label = LabelOf(action, pad) ?? entry.Value;
                    if (binding.isPartOfComposite && PartLabels.TryGetValue(binding.name.ToLowerInvariant(), out string part))
                    {
                        label = $"{label} {part}";
                    }
                    list.Add(new Rebindable { Action = action, BindingIndex = i, Label = label });
                }
            }
            return list;
        }

        /// <summary>For an action that works another way on this device or by the player's choice; otherwise null.</summary>
        static string LabelOf(InputAction action, bool pad)
        {
            DMSettings player = DMSettings.Current;
            if (action == Crouch && (pad || player.crouchToggle))
            {
                return DMText.Of("웅크리기 (켜고 끄기)");
            }
            if (action == Sprint && !pad && player.sprintToggle)
            {
                return DMText.Of("달리기 (켜고 끄기)");
            }
            if (action == Grab && player.grabToggle)
            {
                return DMText.Of("잡기 (켜고 끄기) · 무기 쓰기");
            }
            if (pad && action == Emote)
            {
                return DMText.Of("몸짓 · 빠른 말 바퀴 (누르고 있기)");
            }
            return pad && action == Rotate ? DMText.Of("친구에게 가리키기 · 잡은 물건 돌리기") : null;
        }

        /// <summary>The first keys again, or the first buttons; the other device keeps its own.</summary>
        public static void ResetBindings(bool pad)
        {
            foreach (Rebindable key in Rebindables(pad))
            {
                key.Action.RemoveBindingOverride(key.BindingIndex);
            }
        }

        public static string KeyName(Rebindable key) => KeyName(key.Action, key.BindingIndex);

        /// <summary>The key for this on the device in use, as players call it, or the picture of the button; empty when that device has none.</summary>
        public static string KeyName(InputAction action)
        {
            string group = DMLastInput.IsPad ? PadGroup : KeyGroup;
            for (int i = 0; i < action.bindings.Count; i++)
            {
                if (action.bindings[i].groups == group && !action.bindings[i].isComposite)
                {
                    return KeyName(action, i);
                }
            }
            return string.Empty;
        }

        /// <summary>Mouse buttons in Korean instead of "LMB", gamepad buttons as pictures.</summary>
        static string KeyName(InputAction action, int binding)
        {
            string path = action.bindings[binding].effectivePath;
            if (string.IsNullOrEmpty(path))
            {
                return DMText.Of("없음");
            }
            if (action.bindings[binding].groups == PadGroup)
            {
                return DMPadGlyphs.Of(path);
            }
            if (MouseNames.TryGetValue(path, out string name) || KeyNames.TryGetValue(path, out name))
            {
                return name;
            }
            name = action.GetBindingDisplayString(binding);
            KeyNames[path] = name;
            return name;
        }

        /// <summary>What turns the view: "마우스", or the picture of the stick.</summary>
        public static string LookName => DMLastInput.IsPad ? KeyName(LookStick) : DMText.Of("마우스");

        /// <summary>What goes along the pocket: "휠", or the two buttons.</summary>
        public static string AlongName => DMLastInput.IsPad ? KeyName(SlotBack) + KeyName(SlotNext) : DMText.Of("휠");

        /// <summary>The key to a side while watching friends, as players call it (-1 left, 1 right).</summary>
        public static string SideKeyName(int side)
        {
            if (DMLastInput.IsPad)
            {
                return KeyName(side < 0 ? SlotBack : SlotNext);
            }
            string part = side < 0 ? "left" : "right";
            for (int i = 0; i < Move.bindings.Count; i++)
            {
                if (Move.bindings[i].isPartOfComposite && Move.bindings[i].name.ToLowerInvariant() == part)
                {
                    return KeyName(Move, i);
                }
            }
            return string.Empty;
        }

        /// <summary>One line per key of the device in use, for the pause menu's key list.</summary>
        public static string Summary()
        {
            var lines = new List<string>();
            if (DMLastInput.IsPad)
            {
                lines.Add(DMText.With($"이동: {KeyName(Move)}"));
            }
            foreach (Rebindable key in Rebindables(DMLastInput.IsPad))
            {
                lines.Add($"{key.Label}: {KeyName(key)}");
            }
            lines.Add(DMLastInput.IsPad ? DMText.With($"시점: {LookName}  ·  일시정지: {DMMenuKeys.PauseName}") : DMText.Of("시점: 마우스 · 주머니 넘기기 · 실 거리: 휠 · 일시정지: Esc"));
            return string.Join("\n", lines);
        }
    }
}
