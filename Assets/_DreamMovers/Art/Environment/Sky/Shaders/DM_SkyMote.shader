// Dream Movers wind motes: tiny soft additive sparkles (particle billboard). Colour comes from the particle
// colour times the DMSkyWorld global mote colour, so they follow the time of day.
Shader "Dream Movers/Sky/Mote"
{
    Properties
    {
        _Softness ("Softness", Range(0.05, 1)) = 0.6
        _Brightness ("Brightness", Range(0, 8)) = 1.5
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Softness, _Brightness;
            CBUFFER_END

            half4 _DMMoteColor;

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.color = input.color;
                o.uv = input.uv;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float r = length(input.uv * 2.0 - 1.0);
                float a = pow(saturate(1.0 - r), 1.0 / _Softness);
                return half4(input.color.rgb * _DMMoteColor.rgb * a * input.color.a * _Brightness, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
