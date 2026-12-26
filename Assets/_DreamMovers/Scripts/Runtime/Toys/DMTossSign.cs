using UnityEngine;

namespace DreamMovers
{
    /// <summary>The board over the basket: the last hit for a moment, and otherwise the furthest one of this room.</summary>
    [RequireComponent(typeof(TextMesh))]
    public class DMTossSign : MonoBehaviour
    {
        [SerializeField] DMToySettings settings;

        TextMesh letters;
        DMTossBoard board;
        DMToss last;
        bool lastIsBest;
        float lastUntil;
        /// <summary>What it says now, to write only what changed.</summary>
        (DMToss toss, bool isLast) said = (default, true);

        void Awake() => letters = GetComponent<TextMesh>();

        void OnDestroy() => Watch(null);

        void Watch(DMTossBoard next)
        {
            if (board != null)
            {
                board.Scored -= OnScored;
            }
            board = next;
            if (board != null)
            {
                board.Scored += OnScored;
            }
        }

        void OnScored(DMToss toss, bool isBest)
        {
            last = toss;
            lastIsBest = isBest;
            lastUntil = Time.time + settings.shownSeconds;
        }

        void Update()
        {
            if (board != DMTossBoard.Instance)
            {
                Watch(DMTossBoard.Instance);
            }
            bool isLast = Time.time < lastUntil;
            DMToss toss = isLast ? last : board != null ? board.Best : default;
            if (said.isLast != isLast || !said.toss.Equals(toss))
            {
                said = (toss, isLast);
                letters.text = Say(toss, isLast);
            }
        }

        string Say(DMToss toss, bool isLast)
        {
            string name = toss.Name.ToString();
            if (isLast)
            {
                return lastIsBest ? DMText.With($"새 기록! {toss.Meters:0.0} m\n{name}") : DMText.With($"쏙! {toss.Meters:0.0} m\n{name}");
            }
            return toss.Meters > 0f ? DMText.With($"가장 멀리 {toss.Meters:0.0} m\n{name}") : DMText.Of("멀리서 던져\n넣어 보세요");
        }
    }
}
