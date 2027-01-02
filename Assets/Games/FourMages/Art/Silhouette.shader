// A faint sprite with a line around it, or only the line. Used to keep a player visible behind something.
Shader "Concept Games/Four Mages/Silhouette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [Toggle] _Flat ("The inside in the colour of the player", Float) = 0
        _Line ("Strength of the line", Range(0, 1)) = 1
        _Fill ("Strength of the inside", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                float _Flat;
                float _Line;
                float _Fill;
            CBUFFER_END

            struct Attributes
            {
                float3 position : POSITION;
                float4 colour : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 colour : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position);
                output.colour = input.colour * unity_SpriteColor;
                output.uv = input.uv;
                return output;
            }

            float AlphaAt(float2 uv)
            {
                return step(0.5, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 pixel = _MainTex_TexelSize.xy;
                float inside = AlphaAt(input.uv);
                float around = max(max(AlphaAt(input.uv + float2(pixel.x, 0)), AlphaAt(input.uv - float2(pixel.x, 0))),
                    max(AlphaAt(input.uv + float2(0, pixel.y)), AlphaAt(input.uv - float2(0, pixel.y))));
                float3 picture = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).rgb;
                float alpha = inside > 0 ? _Fill : around * _Line;
                return half4(inside > 0 ? lerp(picture, input.colour.rgb, _Flat) : input.colour.rgb, input.colour.a * alpha);
            }
            ENDHLSL
        }
    }
}
