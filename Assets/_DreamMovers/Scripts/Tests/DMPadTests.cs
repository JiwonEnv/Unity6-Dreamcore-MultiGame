using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DreamMovers.Tests
{
    /// <summary>The gamepad: every action has a button, changes are still there at the next start, and what a thumb does otherwise than a finger.</summary>
    public class DMPadTests
    {
        Gamepad pad;
        InputSettings.BackgroundBehavior background;
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode editor;
#endif

        [SetUp]
        public void SetUp()
        {
            DMSettings.PathOverride = System.IO.Path.Combine(Application.temporaryCachePath, "dm_pad_test.json");
            DMSettings.Reload();
            DMSettings.Current.Apply();
            background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            DMLastInput.Use(false);
        }

        [TearDown]
        public void TearDown()
        {
            if (pad != null)
            {
                InputSystem.RemoveDevice(pad);
                pad = null;
            }
            InputSystem.settings.backgroundBehavior = background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
#endif
            DMControls.Map.RemoveAllBindingOverrides();
            DMControls.Map.Disable();
            DMLastInput.Use(false);
            System.IO.File.Delete(DMSettings.PathOverride);
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        [Test]
        public void EveryButtonHasOneJobAndAPicture()
        {
            List<DMControls.Rebindable> buttons = DMControls.Rebindables(true);
            List<string> paths = buttons.Select(b => b.Action.bindings[b.BindingIndex].effectivePath).ToList();
            CollectionAssert.AllItemsAreUnique(paths);
            CollectionAssert.DoesNotContain(paths, "<Gamepad>/start", "that one opens the menu");
            foreach (DMControls.Rebindable button in buttons)
            {
                StringAssert.StartsWith("<font", DMControls.KeyName(button), button.Label);
            }
            // What the keyboard can, the gamepad can too (going along the pocket instead of a key for each slot).
            List<string> padActions = buttons.Select(b => b.Action.name).ToList();
            foreach (DMControls.Rebindable key in DMControls.Rebindables())
            {
                // Pointing is on the button that turns things (DMDollControls), things to say are a page of the wheel of emotes (DMWheel).
                if (key.Action != DMControls.Move && key.Action != DMControls.Point && key.Action != DMControls.Say && !key.Action.name.StartsWith("Pocket"))
                {
                    CollectionAssert.Contains(padActions, key.Action.name);
                }
            }
        }

        [Test]
        public void ChangedKeysAreStillThereAtTheNextStart()
        {
            DMControls.Rebindable jump = DMControls.Rebindables(true).Find(k => k.Action == DMControls.Jump);
            jump.Action.ApplyBindingOverride(jump.BindingIndex, "<Gamepad>/leftTrigger");
            DMControls.Jump.ApplyBindingOverride(0, "<Keyboard>/f");
            Assert.IsNotNull(DMKeyList.ResolveDuplicate(jump, "<Gamepad>/buttonSouth"), "that turned held things");
            Assert.AreEqual("<Gamepad>/buttonSouth", DMControls.Rotate.bindings[1].effectivePath, "it takes the old one");
            string saved = DMControls.SaveOverrides();

            InputActionMap next = DMControls.Build();
            next.LoadBindingOverridesFromJson(saved);
            Assert.AreEqual("<Keyboard>/f", next["Jump"].bindings[0].effectivePath);
            Assert.AreEqual("<Gamepad>/leftTrigger", next["Jump"].bindings[1].effectivePath);

            DMControls.ResetBindings(true);
            Assert.AreEqual("<Gamepad>/buttonSouth", DMControls.Jump.bindings[1].effectivePath);
            Assert.AreEqual("<Keyboard>/f", DMControls.Jump.bindings[0].effectivePath, "the keys are another list");
        }

        [Test]
        public void AStickPointsStraightAtASlot()
        {
            var pick = new DMWheelPick();
            pick.Point(new Vector2(0.2f, 0.1f));
            Assert.AreEqual(-1, pick.Slot(8), "a thumb resting on it");
            pick.Point(new Vector2(0.9f, 0f));
            Assert.AreEqual(2, pick.Slot(8));
            pick.Point(new Vector2(0f, -0.9f));
            Assert.AreEqual(4, pick.Slot(8), "at once, however far round");
            pick.Point(Vector2.zero);
            Assert.AreEqual(4, pick.Slot(8), "stays while the thumbs come off");
        }

        [UnityTest]
        public IEnumerator TheHintsFollowWhatIsTouched()
        {
            var words = new Label("닫기 ({back})");
            var root = new VisualElement();
            root.Add(words);
            DMKeyText.Add(root);
            Assert.AreEqual("닫기 (Esc)", words.text);
            Assert.AreEqual("E", DMControls.KeyName(DMControls.Interact));

            pad = InputSystem.AddDevice<Gamepad>();
            yield return Hold(new GamepadState { leftStick = new Vector2(0.2f, 0f) });
            Assert.IsFalse(DMLastInput.IsPad, "a stick that does not rest quite in the middle");
            yield return Hold(new GamepadState(GamepadButton.West));
            Assert.IsTrue(DMLastInput.IsPad);
            StringAssert.Contains(DMPadGlyphs.Named("x_buttonWest"), DMControls.KeyName(DMControls.Interact));
            StringAssert.Contains(DMPadGlyphs.Named("x_buttonEast"), DMKeyText.Fill("닫기 ({back})"));
            DMSettings.Current.padLook = DMPadLook.PlayStation;
            StringAssert.Contains(DMPadGlyphs.Named("p_buttonWest"), DMControls.KeyName(DMControls.Interact));

            int lost = 0;
            void Count() => lost++;
            DMLastInput.PadLost += Count;
            InputSystem.RemoveDevice(pad);
            pad = null;
            DMLastInput.PadLost -= Count;
            Assert.AreEqual(1, lost);
            Assert.IsFalse(DMLastInput.IsPad);
        }

        [UnityTest]
        public IEnumerator AThumbNeedNotHoldAnythingDown()
        {
            DMControls.Map.Enable();
            pad = InputSystem.AddDevice<Gamepad>();
            var moves = new DMPadMoves();
            moves.Begin(false);
            var forward = new Vector2(0f, 1f);

            yield return Hold(new GamepadState(GamepadButton.LeftStick) { leftStick = forward });
            Assert.IsTrue(Step(moves).Sprint, "clicked once");
            yield return Hold(new GamepadState { leftStick = forward });
            Assert.IsTrue(Step(moves).Sprint, "and it goes on");
            yield return Hold(new GamepadState());
            Assert.IsFalse(Step(moves).Sprint, "until the stick comes back");
            yield return Hold(new GamepadState { leftStick = forward });
            Assert.IsFalse(Step(moves).Sprint);

            yield return Hold(new GamepadState(GamepadButton.East));
            Assert.IsTrue(Step(moves).Crouch);
            yield return Hold(new GamepadState());
            Assert.IsTrue(Step(moves).Crouch, "stays low");
            yield return Hold(new GamepadState(GamepadButton.East));
            Assert.IsFalse(Step(moves).Crouch, "until pressed again");

            yield return Hold(new GamepadState(GamepadButton.RightShoulder));
            Assert.AreEqual(1, Step(moves).Turn);
            yield return null;
            Assert.AreEqual(0, Step(moves).Turn, "one at a time");
            yield return new WaitForSecondsRealtime(DMPadSettings.Current.repeatAfter + 0.05f);
            Assert.AreEqual(1, Step(moves).Turn, "held, it goes on");
            yield return Hold(new GamepadState(GamepadButton.LeftShoulder));
            Assert.AreEqual(-1, Step(moves).Turn);
        }

        [UnityTest]
        public IEnumerator ALittlePushTurnsMuchLess()
        {
            DMControls.Map.Enable();
            pad = InputSystem.AddDevice<Gamepad>();
            DMSettings.Current.padDeadZone = 0.2f;
            DMSettings.Current.Apply();
            yield return Hold(new GamepadState { rightStick = new Vector2(0.15f, 0f) });
            Assert.AreEqual(Vector2.zero, DMLookInput.Stick(), "inside of what counts as nothing");
            yield return Hold(new GamepadState { rightStick = new Vector2(1f, 0f) });
            float full = DMLookInput.Stick().x / Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            Assert.AreEqual(DMPadSettings.Current.turnSpeed.x, full, 1f);
            yield return Hold(new GamepadState { rightStick = new Vector2(0.5f, 0f) });
            float half = DMLookInput.Stick().x / Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            Assert.Greater(half, 0f);
            Assert.Less(half, full * 0.35f);
            DMSettings.Current.padInvertY = true;
            yield return Hold(new GamepadState { rightStick = new Vector2(0f, 1f) });
            Assert.Less(DMLookInput.Stick().y, 0f);
        }

        /// <summary>Held from now on; the frame it returns in is the one it was pressed in.</summary>
        IEnumerator Hold(GamepadState state)
        {
            InputSystem.QueueStateEvent(pad, state);
            yield return null;
        }

        static DMDollInput Step(DMPadMoves moves)
        {
            var input = new DMDollInput { Move = DMControls.Move.ReadValue<Vector2>() };
            moves.Step(ref input);
            return input;
        }
    }
}
