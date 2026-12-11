using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// One object in the sky (sun, moon, ...): whether it shows, where it is over the day, how it looks and whether
    /// it lights the world. Azimuth 0 = +Z (north), 90 = +X (east). Hours run 0..24.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Sky/Sky Object (천체)", fileName = "DMSkyBody_New")]
    public class DMSkyBody : ScriptableObject
    {
        [Tooltip("끄면 하늘에서 사라지고 빛도 내지 않습니다")] public bool visible = true;

        [Header("모양")]
        [Tooltip("원반 색"), ColorUsage(false, true)] public Color discColor = Color.white;
        [Tooltip("원반 반지름 (도). 해는 약 0.27°지만 그림처럼 크게 그립니다"), Range(0.1f, 30f)] public float radius = 3f;
        [Tooltip("가장자리 부드러움 (반지름 대비)"), Range(0.005f, 0.5f)] public float edgeSoftness = 0.06f;
        [Tooltip("가장자리 쪽을 살짝 어둡게 칠하는 정도"), Range(0f, 1f)] public float faceShading = 0.5f;
        [Tooltip("번짐 색"), ColorUsage(false, true)] public Color glowColor = Color.white;
        [Tooltip("번짐 세기"), Range(0f, 4f)] public float glowIntensity = 0.5f;
        [Tooltip("번짐이 퍼지는 각도 (도)"), Range(0.5f, 90f)] public float glowSize = 12f;

        [Header("위치 (하루 동안 도는 길)")]
        [Tooltip("켜면 시간과 상관없이 아래 고정 방향에 둡니다")] public bool fixedDirection;
        [Range(0f, 360f)] public float fixedAzimuth = 250f;
        [Range(-10f, 90f)] public float fixedElevation = 25f;
        [Tooltip("뜨는 시각"), Range(0f, 24f)] public float riseHour = 6f;
        [Tooltip("지는 시각"), Range(0f, 24f)] public float setHour = 19.5f;
        [Tooltip("뜰 때 방위 (도)"), Range(0f, 360f)] public float riseAzimuth = 100f;
        [Tooltip("질 때 방위 (도)"), Range(0f, 360f)] public float setAzimuth = 260f;
        [Tooltip("가장 높이 올라가는 고도 (도)"), Range(1f, 90f)] public float peakElevation = 60f;
        [Tooltip("지평선 근처에서 나타나고 사라지는 폭 (도)"), Range(0.1f, 15f)] public float horizonFade = 3f;

        [Header("빛")]
        [Tooltip("월드를 비추는 방향광을 낼지")] public bool castsLight = true;
        public Color lightColor = Color.white;
        [Range(0f, 8f)] public float lightIntensity = 1.2f;
        [Tooltip("빛이 최대가 되는 고도 (도). 낮게 뜨면 약해집니다"), Range(0.5f, 60f)] public float fullLightElevation = 12f;
        public LightShadows shadows = LightShadows.Soft;

        /// <summary>Direction toward the object at this hour, its elevation in degrees and visibility 0..1.</summary>
        public Vector3 Evaluate(float hour, out float elevation, out float visibility)
        {
            float azimuth;
            if (fixedDirection)
            {
                azimuth = fixedAzimuth;
                elevation = fixedElevation;
            }
            else
            {
                float day = Mathf.Repeat(setHour - riseHour, 24f);
                if (day < 0.01f)
                {
                    day = 24f;
                }
                float since = Mathf.Repeat(hour - riseHour, 24f);
                if (since <= day)
                {
                    float f = since / day;
                    elevation = Mathf.Sin(f * Mathf.PI) * peakElevation;
                    azimuth = Mathf.LerpAngle(riseAzimuth, setAzimuth, f);
                }
                else
                {
                    float g = (since - day) / Mathf.Max(24f - day, 0.01f);
                    elevation = -Mathf.Sin(g * Mathf.PI) * peakElevation;
                    azimuth = Mathf.LerpAngle(setAzimuth, riseAzimuth + 360f, g);
                }
            }
            visibility = visible ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-horizonFade, horizonFade, elevation)) : 0f;
            float az = azimuth * Mathf.Deg2Rad;
            float el = elevation * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));
        }

        /// <summary>Directional light intensity at this elevation and visibility.</summary>
        public float LightAt(float elevation, float visibility)
        {
            if (!visible || !castsLight)
            {
                return 0f;
            }
            return lightIntensity * visibility * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elevation / fullLightElevation));
        }

        void OnValidate() => DMSkyTimeProfile.RaiseChanged();
    }
}
