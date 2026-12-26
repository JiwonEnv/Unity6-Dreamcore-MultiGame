using UnityEngine;

namespace DreamMovers
{
    /// <summary>What the player wants of the camera this frame while taking pictures (<see cref="DMPhotoKeys"/>).</summary>
    public struct DMPhotoInput
    {
        /// <summary>x = right, y = forward.</summary>
        public Vector2 Move;
        /// <summary>1 up, -1 down.</summary>
        public float Rise;
        public bool Fast;
        /// <summary>Degrees: x = right, y = up.</summary>
        public Vector2 Look;
        /// <summary>Degrees the view gets narrower.</summary>
        public float Zoom;
    }
}
