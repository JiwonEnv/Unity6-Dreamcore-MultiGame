using UnityEngine;
using UnityEngine.InputSystem;

namespace DreamMovers
{
    /// <summary>What a wheel (<see cref="DMWheel"/>) offers while its key is held. A new kind of wheel is one more of these.</summary>
    public interface IDMWheelPage
    {
        /// <summary>Held, it shows this page.</summary>
        InputAction Key { get; }
        /// <summary>Its name, for going from one page to the next with a gamepad.</summary>
        string Title { get; }
        /// <summary>Something can be picked now.</summary>
        bool IsUsable { get; }
        int Count { get; }
        /// <summary>Null for an empty slot.</summary>
        string NameOf(int slot);
        /// <summary>Null: only the name.</summary>
        Texture2D IconOf(int slot);
        void Pick(int slot);
    }
}
