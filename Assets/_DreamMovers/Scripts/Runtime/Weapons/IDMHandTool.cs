using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Something that stays in the doll's hand: one press takes it, the same button uses it, the interact key puts it down.
    /// Everything else is held on the thread for as long as the button is down (<see cref="DMGrab"/>).
    /// </summary>
    public interface IDMHandTool
    {
        /// <summary>What the button does with it ("휘두르기").</summary>
        string UseLabel { get; }
        /// <summary>What is left of it, or null when there is nothing to count.</summary>
        string Status { get; }

        /// <summary>Its holder's machine: pressed. For what should be seen at once; the server decides what comes of it.</summary>
        void OwnerUse();

        /// <summary>Server: its holder uses it, looking this way.</summary>
        void ServerUse(DMDoll by, Vector3 aim);
    }
}
