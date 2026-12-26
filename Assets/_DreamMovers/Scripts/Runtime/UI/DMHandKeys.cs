namespace DreamMovers
{
    /// <summary>The keys for what is looked at or held, in the player's words and with their own keys. For the item card in a dream (<see cref="DMHudView"/>) and for the toys in the workshop (<see cref="DMRoomPrompts"/>).</summary>
    public static class DMHandKeys
    {
        public static string Store => DMText.With($"{DMControls.KeyName(DMControls.Interact)}: 주머니에 넣기");

        public static string Grab => DMSettings.Current.grabToggle ? DMText.With($"{DMControls.KeyName(DMControls.Grab)}: 잡기")
            : DMText.With($"{DMControls.KeyName(DMControls.Grab)} 누르고 있기: 잡기");

        /// <summary>Everything that can be done with what hangs on the thread.</summary>
        public static string Held(DMDoll doll, DMValuable item)
        {
            string text = DMText.With($"{DMControls.AlongName}: 당기기 · 밀기");
            if (DMSettings.Current.grabToggle)
            {
                text = DMText.With($"{DMControls.KeyName(DMControls.Grab)}: 놓기  ·  {text}");
            }
            if (doll.Grab.CanRotateHeld)
            {
                text += DMText.With($"  ·  {DMControls.KeyName(DMControls.Rotate)} 누르고 {DMControls.LookName}: 돌리기");
            }
            if (doll.Throw != null && doll.Throw.Throwable == item)
            {
                text += DMText.With($"  ·  {DMControls.KeyName(DMControls.Throw)}: 던지기");
            }
            if (doll.Pocket != null && doll.Pocket.Settings.Fits(item))
            {
                text += $"  ·  {Store}";
            }
            // Until the first delivery: where it goes.
            return !(item is DMCottonBall) && item.CanExtract && !DMHudMoments.SawDelivery ? DMText.With($"현관 홀의 오르골 위에 놓으면 납품\n{text}") : text;
        }
    }
}
