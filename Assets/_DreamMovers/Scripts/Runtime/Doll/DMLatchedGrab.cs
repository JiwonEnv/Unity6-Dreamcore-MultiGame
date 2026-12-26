namespace DreamMovers
{
    /// <summary>
    /// Holding things without holding the button: pressed once it takes hold, pressed again it lets go. What stays in the hand
    /// by itself (tools, weapons) keeps using the button as always.
    /// </summary>
    public class DMLatchedGrab
    {
        bool latched;

        /// <param name="hasTool">A tool is in the hand.</param>
        /// <param name="holds">Something hangs on the thread.</param>
        public void Step(ref DMDollInput input, bool hasTool, bool holds)
        {
            if (input.GrabCancelled || hasTool)
            {
                latched = false;
                return;
            }
            if (input.GrabPressed)
            {
                if (latched && holds)
                {
                    latched = false;
                    input.GrabPressed = false;
                    input.GrabReleased = true;
                    return;
                }
                latched = true;
            }
            // The button comes up: not meant, unless it already let go on the way down (then there is nothing left to let go).
            input.GrabReleased = false;
        }
    }
}
