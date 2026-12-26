using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Whose eyes a caught player looks out of: nobody's (their own cotton ball) or a friend's who is still up. The walking
    /// keys go along the row of friends, the jump key goes home. <see cref="DMViewCamera"/> asks it where to look from,
    /// <see cref="DMSpectateBar"/> shows it. Only on this machine: nobody is told.
    /// </summary>
    public class DMSpectator
    {
        const float Pressed = 0.5f;
        /// <summary>How fast the view follows the friend's head up and down; that arrives in steps.</summary>
        const float FollowPerSecond = 18f;

        /// <summary>The own place first (null), then the friends who are up, in the order of the room's list.</summary>
        readonly List<DMDoll> row = new List<DMDoll>();
        /// <summary>The key was down already: whoever is caught while walking does not switch at once.</summary>
        bool held = true;
        float pitch;
        float height;

        /// <summary>The friend whose eyes these are, or null at the own cotton ball.</summary>
        public DMDoll Watched { get; private set; }
        /// <summary>A friend is up to look at.</summary>
        public bool HasFriends => row.Count > 1;

        /// <summary>Every frame while caught. With keys: the player is at the controls (no menu, the window in front).</summary>
        public void Step(bool keys)
        {
            FindFriends();
            if (Watched != null && !row.Contains(Watched))
            {
                GoHome();
            }
            if (keys)
            {
                ReadKeys();
            }
        }

        /// <summary>Along the row; past its end it starts over.</summary>
        public void Turn(int step)
        {
            FindFriends();
            int now = Mathf.Max(0, row.IndexOf(Watched));
            Watch(row[(now + step % row.Count + row.Count) % row.Count]);
        }

        public void GoHome() => Watch(null);

        /// <summary>Up again, or gone from the dream.</summary>
        public void Stop()
        {
            GoHome();
            row.Clear();
            held = true;
        }

        /// <summary>Where the watched friend looks from, and which way.</summary>
        public void LookOut(float deltaTime, out Vector3 eye, out Quaternion view)
        {
            float share = 1f - Mathf.Exp(-FollowPerSecond * deltaTime);
            Vector3 feet = Watched.transform.position;
            height = Mathf.Lerp(height, Watched.EyePosition.y - feet.y, share);
            pitch = Mathf.Lerp(pitch, Watched.Pitch, share);
            eye = feet + Vector3.up * height;
            view = Quaternion.Euler(pitch, Watched.Yaw, 0f);
        }

        void Watch(DMDoll doll)
        {
            if (doll == Watched)
            {
                return;
            }
            if (Watched != null)
            {
                Watched.LookOut(false);
            }
            Watched = doll;
            if (doll != null)
            {
                doll.LookOut(true);
                pitch = doll.Pitch;
                height = doll.EyePosition.y - doll.transform.position.y;
            }
        }

        void FindFriends()
        {
            row.Clear();
            row.Add(null);
            DMGameState state = DMGameState.Instance;
            for (int i = 0; state != null && i < state.Players.Count; i++)
            {
                DMDoll doll = DMDoll.ForClient(state.Players[i].ClientId);
                if (doll != null && !doll.IsOwner)
                {
                    row.Add(doll);
                }
            }
        }

        void ReadKeys()
        {
            // The doll switched all keys off when it went.
            if (!DMControls.Move.enabled)
            {
                DMControls.Move.Enable();
                DMControls.Jump.Enable();
            }
            float side = DMControls.Move.ReadValue<Vector2>().x;
            bool down = Mathf.Abs(side) > Pressed;
            if (down && !held)
            {
                Turn(side > 0f ? 1 : -1);
            }
            held = down;
            if (DMControls.Jump.WasPressedThisFrame())
            {
                GoHome();
            }
        }
    }
}
