using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The four clowns on their podiums, seen through their own camera while the character select screen is up. The
    /// stage is a closed room of its own under the waiting room, so nobody walking around ever sees it. Local only:
    /// each machine dresses the figures from the synced player list (a character someone has wears their clothes).
    /// The figure this player has turns slowly and stands taller, ones other players have are dimmed.
    /// </summary>
    public class DMCharacterStage : MonoBehaviour
    {
        public static DMCharacterStage Instance { get; private set; }

        [Tooltip("One per character, in DMCharacters order. The figure stands on top of each.")]
        [SerializeField] Transform[] podiums;
        [SerializeField] Camera stageCamera;
        [Tooltip("Height of the podium tops above their transforms (m).")]
        [SerializeField] float podiumHeight = 0.3f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color Dim = new Color(0.25f, 0.25f, 0.27f);

        readonly List<Figure> figures = new List<Figure>();

        class Figure
        {
            public Transform Root;
            public MeshRenderer Torso;
            public MeshRenderer Head;
            public readonly List<Renderer> Parts = new List<Renderer>();
            public readonly List<Color> PartColors = new List<Color>();
            public Color TorsoColor;
            public Color HeadColor;
            public int DressedAs = -1;
            public float Brightness = -1f;
            public float Yaw;
            public float Lift;
        }

        /// <summary>The stage camera is showing (the select screen is up).</summary>
        public bool Showing => stageCamera != null && stageCamera.enabled;

        void Awake()
        {
            Instance = this;
            if (stageCamera != null)
            {
                stageCamera.enabled = false;
            }
            if (podiums == null)
            {
                return;
            }
            for (int i = 0; i < podiums.Length && i < DMCharacters.Count; i++)
            {
                if (podiums[i] == null)
                {
                    continue;
                }
                var root = new GameObject($"Figure_{DMCharacters.All[i].Id}").transform;
                root.SetParent(podiums[i], false);
                root.localPosition = new Vector3(0f, podiumHeight, 0f);
                var figure = new Figure { Root = root };
                // The same body as a doll standing (DMDoll.FitBody).
                figure.Torso = DMShapes.AddPart(root, "Torso", DMShape.Cylinder, new Vector3(0f, 0.4f, 0f), new Vector3(0.5f, 0.8f, 0.5f), Color.white);
                figure.Head = DMShapes.AddPart(root, "Head", DMShape.Sphere, new Vector3(0f, 1f, 0f), Vector3.one * 0.45f, Color.white);
                DressFigure(figure, i, 0, 0);
                figures.Add(figure);
            }
            SetStageOn(false);
        }

        /// <summary>
        /// The stage (its room, light, figures and camera) is only switched on while the select screen shows it, so
        /// it costs nothing the rest of the time (a light under the floor would still be drawn for the room's view).
        /// </summary>
        void SetStageOn(bool on)
        {
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(on);
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // LateUpdate: after every Update, so the camera switches in the same frame the screen opens or closes.
        void LateUpdate()
        {
            bool show = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current == DMOutGameScreen.CharacterSelect;
            if (stageCamera != null && stageCamera.enabled != show)
            {
                SetStageOn(show);
                stageCamera.enabled = show;
                // The player's own view is covered anyway: do not draw the room twice.
                if (DMViewCamera.Instance != null)
                {
                    DMViewCamera.Instance.Camera.enabled = !show;
                }
            }
            if (!show)
            {
                return;
            }
            int mine = DMCharacterSelect.Current;
            DMGameState state = DMGameState.Instance;
            for (int i = 0; i < figures.Count; i++)
            {
                Figure figure = figures[i];
                // Whoever has the character shows it in their clothes; a free one wears the first set.
                int outfit = 0;
                int hat = 0;
                ulong owner = state != null ? state.OwnerOf(i) : DMGameState.NoOwner;
                if (owner != DMGameState.NoOwner && state.TryGetPlayer(owner, out DMPlayerEntry entry))
                {
                    outfit = entry.Outfit;
                    hat = entry.Hat;
                }
                DressFigure(figure, i, outfit, hat);
                bool isMine = i == mine;
                bool taken = DMCharacterSelect.TakenByOther(i);
                // Face the camera, except the picked one, which turns to show itself all round.
                float faceYaw = FacingCamera(figure.Root);
                figure.Yaw = isMine ? figure.Yaw + 45f * Time.unscaledDeltaTime : Mathf.MoveTowardsAngle(figure.Yaw, faceYaw, 360f * Time.unscaledDeltaTime);
                figure.Lift = Mathf.MoveTowards(figure.Lift, isMine ? 0.12f : 0f, Time.unscaledDeltaTime);
                figure.Root.rotation = Quaternion.Euler(0f, figure.Yaw, 0f);
                figure.Root.localPosition = new Vector3(0f, podiumHeight + figure.Lift, 0f);
                Shade(figure, i, taken ? 0.35f : 1f);
            }
        }

        float FacingCamera(Transform root)
        {
            if (stageCamera == null)
            {
                return root.eulerAngles.y;
            }
            Vector3 toCamera = stageCamera.transform.position - root.position;
            toCamera.y = 0f;
            return toCamera.sqrMagnitude > 0.001f ? Quaternion.LookRotation(toCamera).eulerAngles.y : root.eulerAngles.y;
        }

        /// <summary>Puts the clothes on (only when they changed) and remembers the colors, for dimming.</summary>
        static void DressFigure(Figure figure, int character, int outfit, int hat)
        {
            int look = outfit * DMCharacters.HatCount + hat;
            if (look == figure.DressedAs)
            {
                return;
            }
            figure.DressedAs = look;
            DMCharacters.Dress(character, outfit, hat, figure.Torso, figure.Head, figure.Parts);
            var block = new MaterialPropertyBlock();
            figure.Torso.GetPropertyBlock(block);
            figure.TorsoColor = block.GetColor(BaseColor);
            figure.Head.GetPropertyBlock(block);
            figure.HeadColor = block.GetColor(BaseColor);
            figure.PartColors.Clear();
            foreach (Renderer part in figure.Parts)
            {
                part.GetPropertyBlock(block);
                figure.PartColors.Add(block.GetColor(BaseColor));
            }
            figure.Brightness = -1f;
        }

        /// <summary>Full color (1) or dimmed toward gray (a character someone else has).</summary>
        static void Shade(Figure figure, int character, float brightness)
        {
            if (Mathf.Approximately(figure.Brightness, brightness))
            {
                return;
            }
            figure.Brightness = brightness;
            DMShapes.Tint(figure.Torso, Color.Lerp(Dim, figure.TorsoColor, brightness));
            DMShapes.Tint(figure.Head, Color.Lerp(Dim, figure.HeadColor, brightness));
            for (int i = 0; i < figure.Parts.Count; i++)
            {
                DMShapes.Tint(figure.Parts[i], Color.Lerp(Dim, figure.PartColors[i], brightness));
            }
        }

        /// <summary>Where a character's name tag goes on the select screen (above the figure), in panel coordinates.</summary>
        public bool TryGetTagPoint(int character, IPanel panel, out Vector2 point)
        {
            point = default;
            if (stageCamera == null || panel == null || podiums == null || character < 0 || character >= podiums.Length || podiums[character] == null)
            {
                return false;
            }
            Vector3 world = podiums[character].position + Vector3.up * (podiumHeight + 1.75f);
            if (stageCamera.WorldToViewportPoint(world).z <= 0f)
            {
                return false;
            }
            point = RuntimePanelUtils.CameraTransformWorldToPanel(panel, world, stageCamera);
            return true;
        }
    }
}
