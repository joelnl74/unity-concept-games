// The line around the red areas on the floor. Areas that overlap get one line together.
Shader "Concept Games/Four Mages/Warning edge"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0, 0, 0.2)
        _Bit ("Stencil bit, one for each layer", Integer) = 32
        _Blocked ("That bit and the one of the red areas", Integer) = 96
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        // Only where no red area is, and every pixel once: together they make one line around everything
        Stencil
        {
            Ref 0
            ReadMask [_Blocked]
            WriteMask [_Bit]
            Comp Equal
            Pass Invert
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
                int _Bit;
                int _Blocked;
            CBUFFER_END

            float4 Vertex(float3 position : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(position);
            }

            half4 Fragment() : SV_Target
            {
                return _Color;
            }
            ENDHLSL
        }
    }
}
