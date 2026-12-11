using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DreamMovers
{
    /// <summary>
    /// A whole sky world as one shareable asset: which time-of-day profile applies at which hour, and which sky
    /// objects are in the sky. Between two keys the looks blend; the list wraps around midnight.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Sky/Sky Settings (월드 하늘 설정)", fileName = "DMSkySettings_New")]
    public class DMSkySettings : ScriptableObject
    {
        public const int MaxBodies = 4;

        [Serializable]
        public struct TimeKey
        {
            [Tooltip("이 프로필이 그대로 보이는 시각"), Range(0f, 24f)] public float hour;
            public DMSkyTimeProfile profile;
        }

        [Tooltip("시각별 프로필. 순서는 상관없습니다")] public List<TimeKey> keys = new List<TimeKey>();
        [Tooltip("하늘의 천체 (최대 4개). 위에 있을수록 앞에 그려집니다")] public List<DMSkyBody> bodies = new List<DMSkyBody>();

        [Tooltip("톤매핑. 파스텔 색을 그대로 쓰려면 None (Neutral·ACES는 흰색을 회색으로 눌러요)")]
        public TonemappingMode tonemapping = TonemappingMode.None;

        readonly List<TimeKey> sorted = new List<TimeKey>();

        /// <summary>The blended look at this hour (0..24). False when there is no usable key.</summary>
        public bool Evaluate(float hour, out DMSkyLook look)
        {
            sorted.Clear();
            foreach (TimeKey key in keys)
            {
                if (key.profile != null)
                {
                    sorted.Add(key);
                }
            }
            look = default;
            if (sorted.Count == 0)
            {
                return false;
            }
            if (sorted.Count == 1)
            {
                look = sorted[0].profile.look;
                return true;
            }
            sorted.Sort((x, y) => x.hour.CompareTo(y.hour));
            hour = Mathf.Repeat(hour, 24f);

            // the last key at or before this hour, wrapping to the latest key of the previous day
            int previous = sorted.Count - 1;
            for (int i = 0; i < sorted.Count; i++)
            {
                if (sorted[i].hour <= hour)
                {
                    previous = i;
                }
            }
            int next = (previous + 1) % sorted.Count;
            float span = Mathf.Repeat(sorted[next].hour - sorted[previous].hour, 24f);
            float into = Mathf.Repeat(hour - sorted[previous].hour, 24f);
            float t = span < 0.0001f ? 0f : Mathf.SmoothStep(0f, 1f, into / span);
            look = DMSkyLook.Lerp(sorted[previous].profile.look, sorted[next].profile.look, t);
            return true;
        }

        void OnValidate()
        {
            if (bodies.Count > MaxBodies)
            {
                Debug.LogWarning($"[DreamMovers] {name}: 천체는 {MaxBodies}개까지만 그립니다.", this);
            }
            DMSkyTimeProfile.RaiseChanged();
        }
    }
}
