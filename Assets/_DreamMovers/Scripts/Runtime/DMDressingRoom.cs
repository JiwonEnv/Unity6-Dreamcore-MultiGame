using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The dressing room the waiting room's wardrobe opens: a small closed room of its own far under the waiting room
    /// (nobody walking around sees it), with this player's character on a round rug, seen through its own camera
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

        static readonly Color Wood = new Color(0.45f, 0.28f, 0.18f);
        static readonly Color Brass = new Color(0.85f, 0.7f, 0.3f);
        static readonly Color Glass = new Color(0.55f, 0.65f, 0.75f);
        static readonly Color Rug = new Color(0.55f, 0.22f, 0.28f);
        static readonly Color Curtain = new Color(0.35f, 0.18f, 0.32f);

        Transform figure;
        MeshRenderer torso;
        MeshRenderer head;
        readonly List<Renderer> parts = new List<Renderer>();
        /// <summary>The three pieces on the rack: they show the character's three color sets.</summary>
        readonly Renderer[] rackClothes = new Renderer[DMCharacters.OutfitCount];
        int dressedAs = -1;
        float yaw;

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
                figure = new GameObject("Figure").transform;
                figure.SetParent(spot, false);
                // The same body as a doll standing (DMDoll.FitBody).
                torso = DMShapes.AddPart(figure, "Torso", DMShape.Cylinder, new Vector3(0f, 0.4f, 0f), new Vector3(0.5f, 0.8f, 0.5f), Color.white);
                head = DMShapes.AddPart(figure, "Head", DMShape.Sphere, new Vector3(0f, 1f, 0f), Vector3.one * 0.45f, Color.white);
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
            int character = DMCharacterSelect.Current;
            if (!DMCharacters.IsValid(character))
            {
                return;
            }
            DMCharacterSelect.GetOutfit(out int outfit, out int hat);
            int look = (character * DMCharacters.OutfitCount + outfit) * DMCharacters.HatCount + hat;
            if (look != dressedAs)
            {
                dressedAs = look;
                DMCharacters.Dress(character, outfit, hat, torso, head, parts);
                for (int i = 0; i < rackClothes.Length; i++)
                {
                    if (rackClothes[i] != null)
                    {
                        DMShapes.Tint(rackClothes[i], DMCharacters.GetOutfit(character, i).Main, 0.9f);
                    }
                }
            }
            // Facing the camera (180° from the spot's forward), swaying 60° either way to show the sides of the clothes and hat.
            yaw += turnSpeed * Time.unscaledDeltaTime;
            figure.localRotation = Quaternion.Euler(0f, 180f + Mathf.Sin(yaw * Mathf.Deg2Rad) * 60f, 0f);
        }
    }
}
