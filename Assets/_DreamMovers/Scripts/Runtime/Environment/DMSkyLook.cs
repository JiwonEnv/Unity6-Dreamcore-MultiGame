using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Every value of one time-of-day look: sky gradient, horizon band, stars, high streaks, ambient light, fog,
    /// cloud colours and post-processing. DMSkyTimeProfile holds one; DMSkySettings blends two of them by time.
    /// Colours blend in Oklab (see Jelly Lab: RGB greys out between distant hues).
    /// </summary>
    [Serializable]
    public struct DMSkyLook
    {
        [Header("하늘 그라데이션")]
        [Tooltip("하늘 꼭대기 색")] public Color zenith;
        [Tooltip("중간 높이 색")] public Color mid;
        [Tooltip("지평선 색. 보통 안개 색과 같게 둡니다")] public Color horizon;
        [Tooltip("지평선 아래 색 (구름 바다 너머)")] public Color below;
        [Tooltip("중간 색이 오는 높이 (0 지평선 .. 1 꼭대기)"), Range(0.05f, 0.95f)] public float midHeight;
        [Tooltip("하늘 전체 밝기"), Range(0f, 4f)] public float exposure;

        [Header("지평선 빛 띠")]
        [ColorUsage(false, true)] public Color bandColor;
        [Range(0f, 2f)] public float bandIntensity;
        [Tooltip("띠 두께"), Range(0.01f, 0.5f)] public float bandWidth;
        [Tooltip("빛을 내는 천체 쪽으로 얼마나 더 밝아질지"), Range(0f, 4f)] public float bandFocus;

        [Header("별")]
        [Range(0f, 4f)] public float starIntensity;

        [Header("높은 구름 줄기")]
        public Color streakColor;
        [Range(0f, 1f)] public float streakAmount;
        [Tooltip("높을수록 줄기가 적어집니다"), Range(0f, 1f)] public float streakCover;

        [Header("주변광 (위 · 옆 · 아래)")]
        [ColorUsage(false, true)] public Color ambientSky;
        [ColorUsage(false, true)] public Color ambientEquator;
        [ColorUsage(false, true)] public Color ambientGround;

        [Header("안개 (멀리 있는 것이 하늘에 녹는 정도)")]
        public Color fogColor;
        [Tooltip("안개가 시작되는 거리 (m)")] public float fogStart;
        [Tooltip("완전히 안개 색이 되는 거리 (m)")] public float fogEnd;

        [Header("구름 색 (구름 바다 · 구름 덩어리 공용)")]
        [Tooltip("빛 받는 면")] public Color cloudLit;
        [Tooltip("그늘")] public Color cloudShade;
        [Tooltip("가장자리 빛"), ColorUsage(false, true)] public Color cloudRim;
        [Tooltip("바람 반짝이 색"), ColorUsage(false, true)] public Color moteColor;

        [Header("후처리 (볼륨)")]
        [Range(-3f, 3f)] public float postExposure;
        [Range(-50f, 50f)] public float contrast;
        [Range(-50f, 50f)] public float saturation;
        public Color colorFilter;
        [Range(0f, 3f)] public float bloomIntensity;
        [Range(0f, 2f)] public float bloomThreshold;
        public Color bloomTint;
        [Range(0f, 0.6f)] public float vignette;
        public Color vignetteColor;

        public static DMSkyLook Lerp(in DMSkyLook a, in DMSkyLook b, float t)
        {
            return new DMSkyLook
            {
                zenith = DMOklab.Lerp(a.zenith, b.zenith, t),
                mid = DMOklab.Lerp(a.mid, b.mid, t),
                horizon = DMOklab.Lerp(a.horizon, b.horizon, t),
                below = DMOklab.Lerp(a.below, b.below, t),
                midHeight = Mathf.Lerp(a.midHeight, b.midHeight, t),
                exposure = Mathf.Lerp(a.exposure, b.exposure, t),
                bandColor = DMOklab.Lerp(a.bandColor, b.bandColor, t),
                bandIntensity = Mathf.Lerp(a.bandIntensity, b.bandIntensity, t),
                bandWidth = Mathf.Lerp(a.bandWidth, b.bandWidth, t),
                bandFocus = Mathf.Lerp(a.bandFocus, b.bandFocus, t),
                starIntensity = Mathf.Lerp(a.starIntensity, b.starIntensity, t),
                streakColor = DMOklab.Lerp(a.streakColor, b.streakColor, t),
                streakAmount = Mathf.Lerp(a.streakAmount, b.streakAmount, t),
                streakCover = Mathf.Lerp(a.streakCover, b.streakCover, t),
                ambientSky = DMOklab.Lerp(a.ambientSky, b.ambientSky, t),
                ambientEquator = DMOklab.Lerp(a.ambientEquator, b.ambientEquator, t),
                ambientGround = DMOklab.Lerp(a.ambientGround, b.ambientGround, t),
                fogColor = DMOklab.Lerp(a.fogColor, b.fogColor, t),
                fogStart = Mathf.Lerp(a.fogStart, b.fogStart, t),
                fogEnd = Mathf.Lerp(a.fogEnd, b.fogEnd, t),
                cloudLit = DMOklab.Lerp(a.cloudLit, b.cloudLit, t),
                cloudShade = DMOklab.Lerp(a.cloudShade, b.cloudShade, t),
                cloudRim = DMOklab.Lerp(a.cloudRim, b.cloudRim, t),
                moteColor = DMOklab.Lerp(a.moteColor, b.moteColor, t),
                postExposure = Mathf.Lerp(a.postExposure, b.postExposure, t),
                contrast = Mathf.Lerp(a.contrast, b.contrast, t),
                saturation = Mathf.Lerp(a.saturation, b.saturation, t),
                colorFilter = DMOklab.Lerp(a.colorFilter, b.colorFilter, t),
                bloomIntensity = Mathf.Lerp(a.bloomIntensity, b.bloomIntensity, t),
                bloomThreshold = Mathf.Lerp(a.bloomThreshold, b.bloomThreshold, t),
                bloomTint = DMOklab.Lerp(a.bloomTint, b.bloomTint, t),
                vignette = Mathf.Lerp(a.vignette, b.vignette, t),
                vignetteColor = DMOklab.Lerp(a.vignetteColor, b.vignetteColor, t),
            };
        }
    }

    /// <summary>Oklab colour mixing for Unity colours (stored as sRGB). Same maths as DMSkyCommon.hlsl.</summary>
    public static class DMOklab
    {
        public static Color Lerp(Color a, Color b, float t)
        {
            Color la = a.linear;
            Color lb = b.linear;
            // HDR colours: mix the normalised colour in Oklab and the brightness linearly.
            float ia = Mathf.Max(1f, Mathf.Max(la.r, Mathf.Max(la.g, la.b)));
            float ib = Mathf.Max(1f, Mathf.Max(lb.r, Mathf.Max(lb.g, lb.b)));
            Vector3 oa = ToOklab(new Vector3(la.r, la.g, la.b) / ia);
            Vector3 ob = ToOklab(new Vector3(lb.r, lb.g, lb.b) / ib);
            Vector3 m = FromOklab(Vector3.Lerp(oa, ob, t)) * Mathf.Lerp(ia, ib, t);
            var linear = new Color(Mathf.Max(m.x, 0f), Mathf.Max(m.y, 0f), Mathf.Max(m.z, 0f), Mathf.Lerp(a.a, b.a, t));
            return linear.gamma;
        }

        static Vector3 ToOklab(Vector3 c)
        {
            float l = Cbrt(0.4122214708f * c.x + 0.5363325363f * c.y + 0.0514459929f * c.z);
            float m = Cbrt(0.2119034982f * c.x + 0.6806995451f * c.y + 0.1073969566f * c.z);
            float s = Cbrt(0.0883024619f * c.x + 0.2817188376f * c.y + 0.6299787005f * c.z);
            return new Vector3(
                0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s,
                1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s,
                0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s);
        }

        static Vector3 FromOklab(Vector3 lab)
        {
            float l = lab.x + 0.3963377774f * lab.y + 0.2158037573f * lab.z;
            float m = lab.x - 0.1055613458f * lab.y - 0.0638541728f * lab.z;
            float s = lab.x - 0.0894841775f * lab.y - 1.2914855480f * lab.z;
            l = l * l * l;
            m = m * m * m;
            s = s * s * s;
            return new Vector3(
                4.0767416621f * l - 3.3077115913f * m + 0.2309699292f * s,
                -1.2684380046f * l + 2.6097574011f * m - 0.3413193965f * s,
                -0.0041960863f * l - 0.7034186147f * m + 1.7076147010f * s);
        }

        static float Cbrt(float x) => Mathf.Pow(Mathf.Max(x, 0f), 1f / 3f);
    }
}
