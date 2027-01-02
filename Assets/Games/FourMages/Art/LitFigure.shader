// The lit sprite of URP, but never darker or brighter than a share of its own colours. Three materials use it: rooms get
// all the light there is, enemies stay brighter than the floor in the dark and are not bleached by lightning, and
// heroes always have the same brightness, above both.
Shader "Concept Games/Four Mages/Lit figure"
{
    Properties
    {
        _MainTex("Diffuse", 2D) = "white" {}
        _MaskTex("Mask", 2D) = "white" {}
        _NormalMap("Normal Map", 2D) = "bump" {}
        _Least("Darkest, as a share of its own colour", Range(0, 3)) = 0.5
        _Most("Brightest, as a share of its own colour", Range(0.5, 3)) = 1
        _BrightFrom("What is drawn this bright counts as bright. 1 turns it off", Range(0, 1)) = 1
        _MostOfBright("Brightest for that, as a share of its own colour", Range(0.5, 3)) = 1
        _PaleFrom("The same for what has hardly any colour, such as the cool stone of walls. 1 turns it off", Range(0, 1)) = 1
        _MostOfPale("Brightest for that, as a share of its own colour", Range(0.5, 3)) = 1
        _DarkBelow("What is drawn darker than this counts as dark", Range(0.01, 1)) = 0.12
        _Depth("How much darker that gets. 0 turns it off", Range(0, 1)) = 0
        [MaterialToggle] _ZWrite("ZWrite", Float) = 0

        // Legacy properties. They're here so that materials using this shader can gracefully fallback to the legacy sprite shader.
        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite [_ZWrite]

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex LitVertex
            #pragma fragment LitFragment

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color        : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color        : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            // NOTE: Do not ifdef the properties here as SRP batcher can not handle different layouts.
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Least;
                half _Most;
                half _BrightFrom;
                half _MostOfBright;
                half _PaleFrom;
                half _MostOfPale;
                half _DarkBelow;
                half _Depth;
            CBUFFER_END

            Varyings LitVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;

                return o;
            }

            half4 LitFragment(Varyings input) : SV_Target
            {
                half4 lit = CommonLitFragment(input, input.color);
                half3 own = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).rgb * input.color.rgb;
                half light = dot(own, half3(0.2126, 0.7152, 0.0722));
                // Bright stone and bones would compete with a skeleton. Stone is cool and has hardly any colour, a pool of firelight is warm
                half strongest = max(own.r, max(own.g, own.b));
                half colour = (strongest - min(own.r, min(own.g, own.b))) / max(strongest, 0.01);
                half pale = smoothstep(_PaleFrom, _PaleFrom + 0.08, light) * (1 - smoothstep(0.35, 0.45, colour)) * smoothstep(0, 0.02, own.b - own.r);
                half most = lerp(_Most, _MostOfBright, smoothstep(_BrightFrom, _BrightFrom + 0.16, light));
                most = lerp(most, min(most, _MostOfPale), pale);
                half3 shown = clamp(lit.rgb, own * _Least, own * most);
                // Joints and corners stay dark when the moon lifts the floor
                shown *= lerp(1, saturate(light / _DarkBelow), _Depth);
                // One colour channel that runs full turns a violet robe pink. Less light, and it stays violet
                shown /= max(1, max(shown.r, max(shown.g, shown.b)));
                return half4(shown, lit.a);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "NormalsRendering"}

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex NormalsRenderingVertex
            #pragma fragment NormalsRenderingFragment

            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_NORMALS_INPUTS
                float4 color        : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_NORMALS_OUTPUTS
                half4   color           : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Normals2DCommon.hlsl"

            // NOTE: Do not ifdef the properties here as SRP batcher can not handle different layouts.
            CBUFFER_START( UnityPerMaterial )
                half4 _Color;
                half _Least;
                half _Most;
                half _BrightFrom;
                half _MostOfBright;
                half _PaleFrom;
                half _MostOfPale;
                half _DarkBelow;
                half _Depth;
            CBUFFER_END

            Varyings NormalsRenderingVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonNormalsVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;

                return o;
            }

            half4 NormalsRenderingFragment(Varyings input) : SV_Target
            {
                return CommonNormalsFragment(input, input.color);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" "Queue"="Transparent" "RenderType"="Transparent"}

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
          
            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            // NOTE: Do not ifdef the properties here as SRP batcher can not handle different layouts.
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Least;
                half _Most;
                half _BrightFrom;
                half _MostOfBright;
                half _PaleFrom;
                half _MostOfPale;
                half _DarkBelow;
                half _Depth;
            CBUFFER_END

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color *_Color * unity_SpriteColor;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                return CommonUnlitFragment(input, input.color);
            }
            ENDHLSL
        }
    }
}
