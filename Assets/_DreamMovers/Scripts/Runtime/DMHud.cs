using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A short message to this player (<see cref="DMPrompts"/> writes it), and the dream collapse value (global shader float
    /// _DreamCollapse) the oil pastel shader will read: full color while the dream lasts, a bare sketch once it is lost.
    /// Ported from the UE5 ADMHUD.
    /// </summary>
    public class DMHud : MonoBehaviour
    {
        static readonly int CollapseId = Shader.PropertyToID("_DreamCollapse");

        static string message;
        static float messageUntil;

        float collapse;

        public static DMHud Instance { get; private set; }

        /// <summary>Current value given to the oil pastel shader.</summary>
        public float Collapse => collapse;

        /// <summary>The message still to be read, or null.</summary>
        public static string Message => Time.time < messageUntil ? message : null;

        /// <summary>A short line in the upper middle for a few seconds (server messages to this player).</summary>
        public static void ShowMessage(string text)
        {
            message = text;
            messageUntil = Time.time + 3f;
        }

        void Awake()
        {
            Instance = this;
            // What was said in the last scene is not about this one.
            messageUntil = 0f;
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            Shader.SetGlobalFloat(CollapseId, 0f);
        }

        void Update()
        {
            UpdateDreamCollapse(Time.deltaTime);
        }

        void UpdateDreamCollapse(float deltaTime)
        {
            DMGameState state = DMGameState.Instance;
            // The dream is lost: only the sketch is left.
            float target = state != null && state.RoundState == DMRoundState.Failed ? 1f : 0f;
            // Same easing as UE FInterpTo at speed 1.5.
            collapse = Mathf.Lerp(collapse, target, Mathf.Clamp01(deltaTime * 1.5f));
            // The player may tone the fade down (accessibility); Collapse itself keeps the designed value.
            Shader.SetGlobalFloat(CollapseId, collapse * DMSettings.Current.collapseIntensity);
        }

        /// <summary>Tests: jump straight to the current target instead of easing.</summary>
        public void SnapCollapse()
        {
            UpdateDreamCollapse(1f);
        }
    }
}
