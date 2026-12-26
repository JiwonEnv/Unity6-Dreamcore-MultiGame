using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The list on the controls page of the settings: every key, or every button of the gamepad, and changing one by
    /// choosing it and pressing the new one. Saves nothing itself; the page is told that something changed.
    /// </summary>
    public class DMKeyList
    {
        const string LeftButton = "<Mouse>/leftButton";
        /// <summary>Whoever does nothing gets the old key back.</summary>
        const float PatienceSeconds = 8f;

        readonly VisualElement root;
        readonly VisualElement list;
        readonly Label status;
        readonly Action changed;
        InputActionRebindingExtensions.RebindingOperation rebinding;
        int endedFrame = -10;
        bool pad;
        /// <summary>The screen is going away: a change it cancels must not turn the controls back on.</summary>
        bool disposing;

        public DMKeyList(VisualElement root, Action changed)
        {
            this.root = root;
            this.changed = changed;
            list = root.Q("bindings");
            status = root.Q<Label>("rebind-status");
            DMScreenKit.OnClick(root, "reset-bindings", ResetAll);
        }

        public bool IsRebinding => rebinding != null;

        /// <summary>Esc belongs to a key change in progress, or to the one that just ended.</summary>
        public bool EatsEscape => rebinding != null || Time.frameCount - endedFrame <= 1;

        /// <summary>The keys, or the gamepad's buttons.</summary>
        public void Show(bool ofPad)
        {
            Cancel();
            pad = ofPad;
            Fill();
        }

        public void Fill()
        {
            if (list == null)
            {
                return;
            }
            list.Clear();
            foreach (DMControls.Rebindable key in DMControls.Rebindables(pad))
            {
                var row = new VisualElement();
                row.AddToClassList("key-row");
                row.EnableInClassList("key-row--pad", pad);
                row.Add(new Label(key.Label));
                var button = new Button { text = DMControls.KeyName(key) };
                button.AddToClassList("button--small");
                DMControls.Rebindable target = key;
                button.clicked += () => StartRebind(target, button);
                row.Add(button);
                list.Add(row);
            }
            Tell(pad ? DMText.Of("버튼을 고르면 바꿀 수 있습니다") : DMText.Of("키를 누르면 바꿀 수 있습니다"));
        }

        void Tell(string words)
        {
            if (status != null)
            {
                status.text = words;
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
            Tell(key.IsPad ? DMText.With($"{key.Label}: 새 버튼을 누르세요 ({DMPadGlyphs.Of("<Gamepad>/start")} 취소)") : DMText.With($"{key.Label}: 새 키를 누르세요 (Esc 취소)"));
            // While waiting, clicks must not reach tabs or buttons (they would also become the new key).
            root.SetEnabled(false);
            InputActionRebindingExtensions.RebindingOperation operation = key.Action.PerformInteractiveRebinding(key.BindingIndex)
                .OnMatchWaitForAnother(0.1f)
                .WithTimeout(PatienceSeconds)
                .OnComplete(_ => EndRebind(wasEnabled, key, oldPath))
                .OnCancel(_ => EndRebind(wasEnabled, key, null));
            rebinding = (key.IsPad ? OnlyButtons(operation) : OnlyKeys(operation, key.Action == DMControls.Grab)).Start();
        }

        static InputActionRebindingExtensions.RebindingOperation OnlyButtons(InputActionRebindingExtensions.RebindingOperation operation) => operation
            .WithControlsHavingToMatchPath("<Gamepad>")
            // Opens the menu, always.
            .WithCancelingThrough("<Gamepad>/start")
            .WithControlsExcluding("<Gamepad>/start")
            .WithControlsExcluding("<Gamepad>/leftStick")
            .WithControlsExcluding("<Gamepad>/leftStick/*")
            .WithControlsExcluding("<Gamepad>/rightStick")
            .WithControlsExcluding("<Gamepad>/rightStick/*")
            .WithControlsExcluding("<Gamepad>/dpad")
            .WithControlsExcluding("<Gamepad>/dpad/x")
            .WithControlsExcluding("<Gamepad>/dpad/y")
            // Second names some makes have for the triggers, and buttons only they have.
            .WithControlsExcluding("<Gamepad>/leftTriggerButton")
            .WithControlsExcluding("<Gamepad>/rightTriggerButton")
            .WithControlsExcluding("<Gamepad>/systemButton")
            .WithControlsExcluding("<Gamepad>/touchpadButton");

        static InputActionRebindingExtensions.RebindingOperation OnlyKeys(InputActionRebindingExtensions.RebindingOperation operation, bool forGrab)
        {
            operation.WithCancelingThrough("<Keyboard>/escape")
                .WithControlsExcluding("<Gamepad>")
                .WithControlsExcluding("<Gamepad>/*")
                .WithControlsExcluding("<Gamepad>/*/*")
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithControlsExcluding("<Mouse>/scroll")
                .WithControlsExcluding("<Pointer>/position")
                // Synthetic copies of the left button would slip past the rule below and the duplicate check.
                .WithControlsExcluding("<Mouse>/press")
                .WithControlsExcluding("<Mouse>/clickCount")
                .WithControlsExcluding("<Pointer>/press");
            // The left button is how a menu is clicked; only Grab (its default) may take it.
            return forGrab ? operation : operation.WithControlsExcluding(LeftButton);
        }

        void EndRebind(bool reenable, DMControls.Rebindable key, string oldPath)
        {
            rebinding?.Dispose();
            rebinding = null;
            endedFrame = Time.frameCount;
            root.SetEnabled(true);
            string note = oldPath != null ? ResolveDuplicate(key, oldPath) : null;
            Keep();
            // Only while a doll is reading them (it may have been replaced during the change) and the screen stays.
            if (reenable && !disposing && DMDoll.Local != null)
            {
                DMControls.Map.Enable();
            }
            if (disposing)
            {
                return;
            }
            Fill();
            if (note != null)
            {
                Tell(note);
            }
        }

        void Keep()
        {
            DMSettings.Current.bindingOverrides = DMControls.SaveOverrides();
            changed();
            DMKeyText.Refresh();
        }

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
            foreach (DMControls.Rebindable other in DMControls.Rebindables(changed.IsPad))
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
                    return DMText.With($"'{other.Label}'이(가) 쓰는 키입니다. 왼쪽 클릭은 잡기 전용이라 서로 바꿀 수 없어요. 그 키를 먼저 바꿔 주세요");
                }
                if (string.IsNullOrEmpty(oldPath))
                {
                    // Nothing to give in exchange: the other action would be left without a key.
                    changed.Action.ApplyBindingOverride(changed.BindingIndex, string.Empty);
                    return DMText.With($"'{other.Label}'이(가) 쓰는 키입니다. 다른 키를 눌러 주세요");
                }
                other.Action.ApplyBindingOverride(other.BindingIndex, oldPath);
                return DMText.With($"같은 {(changed.IsPad ? "버튼" : "키")}을(를) 쓰던 '{other.Label}'에는 원래 쓰던 {DMControls.KeyName(other)}을(를) 넣었습니다");
            }
            return null;
        }

        /// <summary>A change still waiting for its key is given up.</summary>
        public void Cancel() => rebinding?.Cancel();

        void ResetAll()
        {
            Cancel();
            DMControls.ResetBindings(pad);
            Keep();
            Fill();
        }

        public void Dispose()
        {
            disposing = true;
            Cancel();
            rebinding?.Dispose();
            rebinding = null;
        }
    }
}
