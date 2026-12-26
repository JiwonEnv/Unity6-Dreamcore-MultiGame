using UnityEngine;

namespace DreamMovers
{
    /// <summary>How taking pictures works (<see cref="DMPhotoCamera"/>). One asset: Resources/DMPhoto.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/UI/Photo (사진 찍기)", fileName = "DMPhoto")]
    public class DMPhotoSettings : ScriptableObject
    {
        const string ResourceName = "DMPhoto";
        static DMPhotoSettings current;

        [Tooltip("끄면 일시정지 화면에서 '사진 찍기'가 사라진다.")]
        public bool on = true;

        [Header("카메라")]
        [Tooltip("처음 자리에서 이만큼(m)까지만 멀어질 수 있다. 크게 하면 사진기로 다음 방을 미리 살펴볼 수 있다.")]
        [Range(1f, 30f)] public float reach = 6f;
        [Tooltip("움직이는 빠르기(m/s).")]
        [Range(0.5f, 10f)] public float speed = 2f;
        [Tooltip("달리기 키를 누르고 있을 때 몇 배로 빨라지는지.")]
        [Range(1f, 5f)] public float fast = 2.5f;
        [Tooltip("벽과 이만큼(m)은 떨어진다.")]
        [Range(0.05f, 0.4f)] public float wallGap = 0.12f;
        [Tooltip("가장 당겼을 때와 가장 넓을 때의 시야각(위아래, 도).")]
        public Vector2 zoom = new Vector2(15f, 80f);
        [Tooltip("휠 한 칸에 바뀌는 시야각(도). 게임패드는 1초에 이것의 10배.")]
        [Range(1f, 10f)] public float zoomStep = 4f;
        [Tooltip("내 인형에서 이만큼(m) 떨어지면 내 인형이 보인다.")]
        [Range(0f, 2f)] public float showBodyFrom = 0.6f;

        [Header("사진")]
        [Tooltip("화면 크기의 몇 배로 저장하는지. 2면 가로와 세로가 두 배라 더 또렷하지만 찍을 때 잠깐 멈춘다.")]
        [Range(1, 4)] public int sizeTimes = 1;
        [Tooltip("저장했다는 말이 떠 있는 시간(초).")]
        [Range(1f, 10f)] public float noteSeconds = 4f;

        public static DMPhotoSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<DMPhotoSettings>(ResourceName);
                    if (current == null)
                    {
                        Debug.LogError($"[DreamMovers] Resources/{ResourceName} is missing: using the default values for pictures");
                        current = CreateInstance<DMPhotoSettings>();
                    }
                }
                return current;
            }
        }
    }
}
