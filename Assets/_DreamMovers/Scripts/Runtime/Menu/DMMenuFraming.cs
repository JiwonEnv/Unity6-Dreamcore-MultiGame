using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Puts the doll of the menu where the screen has room for it: its feet come to the middle of the lower edge of the
    /// element "doll-room" of the screen that is up, whatever the shape of the window and the size options. A screen without
    /// one leaves it where it is. The picture is moved as a whole (as with a shifted lens), so nothing in the scene moves or
    /// turns, and <see cref="DMMenuCamera"/> still can look around.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class DMMenuFraming : MonoBehaviour
    {
        const float DesignAspect = 16f / 9f;

        [Tooltip("화면의 빈 자리(doll-room)에 맞출 곳: 인형의 발.")]
        [SerializeField] Transform feet;
        [Tooltip("다른 화면으로 넘어갈 때 인형이 새 자리로 가는 데 걸리는 시간 (초).")]
        [SerializeField, Range(0.01f, 1f)] float followSeconds = 0.35f;

        Camera view;
        /// <summary>From where the scene puts the camera, not from where the mouse has it now.</summary>
        Matrix4x4 homeView;
        float homeField;
        Vector2 place;
        Vector2 speed;
        bool placed;

        void Awake()
        {
            view = GetComponent<Camera>();
            homeView = view.worldToCameraMatrix;
            homeField = view.fieldOfView;
        }

        void LateUpdate()
        {
            // The UI gets smaller on a screen narrower than its design; so does the doll.
            float upward = Mathf.Tan(homeField * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, DesignAspect / view.aspect);
            view.fieldOfView = 2f * Mathf.Atan(upward) * Mathf.Rad2Deg;
            Vector3 at = homeView.MultiplyPoint3x4(feet.position);
            Vector2 unmoved = new Vector2(at.x / (upward * view.aspect), at.y / upward) / -at.z * 0.5f + Vector2.one * 0.5f;
            if (TryFindRoom(out Vector2 wanted))
            {
                place = placed ? Vector2.SmoothDamp(place, wanted, ref speed, followSeconds, Mathf.Infinity, Time.unscaledDeltaTime) : wanted;
                placed = true;
            }
            Vector2 moved = placed ? place - unmoved : Vector2.zero;
            Matrix4x4 lens = Matrix4x4.Perspective(view.fieldOfView, view.aspect, view.nearClipPlane, view.farClipPlane);
            lens.m02 -= moved.x * 2f;
            lens.m12 -= moved.y * 2f;
            view.projectionMatrix = lens;
        }

        /// <summary>As a part of the screen, from its lower left corner.</summary>
        static bool TryFindRoom(out Vector2 at)
        {
            at = default;
            VisualElement room = DMOutGameUI.Instance != null ? DMOutGameUI.Instance.DollRoom : null;
            if (room?.panel == null)
            {
                return false;
            }
            Rect all = room.panel.visualTree.worldBound;
            Rect there = room.worldBound;
            if (!(all.width > 0f && there.width > 0f))
            {
                // Not laid out yet.
                return false;
            }
            at = new Vector2(there.center.x / all.width, 1f - there.yMax / all.height);
            return true;
        }
    }
}
