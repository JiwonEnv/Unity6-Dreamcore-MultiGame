using UnityEngine;

namespace DreamMovers
{
    /// <summary>Behind the main menu: the player's own doll in the clothes it wore last, on the right where no words are. On the title it stands further aside: the logo is in the middle.</summary>
    public class DMMenuStage : MonoBehaviour
    {
        [Tooltip("인형이 서는 자리 (발).")]
        [SerializeField] Transform spot;
        [Tooltip("인형이 좌우로 도는 빠르기 (초당 도).")]
        [SerializeField, Range(0f, 90f)] float turnSpeed = 20f;

        [Tooltip("첫 화면에서 인형이 오른쪽으로 비켜서는 거리 (m). 로고가 화면 가운데에 있다.")]
        [SerializeField, Range(0f, 1f)] float titleAside = 0.36f;
        [Tooltip("메뉴가 열릴 때 제자리로 오는 데 걸리는 시간 (초).")]
        [SerializeField, Range(0.01f, 1f)] float returnSeconds = 0.35f;

        [Header("그레이박스 색")]
        [SerializeField] Renderer floor;
        [SerializeField] Renderer wall;
        [SerializeField] Renderer rug;
        [SerializeField] Color floorColor = new Color(0.3f, 0.2f, 0.42f);
        [SerializeField] Color wallColor = new Color(0.4f, 0.28f, 0.6f);
        [SerializeField] Color rugColor = new Color(1f, 0.72f, 0.24f);

        DMLookFigure figure;
        float yaw;
        float aside;
        float asideSpeed;
        Vector3 spotHome;
        Vector3 rugHome;

        void Start()
        {
            spotHome = spot.position;
            rugHome = rug.transform.position;
            aside = OnTitle ? titleAside : 0f;
            figure = new DMLookFigure(spot);
            DMShapes.Tint(floor, floorColor, 0.9f);
            DMShapes.Tint(wall, wallColor, 0.9f);
            DMShapes.Tint(rug, rugColor, 0.9f);
        }

        static bool OnTitle => DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current == DMOutGameScreen.Title;

        void Update()
        {
            aside = Mathf.SmoothDamp(aside, OnTitle ? titleAside : 0f, ref asideSpeed, returnSeconds, Mathf.Infinity, Time.unscaledDeltaTime);
            spot.position = spotHome + Vector3.right * aside;
            rug.transform.position = rugHome + Vector3.right * aside;
            figure.Dress(DMMyLook.Worn);
            yaw += turnSpeed * Time.unscaledDeltaTime;
            figure.Turn(yaw);
        }
    }
}
