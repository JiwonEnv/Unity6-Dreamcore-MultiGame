using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Something that stays in the doll's hand: one press takes it, the same button uses it, the interact key puts it down.
    /// It may be used at the press or when the button is let go after holding it. Everything else is held on the thread for
    /// as long as the button is down (<see cref="DMGrab"/>). Its numbers on the screen: <see cref="IDMToolHudSource"/>.
    /// </summary>
    public interface IDMHandTool
    {
        /// <summary>What the button does with it ("휘두르기").</summary>
        string UseLabel { get; }

        /// <summary>Its holder's machine: the button went down. True when that already uses it.</summary>
        bool OwnerPress(DMDoll by);

        /// <summary>Its holder's machine: the button came up. True when that uses it, with this much power (0..1).</summary>
        bool OwnerRelease(DMDoll by, Vector3 aim, out float power);

        /// <summary>Its holder's machine: a menu came up while the button was down. Nothing is used.</summary>
        void OwnerCancel();

        /// <summary>Server: its holder holds the button down, or no longer does.</summary>
        void ServerHold(bool on);

        /// <summary>Server: the most power the button has been held down for so far.</summary>
        float ServerPower { get; }

        /// <summary>Server: its holder uses it, looking this way.</summary>
        void ServerUse(DMDoll by, Vector3 aim, float power);
    }
}
