using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace DreamMovers
{
    /// <summary>
    /// The doll's input actions, shared by the local doll and the key settings, with the player's saved rebindings.
    /// Esc is not here: it always opens the pause menu (and cancels a rebinding).
    /// </summary>
    public static class DMControls
    {
        /// <summary>One key the player can change: an action and the binding inside it (WASD is four parts of Move).</summary>
        public struct Rebindable
        {
            public InputAction Action;
            public int BindingIndex;
            public string Label;
        }

        static readonly Dictionary<string, string> ActionLabels = new Dictionary<string, string>
        {
            { "Move", "이동" },
            { "Jump", "점프 · 잡혔을 때 내 자리로" },
            { "Sprint", "달리기" },
            { "Grab", "잡기 (누르고 있기) · 무기 쓰기" },
            { "Rotate", "잡은 물건 돌리기 (누르고 마우스)" },
            { "Talk", "말하기 (누르고 있기)" },
            { "Emote", "몸짓 바퀴 (누르고 있기)" },
            { "People", "참가자 목록 (Esc 화면)" },
            { "Crouch", "웅크리기 (누르고 있기)" },
            { "Pocket1", "주머니 1" },
            { "Pocket2", "주머니 2" },
            { "Pocket3", "주머니 3" },
            { "Pocket4", "주머니 4" },
            { "Drop", "손에 든 것 바닥에 놓기" },
            { "UseFirst", "장비 1 쓰기" },
            { "UseSecond", "장비 2 쓰기" },
            { "Interact", "주머니에 넣기 · 서랍장 숨기 · 나오기 / 대기실에서 꿈 시작 (방장)" },
        };

        static readonly Dictionary<string, string> PartLabels = new Dictionary<string, string>
        {
            { "up", "앞" },
            { "down", "뒤" },
            { "left", "왼쪽" },
            { "right", "오른쪽" },
        };

        static readonly Dictionary<string, string> MouseNames = new Dictionary<string, string>
        {
            { "<Mouse>/leftButton", "마우스 왼쪽" },
            { "<Mouse>/rightButton", "마우스 오른쪽" },
            { "<Mouse>/middleButton", "마우스 휠 단추" },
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
        public static InputAction Look => Map["Look"];
        public static InputAction Jump => Map["Jump"];
        public static InputAction Sprint => Map["Sprint"];
        public static InputAction Grab => Map["Grab"];
        public static InputAction HoldDistance => Map["HoldDistance"];
        public static InputAction Rotate => Map["Rotate"];
        public static InputAction Talk => Map["Talk"];
        public static InputAction Emote => Map["Emote"];
        public static InputAction People => Map["People"];
        public static InputAction Crouch => Map["Crouch"];
        public static InputAction Interact => Map["Interact"];
        public static InputAction UseFirst => Map["UseFirst"];
        public static InputAction UseSecond => Map["UseSecond"];

        public static InputAction Drop => Map["Drop"];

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

        static InputActionMap Build()
        {
            var actions = new InputActionMap("DreamMovers");
            InputAction move = actions.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            actions.AddAction("Look", InputActionType.Value, "<Mouse>/delta");
            actions.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            actions.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            actions.AddAction("Grab", InputActionType.Button, "<Mouse>/leftButton");
            actions.AddAction("HoldDistance", InputActionType.Value, "<Mouse>/scroll/y");
            actions.AddAction("Rotate", InputActionType.Button, "<Keyboard>/r");
            actions.AddAction("Talk", InputActionType.Button, "<Keyboard>/v");
            actions.AddAction("Emote", InputActionType.Button, "<Keyboard>/t");
            // No key at first: the list is on the pause screen. The empty binding is there for the settings screen to fill.
            actions.AddAction("People", InputActionType.Button).AddBinding(string.Empty);
            actions.AddAction("Crouch", InputActionType.Button, "<Keyboard>/leftCtrl");
            actions.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
            actions.AddAction("UseFirst", InputActionType.Button, "<Keyboard>/q");
            actions.AddAction("UseSecond", InputActionType.Button, "<Keyboard>/f");
            for (int i = 0; i < PocketKeys; i++)
            {
                actions.AddAction(PocketNames[i], InputActionType.Button, $"<Keyboard>/{i + 1}");
            }
            actions.AddAction("Drop", InputActionType.Button, "<Keyboard>/g");
            return actions;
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

        /// <summary>Every key the settings screen lists, in order.</summary>
        public static List<Rebindable> Rebindables()
        {
            var list = new List<Rebindable>();
            foreach (KeyValuePair<string, string> entry in ActionLabels)
            {
                InputAction action = Map[entry.Key];
                for (int i = 0; i < action.bindings.Count; ++i)
                {
                    InputBinding binding = action.bindings[i];
                    if (binding.isComposite)
                    {
                        continue;
                    }
                    string label = entry.Value;
                    if (binding.isPartOfComposite && PartLabels.TryGetValue(binding.name.ToLowerInvariant(), out string part))
                    {
                        label = $"{entry.Value} {part}";
                    }
                    list.Add(new Rebindable { Action = action, BindingIndex = i, Label = label });
                }
            }
            return list;
        }

        public static string KeyName(Rebindable key) => KeyName(key.Action, key.BindingIndex);

        /// <summary>The key as players call it: mouse buttons in Korean instead of "LMB".</summary>
        public static string KeyName(InputAction action, int binding = 0)
        {
            string path = action.bindings[binding].effectivePath;
            if (string.IsNullOrEmpty(path))
            {
                return "없음";
            }
            if (MouseNames.TryGetValue(path, out string name) || KeyNames.TryGetValue(path, out name))
            {
                return name;
            }
            name = action.GetBindingDisplayString(binding);
            KeyNames[path] = name;
            return name;
        }

        /// <summary>The walking key to a side, as players call it (-1 left, 1 right).</summary>
        public static string SideKeyName(int side)
        {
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

        /// <summary>One line per key, for the pause menu's key list.</summary>
        public static string Summary()
        {
            var lines = new List<string>();
            foreach (Rebindable key in Rebindables())
            {
                lines.Add($"{key.Label}: {KeyName(key)}");
            }
            lines.Add("시점: 마우스 · 주머니 넘기기 · 실 거리: 휠 · 일시정지: Esc");
            return string.Join("\n", lines);
        }
    }
}
