using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Puts the scene camera where this player looks from: the own doll's eyes, or, while caught, behind the cotton
    /// ball teammates are carrying (UE5: the ball's spring arm camera) or a friend's eyes (<see cref="DMSpectator"/>).
    /// Sits on the main camera.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class DMViewCamera : MonoBehaviour
    {
        [SerializeField] float ballArmLength = 3.2f;
        [SerializeField] float ballPitch = 35f;
        [Tooltip("솜뭉치일 때 올려다볼 수 있는 각도(음수가 위쪽)와 내려다볼 수 있는 각도.")]
        [SerializeField] Vector2 ballPitchRange = new Vector2(-10f, 80f);

        [Header("몸으로 느끼는 움직임")]
        [Tooltip("혼자 들 수 있는 가장 무거운 것을 들 때 시야가 잠깐 내려앉는 깊이(m).")]
        [SerializeField, Range(0f, 0.15f)] float liftDip = 0.05f;
        [Tooltip("가장 세게 떨어졌을 때 내려앉는 깊이(m).")]
        [SerializeField, Range(0f, 0.2f)] float landDip = 0.09f;
        [Tooltip("다시 올라오는 데 걸리는 시간(초).")]
        [SerializeField, Range(0.02f, 0.5f)] float dipSeconds = 0.14f;
        [Tooltip("되살아났을 때 시야가 이만큼 아래에서 일어선다(m). 0이면 바로 선 높이다. '화면 움직임 줄이기'면 쓰지 않는다.")]
        [SerializeField, Range(0f, 0.7f)] float riseDip = 0.5f;
        [Tooltip("서랍장에 들어가고 나올 때 시야가 따라가며 돌아서는 시간(초). 0이면 바로 옮긴다. '화면 움직임 줄이기'면 쓰지 않는다.")]
        [SerializeField, Range(0f, 1.5f)] float hideSeconds = 0.45f;

        Camera view;
        DMViewDip dip;
        DMHidingView hidingView;
        DMBallView ballView;
        readonly DMEmoteView emoteView = new DMEmoteView();
        /// <summary>From the last doll: a caught player's mouse feels the same as before.</summary>
        float lookSensitivity = 0.1f;

        /// <summary>Tests turn the view around the cotton ball or the doll at its emote through this instead of the mouse.</summary>
        public Vector2? ScriptedLook { get; set; }

        public static DMViewCamera Instance { get; private set; }
        public Camera Camera => view;
        /// <summary>Whose eyes a caught player looks out of.</summary>
        public DMSpectator Spectator { get; } = new DMSpectator();
        /// <summary>Flies off for a picture.</summary>
        public DMPhotoCamera Photo { get; } = new DMPhotoCamera();
        /// <summary>It stands where the own doll's eyes are: what the doll holds is drawn right in front of it, and aiming is along the view.</summary>
        public bool InOwnEyes => DMDoll.Local != null && !emoteView.IsOut && !Photo.IsOpen;
        /// <summary>It is still passing the doors of a wardrobe, maybe inside it.</summary>
        public bool PassesDoors => hidingView.IsMoving;
        /// <summary>The cotton ball this camera follows (this player is caught and watches nobody else), or null.</summary>
        public DMCottonBall FollowedBall { get; private set; }

        void Awake()
        {
            Instance = this;
            view = GetComponent<Camera>();
            dip = new DMViewDip(liftDip, landDip, dipSeconds, riseDip);
            hidingView = new DMHidingView(hideSeconds);
            ballView = new DMBallView(ballPitch, ballPitchRange.x, ballPitchRange.y);
            view.nearClipPlane = 0.03f;
            view.fieldOfView = Camera.HorizontalToVerticalFieldOfView(DMSettings.Current.fieldOfView, Mathf.Max(0.1f, view.aspect));
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void LateUpdate()
        {
            Follow();
        }

        /// <summary>Puts the camera at what it follows; false when there is nothing to follow (it stays where it is).</summary>
        bool Follow()
        {
            view.fieldOfView = Camera.HorizontalToVerticalFieldOfView(DMSettings.Current.fieldOfView, Mathf.Max(0.1f, view.aspect));
            if (Photo.IsOpen)
            {
                Photo.Step(view);
                return true;
            }
            FollowedBall = null;
            DMDoll doll = DMDoll.Local;
            if (doll != null)
            {
                Spectator.Stop();
                lookSensitivity = doll.Settings.lookSensitivity;
                float sunk = dip.Step(doll, Time.deltaTime);
                if (emoteView.Step(doll, ScriptedLook ?? EmoteLook(), Time.deltaTime, out Vector3 position, out Quaternion around))
                {
                    transform.SetPositionAndRotation(position, around);
                    return true;
                }
                Vector3 eyes = doll.EyePosition + Vector3.down * sunk;
                Quaternion way = doll.ViewRotation;
                hidingView.Step(doll, ref eyes, ref way, Time.deltaTime);
                transform.SetPositionAndRotation(eyes, way);
                return true;
            }
            NetworkManager manager = NetworkManager.Singleton;
            if (manager == null || !manager.IsListening)
            {
                return false;
            }
            DMCottonBall ball = DMCottonBall.ForClient(manager.LocalClientId);
            if (ball == null)
            {
                Spectator.Stop();
                return false;
            }
            Spectator.Step(AtControls);
            if (Spectator.Watched != null)
            {
                Spectator.LookOut(Time.deltaTime, out Vector3 eye, out Quaternion through);
                transform.SetPositionAndRotation(eye, through);
                return true;
            }
            FollowedBall = ball;
            // Its own rotation, so the view does not tumble with the rolling ball; pulled in front of walls.
            Quaternion rotation = ballView.Turn(ball, ScriptedLook ?? BallLook());
            Vector3 pivot = ball.transform.position;
            Vector3 wanted = pivot - rotation * Vector3.forward * ballArmLength;
            if (DMPhysics.Linecast(pivot, wanted, ball.transform, out RaycastHit hit))
            {
                wanted = hit.point + hit.normal * 0.1f;
            }
            transform.SetPositionAndRotation(wanted, rotation);
            return true;
        }

        static bool AtControls => Cursor.lockState == CursorLockMode.Locked && Application.isFocused && !DMOutGameUI.BlocksGameInput;

        Vector2 EmoteLook() => AtControls && !DMWheel.IsOpen ? DMLookInput.Read(lookSensitivity) : Vector2.zero;

        Vector2 BallLook()
        {
            if (!AtControls)
            {
                return Vector2.zero;
            }
            DMControls.EnableForWaiting();
            return DMWheel.IsOpen ? Vector2.zero : DMLookInput.Read(lookSensitivity);
        }
    }
}
