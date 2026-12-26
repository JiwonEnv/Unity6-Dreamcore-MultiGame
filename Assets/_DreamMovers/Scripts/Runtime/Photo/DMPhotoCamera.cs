using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The camera let go for a picture: it flies through the room, not through walls and not far from where it started, so
    /// it is no way to look ahead. <see cref="DMViewCamera"/> hands itself over while it is open. Only on this machine.
    /// </summary>
    public class DMPhotoCamera
    {
        Vector3 start;
        Vector3 position;
        float yaw;
        float pitch;
        float fieldOfView;

        public bool IsOpen { get; private set; }
        /// <summary>Tests steer through this instead of the keys.</summary>
        public DMPhotoInput? Scripted { get; set; }

        public void Open(Camera view)
        {
            start = position = view.transform.position;
            Vector3 angles = view.transform.eulerAngles;
            yaw = angles.y;
            pitch = Mathf.DeltaAngle(0f, angles.x);
            fieldOfView = view.fieldOfView;
            IsOpen = true;
        }

        public void Close()
        {
            IsOpen = false;
            if (DMDoll.Local != null)
            {
                DMDoll.Local.ShowToItself(false);
            }
        }

        /// <summary>Every frame while open. By real time: alone, the game stands still behind it.</summary>
        public void Step(Camera view)
        {
            DMPhotoSettings settings = DMPhotoSettings.Current;
            DMPhotoInput input = Scripted ?? (Cursor.lockState == CursorLockMode.Locked && Application.isFocused ? DMPhotoKeys.Read(settings) : default);
            // A long frame (a picture being saved) must not throw it across the room.
            float seconds = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            fieldOfView = Mathf.Clamp(fieldOfView - input.Zoom, settings.zoom.x, settings.zoom.y);
            // The closer it looks, the finer it turns.
            float fine = fieldOfView / settings.zoom.y;
            yaw = Mathf.Repeat(yaw + input.Look.x * fine, 360f);
            pitch = Mathf.Clamp(pitch - input.Look.y * fine, -89f, 89f);
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);

            Vector3 step = rotation * new Vector3(input.Move.x, 0f, input.Move.y) + Vector3.up * input.Rise;
            step = Vector3.ClampMagnitude(step, 1f) * (settings.speed * (input.Fast ? settings.fast : 1f) * seconds);
            DMDoll doll = DMDoll.Local;
            Transform ignore = doll != null ? doll.transform : view.transform;
            // One direction after the other: along a wall it slides on.
            Go(Vector3.right * step.x, settings, ignore);
            Go(Vector3.up * step.y, settings, ignore);
            Go(Vector3.forward * step.z, settings, ignore);

            view.transform.SetPositionAndRotation(position, rotation);
            view.fieldOfView = fieldOfView;
            if (doll != null)
            {
                doll.ShowToItself((position - doll.EyePosition).magnitude >= settings.showBodyFrom);
            }
        }

        void Go(Vector3 step, DMPhotoSettings settings, Transform ignore)
        {
            float length = step.magnitude;
            if (length <= 0f)
            {
                return;
            }
            Vector3 direction = step / length;
            Vector3 next = position + direction * DMPhysics.RoomFor(settings.wallGap, position, direction, length, ignore);
            if (next == position && !DMPhysics.Linecast(position, position + step + direction * settings.wallGap, ignore, out _))
            {
                // Something came too close (what the doll carries, a friend): out of it, but still through no wall.
                next = position + step;
            }
            if ((next - start).sqrMagnitude <= settings.reach * settings.reach || (next - start).sqrMagnitude < (position - start).sqrMagnitude)
            {
                position = next;
            }
        }
    }
}
