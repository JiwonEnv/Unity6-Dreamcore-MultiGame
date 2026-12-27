using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// How something sees (<see cref="DMSightSense"/>). Not a cone: wide up close, narrow far away, and it notices slower
    /// the farther off and the more to the side something is (the rule of The Last of Us and the coffin shape of Splinter
    /// Cell: Blacklist, Game AI Pro 2, chapters 34 and 28). All curves are read at their own horizontal axis, so the shape
    /// can be drawn in the inspector. The first version is the candlestick butler's.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Sight (시야)", fileName = "DMSight_New")]
    public class DMSightSettings : ScriptableObject
    {
        [Header("눈 (머리에 눈 자리가 없는 몬스터만)")]
        [Tooltip("눈높이(m).")]
        [Min(0f)] public float eyeHeight = 1.78f;
        [Tooltip("눈이 몸 가운데보다 앞으로 나온 거리(m).")]
        [Min(0f)] public float eyeForward = 0.1f;

        [Header("시야 모양")]
        [Tooltip("가장 멀리 보이는 거리(m).")]
        [Min(0.1f)] public float range = 12f;
        [Tooltip("가로: 거리(m), 세로: 보는 쪽에서 좌우로 몇 도까지 보이는지. 가까우면 넓고 멀면 좁다.")]
        public AnimationCurve halfAngle = Line(0f, 105f, 1.5f, 100f, 3f, 72f, 6f, 44f, 9f, 24f, 12f, 11f);
        [Tooltip("아래로 내려다볼 수 있는 각도.")]
        [Range(0f, 90f)] public float lookDown = 75f;
        [Tooltip("위로 올려다볼 수 있는 각도.")]
        [Range(0f, 90f)] public float lookUp = 35f;
        [Tooltip("이 거리(m) 안에서는 위아래 한계를 보지 않는다. 발밑의 인형도 느낀다.")]
        [Min(0f)] public float closeRange = 1.5f;

        [Header("알아채는 빠르기 (1 = 보통, 2 = 두 배 빠름)")]
        [Tooltip("가로: 거리(m). 가까우면 거의 바로, 멀면 아주 천천히.")]
        public AnimationCurve distanceRate = Line(0f, 6f, 1f, 4f, 2f, 1.9f, 3f, 1.1f, 6f, 0.55f, 9f, 0.3f, 12f, 0.14f);
        [Tooltip("가로: 한가운데(0)에서 시야 끝(1)까지. 가장자리로 갈수록 느리다.")]
        public AnimationCurve edgeRate = Line(0f, 1f, 0.35f, 1f, 0.7f, 0.55f, 1f, 0.2f);

        [Header("가려진 몸")]
        [Tooltip("켜면 몸이 많이 가려질수록 느리게 알아챈다. 끄면 조금만 보여도 다 보이는 것으로 친다.")]
        public bool partialBody = true;
        [Tooltip("보이는 몸이 이 비율보다 적으면 알아채지 못한다. (추격 중에는 조금만 보여도 놓치지 않는다)")]
        [Range(0f, 1f)] public float minVisible = 0.15f;
        [Tooltip("가로: 보이는 몸의 비율(0~1).")]
        public AnimationCurve visibleRate = Line(0f, 0f, 0.15f, 0.35f, 0.5f, 0.65f, 1f, 1f);

        /// <summary>Is this far to the side still in its view at that distance? edge: 0 straight ahead, 1 at the very edge.</summary>
        /// <param name="aside">Degrees from where it looks.</param>
        public bool IsWithin(float distance, float aside, out float edge)
        {
            float wide = halfAngle.Evaluate(distance);
            edge = wide > 0f ? aside / wide : 1f;
            return aside <= wide;
        }

        /// <summary>How fast it notices what is in view: 1 is an ordinary look at 3 m or so.</summary>
        /// <param name="atEdge">From <see cref="edgeRate"/>, of the part of the body nearest to the middle of its view.</param>
        /// <param name="visible">0..1, how much of the body is in view.</param>
        public float Rate(float distance, float atEdge, float visible) =>
            distanceRate.Evaluate(distance) * atEdge * (partialBody ? visibleRate.Evaluate(visible) : 1f);

        /// <summary>Straight lines between the points: what is written is what happens, no overshoot.</summary>
        public static AnimationCurve Line(params float[] timesAndValues)
        {
            var keys = new Keyframe[timesAndValues.Length / 2];
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i] = new Keyframe(timesAndValues[i * 2], timesAndValues[i * 2 + 1]);
            }
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i].inTangent = i > 0 ? Slope(keys[i - 1], keys[i]) : 0f;
                keys[i].outTangent = i < keys.Length - 1 ? Slope(keys[i], keys[i + 1]) : 0f;
            }
            return new AnimationCurve(keys);
        }

        static float Slope(Keyframe a, Keyframe b) => (b.value - a.value) / (b.time - a.time);
    }
}
