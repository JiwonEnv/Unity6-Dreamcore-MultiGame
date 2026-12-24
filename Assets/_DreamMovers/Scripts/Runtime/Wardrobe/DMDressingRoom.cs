using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The dressing room the waiting room's wardrobe opens: a small closed room of its own far under the waiting room
    /// (nobody walking around sees it), with this player's doll on a round rug, seen through its own camera
    /// while the outfit screen is up. Local only: the figure wears what the player is trying on (including a change
    /// still on its way to the server); the real doll stays at the wardrobe for everyone else. Same scene, so there is
    /// no loading, only a short fade.
    /// </summary>
    public class DMDressingRoom : MonoBehaviour
    {
        public static DMDressingRoom Instance { get; private set; }

        [Tooltip("Where the figure stands (its feet).")]
        [SerializeField] Transform spot;
        [SerializeField] Camera roomCamera;
        [Tooltip("How fast the figure sways from side to side (degrees of the swing per second).")]
        [SerializeField] float turnSpeed = 25f;

        [Header("다 같이 서기")]
        [Tooltip("인형 사이의 거리 (m).")]
        [SerializeField] float lineupSpacing = 1.1f;
        [Tooltip("다 같이 볼 때 카메라의 자리 (이 방 기준).")]
        [SerializeField] Vector3 lineupCamera = new Vector3(0f, 1f, -2.7f);
        [Tooltip("다 같이 볼 때 카메라가 내려다보는 각도 (도). 크면 인형이 위로 올라가고 아래에 이름 자리가 넓어진다.")]
        [SerializeField] float lineupPitch = 9f;

        static readonly Color Wood = new Color(0.45f, 0.28f, 0.18f);
        static readonly Color Brass = new Color(0.85f, 0.7f, 0.3f);
        static readonly Color Glass = new Color(0.55f, 0.65f, 0.75f);
        static readonly Color Rug = new Color(0.55f, 0.22f, 0.28f);
        static readonly Color Curtain = new Color(0.35f, 0.18f, 0.32f);

        DMLookFigure figure;
        /// <summary>The pieces on the rack: the picked color in the middle, its neighbors beside it.</summary>
        readonly Renderer[] rackClothes = new Renderer[3];
        float yaw;
        DMOutfitPage page;
        DMLineup lineup;
        /// <summary>Where the camera stands for one doll, as built in the scene.</summary>
        Vector3 oneCamera;
        Quaternion oneCameraTurn;

        /// <summary>The dressing room's camera is showing (the outfit screen is up).</summary>
        public bool Showing => roomCamera != null && roomCamera.enabled;

        void Awake()
        {
            Instance = this;
            // Graybox: the furniture is told apart by color (the scene builder names the parts).
            foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
            {
                string n = part.name;
                if (n.StartsWith("Mirror_Frame") || n.StartsWith("Rack_") || n.StartsWith("Hook"))
                {
                    DMShapes.Tint(part, n.StartsWith("Rack_Base") ? Wood : Brass, 0.3f, 0.8f);
                }
                else if (n.StartsWith("Mirror_Glass"))
                {
                    DMShapes.Tint(part, Glass, 0.05f, 0.6f);
                }
                else if (n.StartsWith("Rug"))
                {
                    DMShapes.Tint(part, Rug, 0.9f);
                }
                else if (n.StartsWith("Curtain"))
                {
                    DMShapes.Tint(part, Curtain, 0.9f);
                }
                else if (n.StartsWith("Cloth_") && int.TryParse(n.Substring(6), out int i) && i >= 0 && i < rackClothes.Length)
                {
                    rackClothes[i] = part;
                }
            }
            if (spot != null)
            {
                figure = new DMLookFigure(spot);
                lineup = new DMLineup(spot, lineupSpacing);
            }
            if (roomCamera != null)
            {
                oneCamera = roomCamera.transform.localPosition;
                oneCameraTurn = roomCamera.transform.localRotation;
            }
            SetRoomOn(false);
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>The room (walls, light, figure, camera) is only switched on while it is shown, so it costs nothing otherwise.</summary>
        void SetRoomOn(bool on)
        {
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(on);
            }
            if (roomCamera != null)
            {
                roomCamera.enabled = on;
            }
        }

        // LateUpdate: after every Update, so the camera switches in the same frame the screen opens or closes.
        void LateUpdate()
        {
            bool show = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current == DMOutGameScreen.Outfit;
            if (Showing != show)
            {
                SetRoomOn(show);
                // The player's own view is covered anyway: do not draw the waiting room behind it.
                if (DMViewCamera.Instance != null)
                {
                    DMViewCamera.Instance.Camera.enabled = !show;
                }
                yaw = 0f;
            }
            if (!show || figure == null)
            {
                return;
            }
            DMLook look = DMMyLook.Worn;
            if (figure.Dress(look))
            {
                DMWardrobeData all = DMWardrobeData.Current;
                for (int i = 0; i < rackClothes.Length && all.colors.Count > 0; i++)
                {
                    if (rackClothes[i] != null)
                    {
                        DMShapes.Tint(rackClothes[i], all.colors[DMMyLook.Wrap(look.color + i - 1, all.colors.Count)].clothes, 0.9f);
                    }
                }
            }
            DMOutfitView outfit = DMOutGameUI.Instance.OutfitView;
            // Another page starts with the face towards the camera.
            yaw = outfit.Page == page ? yaw + turnSpeed * Time.unscaledDeltaTime : 0f;
            page = outfit.Page;
            bool together = page == DMOutfitPage.Lineup && DMGameState.Instance != null;
            figure.SetOn(!together);
            lineup.SetOn(together);
            roomCamera.transform.localPosition = together ? lineupCamera : oneCamera;
            roomCamera.transform.localRotation = together ? Quaternion.Euler(lineupPitch, 0f, 0f) : oneCameraTurn;
            if (together)
            {
                lineup.Tick(DMGameState.Instance, turnSpeed);
                outfit.Lineup.Tick(DMGameState.Instance, lineup, roomCamera);
            }
            else if (page == DMOutfitPage.Cosmetics)
            {
                // All the way around: some hang on the back.
                figure.Spin(yaw);
            }
            else
            {
                figure.Turn(yaw);
            }
        }
    }
}
