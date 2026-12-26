using NUnit.Framework;
using UnityEngine;

namespace DreamMovers.Tests
{
    /// <summary>Playing without holding keys down: grab, sprint and crouch pressed once.</summary>
    public class DMLatchedKeysTests
    {
        static DMDollInput Hand(DMLatchedGrab grab, bool pressed = false, bool released = false, bool tool = false, bool holds = false, bool cancelled = false)
        {
            var input = new DMDollInput { GrabPressed = pressed, GrabReleased = released, GrabCancelled = cancelled };
            grab.Step(ref input, tool, holds);
            return input;
        }

        [Test]
        public void PressedOnceItHoldsPressedAgainItLetsGo()
        {
            var grab = new DMLatchedGrab();
            Assert.IsTrue(Hand(grab, pressed: true).GrabPressed);
            Assert.IsFalse(Hand(grab, released: true).GrabReleased, "the button comes up before the server answered");
            Assert.IsFalse(Hand(grab, holds: true).GrabReleased, "it goes on");
            DMDollInput again = Hand(grab, pressed: true, holds: true);
            Assert.IsTrue(again.GrabReleased);
            Assert.IsFalse(again.GrabPressed, "not taken again at once");
            Assert.IsTrue(Hand(grab, pressed: true).GrabPressed, "and the next one");

            // Nothing was there, or it was thrown: the next press takes hold, not lets go.
            Hand(grab, released: true);
            Assert.IsTrue(Hand(grab, pressed: true).GrabPressed);
        }

        [Test]
        public void ToolsAndMenusAreAsAlways()
        {
            var grab = new DMLatchedGrab();
            Assert.IsTrue(Hand(grab, released: true, tool: true).GrabReleased, "a slingshot shoots when the button comes up");
            Assert.IsTrue(Hand(grab, pressed: true, tool: true).GrabPressed);
            Assert.IsTrue(Hand(grab, released: true, cancelled: true, holds: true).GrabReleased, "a menu opened");
        }

        static DMDollInput Feet(DMLatchedMoves moves, float forward, bool sprint = false, bool crouch = false, bool latchSprint = true, bool latchCrouch = true, bool held = false)
        {
            var input = new DMDollInput { Move = new Vector2(0f, forward), Sprint = held, Crouch = held };
            moves.Step(ref input, sprint, crouch, latchSprint, latchCrouch);
            return input;
        }

        [Test]
        public void SprintAndCrouchStayOn()
        {
            var moves = new DMLatchedMoves();
            moves.Begin(false);
            Assert.IsTrue(Feet(moves, 1f, sprint: true).Sprint);
            Assert.IsTrue(Feet(moves, 1f).Sprint);
            Assert.IsFalse(Feet(moves, 0f).Sprint, "stopped");
            Assert.IsFalse(Feet(moves, 1f).Sprint);
            Assert.IsTrue(Feet(moves, 1f, crouch: true).Crouch);
            Assert.IsTrue(Feet(moves, 1f).Crouch);
            Assert.IsFalse(Feet(moves, 1f, sprint: true).Crouch, "running stands it up");

            // Not asked for: as the keys are held.
            Assert.IsTrue(Feet(moves, 1f, latchSprint: false, latchCrouch: false, held: true).Sprint);
            Assert.IsFalse(Feet(moves, 1f, latchSprint: false, latchCrouch: false).Crouch);
        }
    }
}
