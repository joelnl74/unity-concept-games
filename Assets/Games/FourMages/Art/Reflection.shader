// The light of a window or a fire in wet stone or water: a column of short stripes straight below it, that breaks up
// farther down and never stands still. The colour of the sprite is the colour of the light, its alpha how strong it is.
Shader "Concept Games/Four Mages/Reflection"
{
    Properties
    {
        [HideInInspector] _MainTex("Shape", 2D) = "white" {}
        _Steps("Pictures per second", Range(2, 30)) = 7
        _Stripe("Height of a stripe, pixels", Range(1, 6)) = 2
        _Speed("How fast the stripes change", Range(0, 4)) = 0.7
        _Broken("How much is left out", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha One, Zero One
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex ReflectionVertex
            #pragma fragment ReflectionFragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                float2 place : TEXCOORD4;
                half4 color  : COLOR;
            };

            CBUFFER_START(UnityPerMaterial)
                float _Steps;
                float _Stripe;
                float _Speed;
                float _Broken;
            CBUFFER_END

            static const float PixelsPerMetre = 16;

            float Random(float2 cell)
            {
                float3 p = frac(float3(cell.xyx) * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            Varyings ReflectionVertex(Attributes input)
            {
                Varyings o = (Varyings) 0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.place = TransformObjectToWorld(input.positionOS).xy;
                o.uv = input.uv;
                o.color = input.color * unity_SpriteColor;
                return o;
            }

            half4 ReflectionFragment(Varyings input) : SV_Target
            {
                float2 pixel = floor(input.place * PixelsPerMetre + 0.001);
                float row = floor(pixel.y / _Stripe);
                float beat = floor(_Time.y * _Steps) / _Steps * _Speed + Random(float2(row, 3)) * 7;
                float now = floor(beat);
                float2 dice = lerp(float2(Random(float2(row, now)), Random(float2(row + 50, now))),
                                   float2(Random(float2(row, now + 1)), Random(float2(row + 50, now + 1))), smoothstep(0, 1, frac(beat)));
                float down = 1 - input.uv.y;
                float side = (input.uv.x - 0.5) * 2 + (dice.x - 0.5) * 0.7 * down;
                float width = lerp(0.95, 0.5, down) * lerp(1, dice.y, _Broken + 0.3 * down);
                float inside = step(abs(side), width);
                float core = step(abs(side), width * 0.45);
                float strength = (1 - down) * (1 - down) * smoothstep(0, 0.06, down);
                // Three steps, no gradient
                strength = ceil(strength * (0.6 + 0.4 * dice.y) * 4) / 4;
                return half4(input.color.rgb, input.color.a * inside * strength * (0.45 + 0.55 * core));
            }
            ENDHLSL
        }
    }
}
