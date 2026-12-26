using UnityEngine;

namespace DreamMovers
{
    /// <summary>One frame of doll input, from the devices or a test script.</summary>
    public struct DMDollInput
    {
        /// <summary>x = right, y = forward, -1..1.</summary>
        public Vector2 Move;
        /// <summary>Degrees this frame: x = yaw, y = pitch up.</summary>
        public Vector2 Look;
        public bool Jump;
        public bool Sprint;
        public bool Crouch;
        public bool GrabPressed;
        public bool GrabReleased;
        /// <summary>Input stopped (a menu, another window) while the button may have been down: let go without using anything.</summary>
        public bool GrabCancelled;
        public float HoldDistance;
        /// <summary>1 or -1 (gamepad): to the next pocket slot, or the thread longer; the wheel has this in <see cref="HoldDistance"/>.</summary>
        public int Turn;
        public bool Interact;
        /// <summary>Held down: the look turns the held item instead of the view.</summary>
        public bool Rotate;
        /// <summary>Use the equipment in this slot: 1 or 2, 0 for none.</summary>
        public int UseSlot;
        /// <summary>The key of this pocket slot: 1 to 4, 0 for none.</summary>
        public int Pocket;
        /// <summary>Winds up to throw what hangs on the thread, and throws it.</summary>
        public bool ThrowPressed;
        public bool ThrowReleased;
        /// <summary>Show the friends what it looks at.</summary>
        public bool Point;
        /// <summary>Lay what is in the hand on the floor.</summary>
        public bool Drop;
    }
}
