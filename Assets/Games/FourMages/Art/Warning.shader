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

            // Where the floor is, for the whole map around the middle of the world. Nothing is drawn on walls.
            TEXTURE2D(_FourMagesFloor);
            SAMPLER(sampler_FourMagesFloor);
            float4 _FourMagesFloorSize;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            Varyings Vertex(float3 position : POSITION)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.place = TransformObjectToWorld(position).xy;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 uv = input.place / max(_FourMagesFloorSize.xy, 1) + 0.5;
                clip(SAMPLE_TEXTURE2D(_FourMagesFloor, sampler_FourMagesFloor, uv).a - 0.5);
                return half4(_Color.rgb * _Color.a, 1 - (1 - _Color.a) * (1 - _Darken));
            }
            ENDHLSL
        }
    }
}
