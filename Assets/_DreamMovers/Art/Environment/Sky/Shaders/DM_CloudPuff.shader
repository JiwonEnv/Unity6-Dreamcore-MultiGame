// Dream Movers drifting cloud clump (particle billboard). Genshin-style: a silhouette, then a gradient between
// the shade and lit cloud colours, then a rim on the edge facing the light.
// The silhouette is procedural noise for now; assign a hand-drawn texture (white shape on transparent) to
// Silhouette and tick Use Silhouette Texture to swap it in without touching the shading.
// Particle vertex streams: Position, Color, UV (TEXCOORD0.xy), StableRandom.x (TEXCOORD0.z).
Shader "Dream Movers/Sky/Cloud Puff"
{
    Properties
    {
        [Header(Silhouette)]
        [Toggle] _UseSilhouetteTex ("Use Silhouette Texture", Float) = 0
        _SilhouetteTex ("Silhouette (white on transparent)", 2D) = "white" {}
        _Lumpiness ("Procedural Lumpiness", Range(0, 1.5)) = 0.6
        _FlatBottom ("Procedural Flat Bottom", Range(0, 1)) = 0.6
        _EdgeSoftness ("Edge Softness", Range(0.005, 0.5)) = 0.03

        [Header(Look)]
        _RimWidth ("Rim Width", Range(0.01, 0.6)) = 0.06
        _RimStrength ("Rim Strength", Range(0, 3)) = 1
        _Opacity ("Opacity", Range(0, 1)) = 0.95
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "DMSkyCommon.hlsl"

            TEXTURE2D(_SilhouetteTex); SAMPLER(sampler_SilhouetteTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _SilhouetteTex_ST;
                float _UseSilhouetteTex, _Lumpiness, _FlatBottom, _EdgeSoftness;
                float _RimWidth, _RimStrength, _Opacity;
            CBUFFER_END

            half4 _DMCloudLit, _DMCloudShade, _DMCloudRim;

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float3 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float3 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = input.color;
                o.uv = input.uv;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // Signed "inside-ness": > 0 inside the cloud, 0 on the outline.
            float Shape(float2 uv, float seed)
            {
                if (_UseSilhouetteTex > 0.5)
                {
                    float a = SAMPLE_TEXTURE2D(_SilhouetteTex, sampler_SilhouetteTex, uv * _SilhouetteTex_ST.xy + _SilhouetteTex_ST.zw).a;
                    return a - 0.5;
                }
                // cumulus: a row of round bumps (tallest in the middle), smoothly merged, cut flat at the bottom
                float2 c = uv * 2.0 - 1.0;
                float d = -1.0;
                [unroll] for (int i = 0; i < 5; i++)
                {
                    float3 r = DMHash33(float3(seed * 91.7, i, 3.1));
                    float x = lerp(-0.56, 0.56, (i + 0.5) / 5.0) + (r.x - 0.5) * 0.14;
                    float middle = 1.0 - abs(x) * 1.4;
                    float radius = 0.2 + middle * 0.2 + r.y * 0.1;
                    float2 centre = float2(x, -0.32 + radius * 0.9 + r.z * 0.12 * middle);
                    float di = radius - length(c - centre);
                    float k = 0.12;
                    float hm = saturate(0.5 + 0.5 * (di - d) / k);
                    d = lerp(d, di, hm) + k * hm * (1.0 - hm);
                }
                float bottom = -0.38 - (1.0 - _FlatBottom) * 0.3;
                d = min(d, (c.y - bottom) * 0.8);
                d += (DMFbm2(uv * 7.0 + seed * 13.7, 2) - 0.5) * 0.12 * _Lumpiness;
                return d;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv.xy;
                float seed = input.uv.z;
                float d = Shape(uv, seed);
                float alpha = smoothstep(0.0, _EdgeSoftness, d);
                if (alpha <= 0.001)
                {
                    discard;
                }

                Light mainLight = GetMainLight();
                float3 l = mainLight.direction;
                float3 v = normalize(_WorldSpaceCameraPos - input.positionWS);
                float2 lightScreen = mul((float3x3)UNITY_MATRIX_V, l).xy;
                float2 c = uv * 2.0 - 1.0;

                // gradient map: top and the side toward the light are lit, the belly is shaded
                float side = dot(c, normalize(lightScreen + 1e-4)) * saturate(length(lightScreen) * 2.0);
                float tone = saturate(0.3 + c.y * 0.55 + side * 0.25 + saturate(d) * 0.9);
                tone = smoothstep(0.2, 0.8, tone);
                float3 col = DMMixOklab(_DMCloudShade.rgb, _DMCloudLit.rgb, tone);

                // rim: a band just inside the outline, brighter on the light side and when back-lit
                float rim = 1.0 - smoothstep(0.0, _RimWidth, d);
                float backLit = pow(saturate(dot(-v, l)), 2.0);
                col += _DMCloudRim.rgb * rim * (0.25 + 0.5 * saturate(side + 0.3) + 0.6 * backLit) * _RimStrength;

                col = MixFog(col, input.fogFactor);
                return half4(col, alpha * _Opacity * input.color.a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
