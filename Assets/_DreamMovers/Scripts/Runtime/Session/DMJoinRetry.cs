using System;

namespace DreamMovers
{
    /// <summary>
    /// The way into a friend's room that was tried last, so the menu can offer it again when it did not work or broke off.
    /// Not when the host ended it or it can never work (<see cref="DMConnectionMessages.IsFinal"/>).
    /// </summary>
    public static class DMJoinRetry
    {
        static Action again;

        /// <summary>A friend's room was asked for: how to ask for it once more.</summary>
        public static void Remember(Action ask) => again = ask;

        /// <summary>A room of one's own was opened: there is nothing to go back to.</summary>
        public static void Forget() => again = null;

        public static bool Offers(string message) => again != null && !DMConnectionMessages.IsFinal(message);

        public static void Go() => again?.Invoke();
    }
}
