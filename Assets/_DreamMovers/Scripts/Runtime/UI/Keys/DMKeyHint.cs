using System;
using UnityEngine.InputSystem;

namespace DreamMovers
{
    /// <summary>A key and what it does here, in as few words as possible. Drawn by <see cref="DMKeyHints"/>.</summary>
    public readonly struct DMKeyHint : IEquatable<DMKeyHint>
    {
        /// <summary>As players call it: "E", "휠", or the picture of a gamepad's button.</summary>
        public readonly string Key;
        /// <summary>Held together with the first; null: only one.</summary>
        public readonly string With;
        public readonly string Words;
        /// <summary>Its key is seen going in while it is down; null: it is only drawn.</summary>
        public readonly InputAction Action;

        public DMKeyHint(string key, string words, InputAction action = null, string with = null)
        {
            Key = key;
            Words = words;
            Action = action;
            With = with;
        }

        public bool Equals(DMKeyHint other) => Key == other.Key && With == other.With && Words == other.Words && Action == other.Action;

        public override bool Equals(object obj) => obj is DMKeyHint other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Key, With, Words);

        public override string ToString() => With != null ? $"{Key} + {With}: {Words}" : $"{Key}: {Words}";
    }
}
