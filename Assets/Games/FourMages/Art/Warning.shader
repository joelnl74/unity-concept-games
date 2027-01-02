// A flat red shape on the floor. Shapes that lie over each other do not add up: every pixel is filled once.
Shader "Concept Games/Four Mages/Warning"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0, 0, 0.2)
        _Darken ("How much darker the floor below gets", Range(0, 1)) = 0
        _Bit ("Stencil bit, one for each layer", Integer) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Stencil
        {
            Ref [_Bit]
            ReadMask [_Bit]
            WriteMask [_Bit]
            Comp NotEqual
            Pass Replace
        }

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Darken;
                int _Bit;
            CBUFFER_END

            float4 Vertex(float3 position : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(position);
            }

            half4 Fragment() : SV_Target
            {
                return half4(_Color.rgb * _Color.a, 1 - (1 - _Color.a) * (1 - _Darken));
            }
            ENDHLSL
        }
    }
}
