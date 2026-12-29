using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Part: shows whoever is still up where the cotton balls of caught friends lie, and where the music box is when that
    /// is needed (<see cref="DMMusicBoxGuide"/>). Sits next to a UIDocument whose layout has a "rescue-marks" layer (UI_Friends.uxml); without this component
    /// nothing is drawn. Numbers and switches: <see cref="DMRescueSettings"/>.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class DMRescueMarks : MonoBehaviour
    {
        readonly List<DMSpotMark> marks = new List<DMSpotMark>();
        readonly HashSet<DMCottonBall> marked = new HashSet<DMCottonBall>();
        readonly DMMusicBoxGuide guide = new DMMusicBoxGuide();
        VisualElement layer;

        public static DMRescueMarks Instance { get; private set; }

        /// <summary>How many are up now.</summary>
        public int ShownCount { get; private set; }
        /// <summary>This one has its mark up: it needs no name tag.</summary>
        public static bool IsMarked(DMValuable item) => Instance != null && item is DMCottonBall ball && Instance.marked.Contains(ball);
        /// <summary>What the mark says (tests).</summary>
        public string TitleOf(int index) => marks[index].Title;

        void OnEnable()
        {
            Instance = this;
            layer = GetComponent<UIDocument>().rootVisualElement.Q("rescue-marks");
            marks.Clear();
        }

        void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // After the camera has moved.
        void LateUpdate()
        {
            ShownCount = 0;
            marked.Clear();
            DMGameState state = DMGameState.Instance;
            DMRescueSettings settings = state != null ? state.Settings.rescue : null;
            Camera view = DMViewCamera.Instance != null ? DMViewCamera.Instance.Camera : null;
            bool menu = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current != DMOutGameScreen.None;
            DMDoll doll = DMDoll.Local;
            if (settings != null && doll != null && state.RoundState == DMRoundState.Playing && layer != null && layer.panel != null && view != null && view.enabled && !menu)
            {
                DMValuable inHand = doll.Grab.HeldValuable;
                if (settings.showCaughtFriends)
                {
                    foreach (DMCottonBall ball in DMCottonBall.Balls)
                    {
                        if (ball != inHand && Mark(ball.DisplayName, ball.NumHolders > 0 ? DMText.Of("나르는 중") : string.Empty, ball.transform.position, settings, view))
                        {
                            marked.Add(ball);
                        }
                    }
                }
                bool friend = inHand != null && inHand.IsFriend;
                string note = guide.Note(friend, inHand != null && !friend && inHand.CanExtract, DMHudMoments.SawDelivery, state.EscapeOpen, Time.time, settings);
                // A message stands where the mark may be: it is read first. The way for a caught friend stays up.
                if (note != null && DMExtractionZone.Instance != null && (friend || !DMPrompts.IsMessageUp))
                {
                    Mark(DMText.Of("오르골"), note, DMExtractionZone.Instance.transform.position, settings, view);
                }
            }
            for (int i = ShownCount; i < marks.Count; i++)
            {
                marks[i].Hide();
            }
        }

        bool Mark(string name, string note, Vector3 position, DMRescueSettings settings, Camera view)
        {
            if (Vector3.Distance(view.transform.position, position) < settings.hideNearer)
            {
                return false;
            }
            if (ShownCount == marks.Count)
            {
                var made = new DMSpotMark();
                made.AddToClassList("point--rescue");
                marks.Add(made);
                layer.Add(made);
            }
            marks[ShownCount++].Show(name, note, position, view);
            return true;
        }
    }
}
