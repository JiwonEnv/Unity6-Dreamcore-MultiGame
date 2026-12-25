// A line around what the player looks at (DMAimHighlight): the back of the mesh, pushed outwards by a few pixels, so only
// its edge is seen behind the object. Away from the middle and not along the normals: hard corners stay closed.
Shader "DreamMovers/Outline"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.97, 0.9, 1)
        _Width ("Width (pixels)", Float) = 3
        _Middle ("Middle (world)", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _Middle;
                float _Width;
            CBUFFER_END

            float4 Vert(float4 position : POSITION) : SV_POSITION
            {
                float3 world = TransformObjectToWorld(position.xyz);
                float4 clip = TransformWorldToHClip(world);
                float4 away = mul(UNITY_MATRIX_VP, float4(world - _Middle.xyz, 0));
                // Which way it moves on the screen, in pixels.
                float2 way = (away.xy * clip.w - clip.xy * away.w) * _ScreenParams.xy;
                clip.xy += way / max(length(way), 1e-5) * _Width * 2 / _ScreenParams.xy * clip.w;
                return clip;
            }

            half4 Frag() : SV_Target
            {
                return _Color;
            }
            ENDHLSL
        }
    }
}
