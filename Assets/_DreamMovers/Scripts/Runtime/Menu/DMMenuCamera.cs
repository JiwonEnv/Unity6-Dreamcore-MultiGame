using UnityEngine;
using UnityEngine.InputSystem;

namespace DreamMovers
{
    /// <summary>The camera behind the main menu looks a little toward the mouse (or the pad's right stick). The words stay where they are.</summary>
    public class DMMenuCamera : MonoBehaviour
    {
        [Tooltip("마우스가 화면 끝에 있을 때 도는 각도 (좌우, 위아래). 0이면 움직이지 않는다.")]
        [SerializeField] Vector2 turn = new Vector2(1.6f, 1f);
        [Tooltip("마우스가 화면 끝에 있을 때 옮겨 가는 거리 (m). 가까운 것이 먼 것보다 더 움직여 깊이가 느껴진다.")]
        [SerializeField] Vector2 shift = new Vector2(0.04f, 0.02f);
        [Tooltip("따라오는 데 걸리는 시간 (초). 길수록 느긋하다.")]
        [SerializeField, Range(0.01f, 2f)] float followSeconds = 0.35f;

        Vector3 home;
        Quaternion homeTurn;
        Vector2 look;
        Vector2 speed;

        /// <summary>Checks and pictures point here (-1..1 from the middle) in place of the real mouse.</summary>
        public Vector2? Pointed { get; set; }

        void Awake()
        {
            home = transform.localPosition;
            homeTurn = transform.localRotation;
        }

        void LateUpdate()
        {
            Vector2 wanted = DMSettings.Current.reduceMotion ? Vector2.zero : Pointed ?? PlayersPoint();
            look = Vector2.SmoothDamp(look, wanted, ref speed, followSeconds, Mathf.Infinity, Time.unscaledDeltaTime);
            transform.localPosition = home + homeTurn * (look * shift);
            transform.localRotation = Quaternion.Euler(0f, look.x * turn.x, 0f) * homeTurn * Quaternion.Euler(-look.y * turn.y, 0f, 0f);
        }

        /// <summary>From the middle of the screen; the middle itself while the mouse is outside or another window is in use.</summary>
        static Vector2 PlayersPoint()
        {
            if (DMArgs.IsAutomated || !Application.isFocused)
            {
                return Vector2.zero;
            }
            if (DMLastInput.IsPad)
            {
                return Gamepad.current != null ? Gamepad.current.rightStick.ReadValue() : Vector2.zero;
            }
            if (Mouse.current == null)
            {
                return Vector2.zero;
            }
            Vector2 at = Mouse.current.position.ReadValue() / new Vector2(Screen.width, Screen.height) * 2f - Vector2.one;
            return Mathf.Abs(at.x) > 1f || Mathf.Abs(at.y) > 1f ? Vector2.zero : at;
        }
    }
}
