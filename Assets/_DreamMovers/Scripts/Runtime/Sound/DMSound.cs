using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One sound: its recordings and how it is played. Swapping the clips here changes it everywhere.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Sound (소리)", fileName = "DMSound_New")]
    public class DMSound : ScriptableObject
    {
        [Tooltip("소리 파일. 여러 개면 매번 하나를 무작위로 고른다. 비어 있으면 소리가 나지 않는다.")]
        public List<AudioClip> clips = new List<AudioClip>();
        [Range(0f, 1f)] public float volume = 0.8f;
        [Tooltip("재생할 때마다 이 범위에서 높낮이를 바꾼다. 1이 원래 높이.")]
        public Vector2 pitch = new Vector2(0.95f, 1.05f);
        [Tooltip("켜면 거리와 방향이 없이 고르게 들린다 (화면 소리, 음악, 결과).")]
        public bool flat;
        [Tooltip("켜면 설정의 음악 음량을 따른다. 끄면 효과음 음량.")]
        public bool music;

        [Header("소리 자막 (설정 > 접근성에서 켠 사람에게만)")]
        [Tooltip("들렸을 때 화면에 적는 말. 비어 있으면 적지 않는다.")]
        public string caption;
        [Tooltip("켜면 위험한 소리로 눈에 띄게 적는다.")]
        public bool captionDanger;

        [Header("거리 (m) · 고르게 들리는 소리에는 쓰지 않음")]
        [Tooltip("여기까지는 가장 크게 들린다.")]
        [Min(0.1f)] public float fullUntil = 1.5f;
        [Tooltip("여기부터는 들리지 않는다.")]
        [Min(0.2f)] public float silentFrom = 20f;

        [Header("한꺼번에 많이 날 때")]
        [Tooltip("같은 소리가 동시에 날 수 있는 수. 넘으면 새 소리를 내지 않는다.")]
        [Min(1)] public int atOnce = 4;
        [Tooltip("같은 소리 사이의 최소 간격(초).")]
        [Min(0f)] public float gapSeconds = 0.03f;

        public AudioClip AnyClip => clips.Count > 0 ? clips[Random.Range(0, clips.Count)] : null;

        /// <summary>The player's volume for this kind of sound (the master volume is on the listener).</summary>
        public float SettingsVolume => music ? DMSettings.Current.musicVolume : DMSettings.Current.effectsVolume;

        void OnValidate() => silentFrom = Mathf.Max(silentFrom, fullUntil + 0.1f);
    }
}
