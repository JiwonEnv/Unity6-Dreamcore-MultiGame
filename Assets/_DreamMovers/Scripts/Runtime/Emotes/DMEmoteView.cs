using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The own doll seen from behind while it does an emote: the camera steps back, the mouse goes around the doll, and
    /// when it is over the camera goes back into the eyes, which look where they did before. Only on this machine.
    /// <see cref="DMViewCamera"/> asks it where to stand.
    /// </summary>
    public class DMEmoteView
    {
        DMDoll doll;
        /// <summary>0 in the eyes, 1 all the way back.</summary>
        float share;
        float yaw;
        float pitch;

        /// <summary>The camera is not in the doll's eyes.</summary>
        public bool IsOut => share > 0f;

        /// <summary>Every frame with the own doll. False: look out of its eyes as always.</summary>
        /// <param name="look">How far the mouse turned (degrees, y = up).</param>
        public bool Step(DMDoll of, Vector2 look, float deltaTime, out Vector3 position, out Quaternion rotation)
        {
            position = of.EyePosition;
            rotation = of.ViewRotation;
            if (doll != of)
            {
                doll = of;
                share = 0f;
            }
            DMEmoteViewSettings settings = of.Emote != null && of.Emote.Set != null ? of.Emote.Set.view : null;
            if (settings == null || settings.distance <= 0f || of.IsHiding)
            {
                return Home(of);
            }
            bool emoting = of.Emote.Current != null;
            if (emoting && share <= 0f)
            {
                yaw = of.Yaw;
                pitch = settings.startPitch;
            }
            float seconds = DMSettings.Current.reduceMotion ? 0f : emoting ? settings.outSeconds : settings.backSeconds;
            share = Mathf.MoveTowards(share, emoting ? 1f : 0f, seconds > 0f ? deltaTime / seconds : 1f);
            if (share <= 0f)
            {
                return Home(of);
            }
            if (emoting)
            {
                yaw = Mathf.Repeat(yaw + look.x, 360f);
                pitch = Mathf.Clamp(pitch - look.y, settings.pitchRange.x, settings.pitchRange.y);
            }
            float eased = Mathf.SmoothStep(0f, 1f, share);
            rotation = Quaternion.Slerp(of.ViewRotation, Quaternion.Euler(pitch, yaw, 0f), eased);
            float room = DMPhysics.RoomFor(settings.wallGap, position, rotation * Vector3.back, settings.distance, of.transform);
            float away = Mathf.Min(settings.distance * eased, room);
            position += rotation * Vector3.back * away;
            of.ShowToItself(away >= settings.showBodyFrom);
            return true;
        }

        bool Home(DMDoll of)
        {
            share = 0f;
            of.ShowToItself(false);
            return false;
        }
    }
}
