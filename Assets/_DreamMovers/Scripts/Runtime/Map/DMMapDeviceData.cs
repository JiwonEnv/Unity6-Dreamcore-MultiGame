using UnityEngine;

namespace DreamMovers
{
    /// <summary>A map to hold in the hand (<see cref="DMMapDevice"/>). What the map tells is in <see cref="DMMapSettings"/>.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Map/Device (지도 기계)", fileName = "DMMapDevice_New")]
    public class DMMapDeviceData : DMHandToolData
    {
        [Header("지도 화면")]
        [Tooltip("지도 화면의 한 변(m).")]
        [Range(0.1f, 1f)] public float screenSize = 0.4f;
        [Tooltip("기계의 어디에 있는지(m). 뒤(-Z)가 드는 사람 쪽이다.")]
        public Vector3 screenPosition = new Vector3(0f, 0f, -0.016f);

        [Header("펼친 모양")]
        [Tooltip("펼치고 있는 동안 손에 든 자리(m).")]
        public Vector3 openPosition = new Vector3(0f, 0f, 0.5f);
        public Vector3 openEuler = Vector3.zero;
        [Tooltip("펼치고 접는 데 걸리는 시간(초).")]
        [Range(0.05f, 1f)] public float openSeconds = 0.2f;
        [Tooltip("펼칠 때 나는 소리. 몬스터에게는 들리지 않는다.")]
        public DMSoundCue openSound = DMSoundCue.None;
    }
}
