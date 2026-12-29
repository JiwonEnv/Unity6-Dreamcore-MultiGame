using UnityEngine;

namespace DreamMovers
{
    /// <summary>Behind the main menu: the player's own doll in the clothes it wore last. Where it is on the screen: <see cref="DMMenuFraming"/>.</summary>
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
        [SerializeField] Color floorColor = new Color(0.3f, 0.2f, 0.42f);
        [SerializeField] Color wallColor = new Color(0.4f, 0.28f, 0.6f);
        [SerializeField] Color rugColor = new Color(1f, 0.72f, 0.24f);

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
