using UnityEngine;

namespace DreamMovers
{
    /// <summary>Behind the main menu: the player's own doll in the clothes it wore last, on the right where no words are.</summary>
    public class DMMenuStage : MonoBehaviour
    {
        [Tooltip("인형이 서는 자리 (발).")]
        [SerializeField] Transform spot;
        [Tooltip("인형이 좌우로 도는 빠르기 (초당 도).")]
        [SerializeField, Range(0f, 90f)] float turnSpeed = 20f;

        [Header("그레이박스 색")]
        [SerializeField] Renderer floor;
        [SerializeField] Renderer wall;
        [SerializeField] Renderer rug;
        [SerializeField] Color floorColor = new Color(0.36f, 0.25f, 0.24f);
        [SerializeField] Color wallColor = new Color(0.33f, 0.22f, 0.32f);
        [SerializeField] Color rugColor = new Color(0.62f, 0.3f, 0.42f);

        DMLookFigure figure;
        float yaw;

        void Start()
        {
            figure = new DMLookFigure(spot);
            DMShapes.Tint(floor, floorColor, 0.9f);
            DMShapes.Tint(wall, wallColor, 0.9f);
            DMShapes.Tint(rug, rugColor, 0.9f);
        }

        void Update()
        {
            figure.Dress(DMMyLook.Worn);
            yaw += turnSpeed * Time.unscaledDeltaTime;
            figure.Turn(yaw);
        }
    }
}
