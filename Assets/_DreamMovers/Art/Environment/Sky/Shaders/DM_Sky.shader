// Dream Movers sky (skybox). Layers, bottom to top, each with its own toggle:
//   1 gradient (horizon -> mid -> zenith, mixed in Oklab)   2 horizon glow band   3 stars
//   4 sky objects (sun, moon, ... up to 4 discs with glow)   5 high cloud streaks
// Every value is normally driven by DMSkyWorld from ScriptableObject profiles; the properties below are only
// the defaults you see before a DMSkyWorld writes to the material.
Shader "Dream Movers/Sky/Sky"
{
    Properties
    {
        [Header(Gradient)]
        _SkyZenithColor ("Zenith", Color) = (0.62, 0.55, 0.82, 1)
        _SkyMidColor ("Mid", Color) = (0.86, 0.66, 0.84, 1)
        _SkyHorizonColor ("Horizon", Color) = (1.0, 0.80, 0.78, 1)
        _SkyBelowColor ("Below Horizon", Color) = (0.92, 0.74, 0.80, 1)
        _SkyMidHeight ("Mid Height (0 horizon .. 1 zenith)", Range(0.05, 0.95)) = 0.3
        _SkyExposure ("Exposure", Range(0, 4)) = 1

        [Header(Horizon Band)]
        [Toggle] _UseBand ("Use Band", Float) = 1
        _BandColor ("Band Color", Color) = (1.0, 0.82, 0.70, 1)
        _BandIntensity ("Band Intensity", Range(0, 2)) = 0.45
        _BandWidth ("Band Width", Range(0.01, 0.5)) = 0.12
        _BandFocus ("Band Focus Toward Light", Range(0, 4)) = 1.2

        [Header(Stars)]
        [Toggle] _UseStars ("Use Stars", Float) = 1
        _StarColor ("Warm Star Tint", Color) = (1.0, 0.86, 0.72, 1)
        _StarIntensity ("Star Intensity", Range(0, 4)) = 0.6
        _StarDensity ("Star Density", Range(20, 400)) = 140
        _StarChance ("Star Chance", Range(0, 1)) = 0.35
        _StarSize ("Star Size", Range(0.01, 0.3)) = 0.09
        _StarTwinkle ("Twinkle Speed", Range(0, 6)) = 1.4
        _StarHorizonFade ("Fade Near Horizon", Range(0.01, 1)) = 0.3

        [Header(Sky Objects)]
        [Toggle] _UseBodies ("Use Sky Objects", Float) = 1

        [Header(High Cloud Streaks)]
        [Toggle] _UseStreaks ("Use Streaks", Float) = 1
        _StreakColor ("Streak Color", Color) = (1.0, 0.88, 0.90, 1)
        _StreakAmount ("Streak Amount", Range(0, 1)) = 0.45
        _StreakCover ("Streak Cover (higher = fewer)", Range(0, 1)) = 0.55
        _StreakScale ("Streak Scale", Range(0.1, 8)) = 1.2
        _StreakSpeed ("Streak Speed", Range(0, 0.2)) = 0.01
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "DMSkyCommon.hlsl"

            #define DM_MAX_BODIES 4

            CBUFFER_START(UnityPerMaterial)
                half4 _SkyZenithColor, _SkyMidColor, _SkyHorizonColor, _SkyBelowColor;
                float _SkyMidHeight, _SkyExposure;
                float _UseBand; half4 _BandColor; float _BandIntensity, _BandWidth, _BandFocus;
                float _UseStars; half4 _StarColor; float _StarIntensity, _StarDensity, _StarChance, _StarSize, _StarTwinkle, _StarHorizonFade;
                float _UseBodies;
                float _UseStreaks; half4 _StreakColor; float _StreakAmount, _StreakCover, _StreakScale, _StreakSpeed;
            CBUFFER_END

            // Written by DMSkyWorld every time it applies (not material properties).
            float4 _DMBodyDir[DM_MAX_BODIES];     // xyz direction toward the object, w visibility 0..1
            float4 _DMBodyColor[DM_MAX_BODIES];   // rgb disc colour, w angular radius (radians)
            float4 _DMBodyGlow[DM_MAX_BODIES];    // rgb glow colour * intensity, w glow falloff (radians)
            float4 _DMBodyShape[DM_MAX_BODIES];   // x edge softness (fraction of radius), y face shading 0..1
            float _DMBodyCount;
            float4 _DMBandFocusDir;               // xyz direction of the brightest lit object, w weight

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dirOS : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.dirOS = input.positionOS.xyz;
                return o;
            }

            float3 Gradient(float y)
            {
                if (y < 0.0)
                {
                    return DMMixOklab(_SkyHorizonColor.rgb, _SkyBelowColor.rgb, saturate(-y * 4.0));
                }
                float t = sqrt(saturate(y));
                if (t < _SkyMidHeight)
                {
                    return DMMixOklab(_SkyHorizonColor.rgb, _SkyMidColor.rgb, t / _SkyMidHeight);
                }
                return DMMixOklab(_SkyMidColor.rgb, _SkyZenithColor.rgb, (t - _SkyMidHeight) / (1.0 - _SkyMidHeight));
            }

            float Stars(float3 dir)
            {
                float3 p = dir * _StarDensity;
                float3 cell = floor(p);
                float3 h = DMHash33(cell);
                if (h.x > _StarChance)
                {
                    return 0.0;
                }
                float3 starPos = cell + 0.2 + DMHash33(cell + 19.19) * 0.6;
                float d = length(p - starPos);
                float size = _StarSize * lerp(0.5, 1.3, h.y);
                float core = smoothstep(size, 0.0, d);
                float twinkle = 0.65 + 0.35 * sin(_Time.y * _StarTwinkle * (0.6 + h.z * 1.6) + h.y * 6.2831);
                return core * core * twinkle * lerp(0.4, 1.0, h.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.dirOS);
                float y = dir.y;
                float3 col = Gradient(y);

                // 2. horizon glow band, warmer and stronger toward the brightest lit sky object.
                if (_UseBand > 0.5)
                {
                    // sits on the horizon and fades out below it (only a thin sliver shows past the cloud sea edge)
                    float band = exp(-max(y, 0.0) / _BandWidth) * smoothstep(-0.002, 0.012, y);
                    float2 flat = dir.xz / max(length(dir.xz), 1e-4);
                    float2 focusFlat = _DMBandFocusDir.xz / max(length(_DMBandFocusDir.xz), 1e-4);
                    float toward = pow(saturate(dot(flat, focusFlat) * 0.5 + 0.5), 3.0);
                    float focus = 1.0 + _BandFocus * toward * _DMBandFocusDir.w;
                    col += _BandColor.rgb * band * _BandIntensity * focus;
                }

                // 4 is computed first so discs can hide the stars behind them.
                float3 bodyAdd = 0.0;
                float discCover = 0.0;
                float3 discCol = 0.0;
                if (_UseBodies > 0.5)
                {
                    int count = (int)_DMBodyCount;
                    for (int i = 0; i < DM_MAX_BODIES; i++)
                    {
                        if (i >= count)
                        {
                            break;
                        }
                        float vis = _DMBodyDir[i].w;
                        if (vis <= 0.0)
                        {
                            continue;
                        }
                        float angle = acos(clamp(dot(dir, _DMBodyDir[i].xyz), -1.0, 1.0));
                        float radius = _DMBodyColor[i].w;
                        float soft = max(radius * _DMBodyShape[i].x, 1e-4);
                        float disc = smoothstep(radius + soft, radius - soft, angle) * vis;
                        // gentle painted face: a touch darker toward the rim
                        float face = lerp(1.0, 1.0 - 0.18 * pow(saturate(angle / radius), 2.0), _DMBodyShape[i].y);
                        float glow = exp(-angle / max(_DMBodyGlow[i].w, 1e-4)) * vis;
                        bodyAdd += _DMBodyGlow[i].rgb * glow;
                        discCol = lerp(discCol, _DMBodyColor[i].rgb * face, disc);
                        discCover = max(discCover, disc);
                    }
                }

                // 3. stars, fading near the horizon and behind discs.
                if (_UseStars > 0.5 && _StarIntensity > 0.0)
                {
                    float fade = saturate((y - 0.02) / _StarHorizonFade);
                    float s = Stars(dir) * fade * (1.0 - discCover);
                    col += lerp(float3(1, 1, 1), _StarColor.rgb, 0.6) * s * _StarIntensity;
                }

                col += bodyAdd;
                col = lerp(col, discCol, discCover);

                // 5. high cloud streaks, in front of the sky objects.
                if (_UseStreaks > 0.5 && y > 0.0)
                {
                    float2 uv = dir.xz / (y + 0.12) * _StreakScale;
                    uv *= float2(0.35, 1.6);
                    uv.x += _Time.y * _StreakSpeed;
                    float n = DMFbm2(uv, 4);
                    float m = smoothstep(_StreakCover, _StreakCover + 0.25, n);
                    m *= smoothstep(0.02, 0.12, y) * (1.0 - smoothstep(0.45, 0.85, y));
                    col = lerp(col, _StreakColor.rgb, m * _StreakAmount);
                }

                return half4(col * _SkyExposure, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
