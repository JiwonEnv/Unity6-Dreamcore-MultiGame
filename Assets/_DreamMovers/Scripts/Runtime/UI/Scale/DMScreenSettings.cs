using UnityEngine;

namespace DreamMovers
{
    /// <summary>The limits of the picture and size options (settings). One asset: Resources/DMScreen.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/UI/Screen Sizes (화면 크기 설정)", fileName = "DMScreen")]
    public class DMScreenSettings : ScriptableObject
    {
        const string ResourceName = "DMScreen";
        static DMScreenSettings current;

        [Tooltip("화면 크기와 글자 크기에서 가장 크게 고를 수 있는 값. 2 = 200%.")]
        [Range(1f, 2f)] public float largest = 2f;
        [Tooltip("고를 수 있는 값의 간격. 0.1 = 10%씩. 글자 크기 단계(UI_SizeSteps.uss)가 10%씩이라 그 배수로 둔다.")]
        [Range(0.1f, 0.5f)] public float step = 0.1f;
        [Tooltip("화면 크기와 글자 크기를 곱한 값의 끝. 이보다 커지면 글자를 줄여서 맞춘다. 화면은 이 크기까지 넘치지 않게 만들어 두었다.")]
        [Range(1f, 2f)] public float largestTogether = 2f;
        [Tooltip("둘을 곱한 값이 이만큼이 되면 좁은 화면용 배치(dm-compact)로 바꾼다.")]
        [Range(1f, 2f)] public float compactFrom = 1.4f;
        [Tooltip("화면 여백의 끝. 0.1 = 화면의 10%.")]
        [Range(0f, 0.2f)] public float largestMargin = 0.1f;
        [Tooltip("1080p에서 가장 작은 글자(px). 이보다 작은 글자는 이 크기로 쓴다.")]
        [Range(12f, 30f)] public float smallestText = 18f;

        [Tooltip("시야각에서 가장 좁게 고를 수 있는 값(가로, 도).")]
        [Range(60f, 90f)] public float narrowestView = 70f;
        [Tooltip("시야각에서 가장 넓게 고를 수 있는 값(가로, 도). 처음 값은 90이다.")]
        [Range(90f, 120f)] public float widestView = 110f;

        [Tooltip("밝기에서 가장 어둡게 고를 수 있는 값. 1 = 만든 그대로.")]
        [Range(0.5f, 1f)] public float darkest = 0.8f;
        [Tooltip("밝기에서 가장 밝게 고를 수 있는 값. 너무 올리면 어둠이 어둡지 않다.")]
        [Range(1f, 2f)] public float brightest = 1.5f;
        [Tooltip("밝기 그림의 어두움: 안 보여야 할 인형, 겨우 보여야 할 인형, 잘 보여야 할 인형 (0~255).")]
        public Vector3Int triedShades = new Vector3Int(3, 13, 34);
        [Tooltip("다른 창을 볼 때 1초에 그리는 장면 수. 방장이 뒤에 두어도 방은 그대로 돈다.")]
        [Range(15, 60)] public int framesInBackground = 30;

        public static DMScreenSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<DMScreenSettings>(ResourceName);
                    if (current == null)
                    {
                        Debug.LogError($"[DreamMovers] Resources/{ResourceName} is missing: using the default sizes");
                        current = CreateInstance<DMScreenSettings>();
                    }
                }
                return current;
            }
        }

        /// <summary>A saved size, on one of the steps the player can pick.</summary>
        public float Fit(float size) => Mathf.Clamp(1f + Mathf.Round((size - 1f) / step) * step, 1f, largest);

        public float FitView(float degrees) => Mathf.Clamp(degrees, narrowestView, widestView);

        public float FitBrightness(float brightness) => Mathf.Clamp(brightness, darkest, brightest);

        public float FitMargin(float margin) => Mathf.Clamp(margin, 0f, largestMargin);
    }
}
