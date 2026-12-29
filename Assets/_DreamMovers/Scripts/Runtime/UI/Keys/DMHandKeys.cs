using System.Collections.Generic;

namespace DreamMovers
{
    /// <summary>The keys for what is looked at or held, in the player's words and with their own keys. For the item card in a dream (<see cref="DMItemCard"/>) and for the toys in the workshop (<see cref="DMRoomPrompts"/>).</summary>
    public static class DMHandKeys
    {
        public static DMKeyHint Store => new DMKeyHint(DMControls.KeyName(DMControls.Interact), DMText.Of("주머니에 넣기"), DMControls.Interact);

        public static DMKeyHint Grab => GrabFor(DMSettings.Current.grabToggle ? DMText.Of("잡기") : DMText.Of("누르는 동안 잡기"));

        /// <summary>A tool stays in the hand by itself.</summary>
        public static DMKeyHint Take => GrabFor(DMText.Of("집기"));

        /// <summary>What the button does with what is in the hand.</summary>
        public static DMKeyHint Use(string words) => GrabFor(words);

        public static DMKeyHint Drop => new DMKeyHint(DMControls.KeyName(DMControls.Drop), DMText.Of("바닥에 놓기"), DMControls.Drop);

        public static DMKeyHint Soothe => GrabFor(DMText.Of("누르는 동안 달래기"));

        static DMKeyHint GrabFor(string words) => new DMKeyHint(DMControls.KeyName(DMControls.Grab), words, DMControls.Grab);

        /// <summary>Adds everything that can be done with what hangs on the thread.</summary>
        public static void AddHeld(List<DMKeyHint> keys, DMDoll doll, DMValuable item)
        {
            if (DMSettings.Current.grabToggle)
            {
                keys.Add(GrabFor(DMText.Of("놓기")));
            }
            keys.Add(item.Grip != null ? new DMKeyHint(DMControls.LookName, DMText.Of("바닥 보며 문지르기"))
                : new DMKeyHint(DMControls.AlongName, DMText.Of("당기기 · 밀기")));
            if (doll.Grab.CanRotateHeld)
            {
                keys.Add(new DMKeyHint(DMControls.KeyName(DMControls.Rotate), DMText.Of("돌리기"), DMControls.Rotate, DMControls.LookName));
            }
            if (doll.Throw != null && doll.Throw.Throwable == item)
            {
                keys.Add(new DMKeyHint(DMControls.KeyName(DMControls.Throw), DMText.Of("던지기"), DMControls.Throw));
            }
            if (doll.Pocket != null && doll.Pocket.Settings.Fits(item))
            {
                keys.Add(Store);
            }
        }
    }
}
