// Dream Movers endless cloud sea: a big ring mesh that follows the camera, puffed up by world-space noise
// (so the pattern does not slide when the mesh moves). Shading is a gradient between the shade and lit cloud
// colours (Genshin-style gradient map) plus a rim toward the light; colours come from DMSkyWorld globals so
// every cloud layer follows the time of day. Far away it dissolves into the scene fog = the sky horizon colour.
Shader "Dream Movers/Sky/Cloud Sea"
{
    Properties
    {
        [Header(Shape)]
        _NoiseScale ("Puff Size (m)", Range(10, 600)) = 140
        _BillowHeight ("Billow Height (m)", Range(0, 60)) = 14
        _WindSpeed ("Wind (m/s, xz)", Vector) = (2.5, 0, 0.8, 0)
        _DetailScale ("Detail Size (m)", Range(5, 200)) = 45
        _DetailAmount ("Detail Amount", Range(0, 1)) = 0.25
        _DisplaceFade ("Flatten Beyond (m)", Range(100, 5000)) = 1600

        [Header(Coverage)]
        _Coverage ("Gaps (0 none .. 1 mostly gaps)", Range(0, 1)) = 0
        _GapScale ("Gap Size (m)", Range(50, 2000)) = 420
        _EdgeSoftness ("Edge Softness", Range(0.01, 0.5)) = 0.12
        _SolidDistance ("Gaps Close Beyond (m)", Range(100, 6000)) = 1800

        [Header(Look)]
        _LayerShade ("Layer Shade (0 lit .. 1 in shadow)", Range(0, 1)) = 0
        _RimStrength ("Rim Strength", Range(0, 3)) = 0.6
        _Scatter ("Glow Toward Light", Range(0, 3)) = 0.35
        _ToneSoftness ("Shade To Lit Softness", Range(0.05, 0.5)) = 0.3

        [HideInInspector] _SrcBlend ("Src", Float) = 1
        [HideInInspector] _DstBlend ("Dst", Float) = 0
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "DMSkyCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _NoiseScale, _BillowHeight; float4 _WindSpeed;
                float _DetailScale, _DetailAmount, _DisplaceFade;
                float _Coverage, _GapScale, _EdgeSoftness, _SolidDistance;
                float _LayerShade, _RimStrength, _Scatter, _ToneSoftness;
            CBUFFER_END

            // Set by DMSkyWorld (Shader.SetGlobalColor converts to linear).
            half4 _DMCloudLit, _DMCloudShade, _DMCloudRim;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fogFactor : TEXCOORD1;
            };

            float Height(float2 xz)
            {
                float2 wind = _WindSpeed.xz * _Time.y;
                // billow noise: 1 - |2n - 1| turns soft noise into round lumps with creases between them
                float h = 1.0 - abs(DMFbm2((xz - wind) / _NoiseScale, 3) * 2.0 - 1.0);
                float d = 1.0 - abs(DMFbm2((xz - wind * 1.4) / _DetailScale + 7.3, 2) * 2.0 - 1.0);
                h = h * h * (3.0 - 2.0 * h);
                return saturate(lerp(h, h * 0.7 + d * 0.3, _DetailAmount));
            }

            float Flatten(float3 positionWS)
            {
                return 1.0 - smoothstep(_DisplaceFade * 0.5, _DisplaceFade, distance(positionWS.xz, _WorldSpaceCameraPos.xz));
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                positionWS.y += (Height(positionWS.xz) - 0.35) * _BillowHeight * Flatten(positionWS);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 p = input.positionWS;
                float flatten = Flatten(p);
                float e = max(_NoiseScale * 0.04, 0.5);
                float h = Height(p.xz);
                float hx = Height(p.xz + float2(e, 0));
                float hz = Height(p.xz + float2(0, e));
                float amp = _BillowHeight * flatten / e;
                float3 n = normalize(float3(-(hx - h) * amp, 1.0, -(hz - h) * amp));

                Light mainLight = GetMainLight();
                float3 l = mainLight.direction;
                float3 v = normalize(_WorldSpaceCameraPos - p);

                // gradient-map shading: shade -> lit by light facing and puff height
                float wrap = saturate(dot(n, l) * 0.5 + 0.5);
                float tone = saturate(wrap * 0.7 + h * 0.6 - 0.25);
                // soft two-tone, like painted cel clouds; _ToneSoftness 0.5 = plain gradient
                tone = smoothstep(0.5 - _ToneSoftness, 0.5 + _ToneSoftness, tone);
                tone = lerp(tone, tone * 0.35, _LayerShade);
                float3 col = DMMixOklab(_DMCloudShade.rgb, _DMCloudLit.rgb, tone);

                // rim on puff edges, strongest when looking toward the light
                float facing = pow(saturate(dot(-v, l)), 2.0);
                // a flat sea seen at a grazing angle is all "edge", so the rim only goes on puff tops (h)
                float fresnel = pow(1.0 - saturate(dot(n, v)), 5.0);
                col += _DMCloudRim.rgb * fresnel * h * h * (0.3 + 0.7 * facing) * _RimStrength * (1.0 - _LayerShade * 0.7);
                col += mainLight.color * pow(saturate(dot(-v, l)), 10.0) * _Scatter * h * 0.3;

                // gaps (upper layer only); they close with distance so the far sea reads as one surface
                float alpha = 1.0;
                if (_Coverage > 0.0)
                {
                    float g = DMFbm2((p.xz - _WindSpeed.xz * _Time.y * 0.6) / _GapScale + 31.7, 3);
                    float cover = smoothstep(_Coverage - _EdgeSoftness, _Coverage + _EdgeSoftness, g + h * 0.25);
                    float far = saturate(distance(p.xz, _WorldSpaceCameraPos.xz) / _SolidDistance);
                    alpha = lerp(cover, 1.0, far * far);
                }

                col = MixFog(col, input.fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
