// All water of the rooms: pools, falls and spouts in one set of colours, so that they belong together. The picture of the
// sprite is a map: red 1 = it falls, 0 = it stands; green = foam; blue = how much light it catches (0.5 is plain).
// Everything moves in whole pixels and in steps, like the drawn figures. Art/WardStyleA/v2/pipeline/water.py draws the
// maps and holds the same sums for a preview.
Shader "Concept Games/Four Mages/Water"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Map", 2D) = "gray" {}
        [HideInInspector] _MaskTex("Mask", 2D) = "white" {}
        [HideInInspector] _NormalMap("Normal Map", 2D) = "bump" {}
        _Deep("Deep", Color) = (0.059, 0.071, 0.196, 1)
        _Body("Body", Color) = (0.094, 0.118, 0.314, 1)
        _Mid("Ripple", Color) = (0.149, 0.212, 0.486, 1)
        _Light("Light ripple", Color) = (0.235, 0.38, 0.698, 1)
        _Foam("Foam", Color) = (0.471, 0.643, 0.878, 1)
        _Glint("Glint", Color) = (0.784, 0.878, 0.965, 1)
        _Steps("Pictures per second", Range(4, 30)) = 10
        _Drift("How fast pools drift", Range(0, 4)) = 1
        _Fall("How fast water falls, pixels per second", Range(0, 80)) = 26
        _Least("Darkest, as a share of its own colour", Range(0, 3)) = 0.9
        _Most("Brightest, as a share of its own colour", Range(0.5, 3)) = 1.5
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex WaterVertex
            #pragma fragment WaterFragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #pragma multi_compile_instancing

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                float2 place : TEXCOORD4;
                half4 color  : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Deep;
                half4 _Body;
                half4 _Mid;
                half4 _Light;
                half4 _Foam;
                half4 _Glint;
                float _Steps;
                float _Drift;
                float _Fall;
                half _Least;
                half _Most;
            CBUFFER_END

            static const float PixelsPerMetre = 16;

            float Random(float2 cell)
            {
                // Without a sine, so that every graphics card draws the same water
                float3 p = frac(float3(cell.xyx) * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float2 at)
            {
                float2 cell = floor(at);
                float2 part = at - cell;
                part = part * part * (3 - 2 * part);
                return lerp(lerp(Random(cell), Random(cell + float2(1, 0)), part.x),
                            lerp(Random(cell + float2(0, 1)), Random(cell + 1), part.x), part.y);
            }

            float Standing(float2 pixel, float seconds, float lift)
            {
                float a = Noise(float2(pixel.x / 32 + seconds * 0.30, pixel.y / 4.2 - seconds * 0.16));
                float b = Noise(float2(pixel.x / 20 - seconds * 0.26 + 40, pixel.y / 3.1 + seconds * 0.20));
                float wide = Noise(float2(pixel.x / 30 - seconds * 0.1, pixel.y / 16 + 5));
                float swell = (a + b) * 0.5 + lift * 0.3;
                float ridge = abs(a - b);
                float level = step(0.50, swell);
                level = (ridge < 0.07 && swell > 0.46 && wide > 0.38) ? 2 : level;
                level = (ridge < 0.035 && swell > 0.58 && wide > 0.5) ? 3 : level;
                level = (ridge < 0.02 && swell > 0.70 && wide > 0.62) ? 4 : level;
                return level;
            }

            float Falling(float2 pixel, float seconds, float lift, float speed)
            {
                float fine = Noise(float2(pixel.x / 1.7 + 3, (pixel.y + seconds * speed) / 11));
                float broad = Noise(float2(pixel.x / 5.5 + 9, (pixel.y + seconds * _Fall * 0.9) / 40));
                float value = fine * 0.55 + broad * 0.45 + lift * 0.35;
                return value > 0.74 ? 4 : value > 0.56 ? 3 : value > 0.27 ? 2 : 1;
            }

            Varyings WaterVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonLitVertex(input);
                o.place = TransformObjectToWorld(input.positionOS).xy;
                o.color = input.color * unity_SpriteColor;
                return o;
            }

            half4 WaterFragment(Varyings input) : SV_Target
            {
                half4 map = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                clip(map.a - 0.5);
                float2 pixel = floor(input.place * PixelsPerMetre + 0.001);
                float seconds = floor(_Time.y * _Steps) / _Steps;
                float lift = (map.b - 0.5) * 2;
                float speed = _Fall * (1 + 0.5 * Random(float2(floor(pixel.x * 0.5), 7)));
                bool falls = map.r > 0.5;
                float level = falls ? Falling(pixel, seconds, lift, speed) : Standing(pixel, seconds * _Drift, lift);

                // Foam boils where water lands, and runs down along a fall
                float rise = falls ? speed * 0.5 * seconds / 2.6 : -1.9 * seconds;
                float boil = Noise(float2(pixel.x / 3.2 + (falls ? 0 : 1.1 * seconds), pixel.y / 2.6 + rise)) * 0.7 + map.g;
                level = boil > 1.28 ? 5 : boil > 1.0 ? 4 : boil > 0.86 ? max(level, 3) : level;

                half3 own = level < 0.5 ? _Deep.rgb : level < 1.5 ? _Body.rgb : level < 2.5 ? _Mid.rgb
                    : level < 3.5 ? _Light.rgb : level < 4.5 ? _Foam.rgb : _Glint.rgb;
                own *= input.color.rgb;

                SurfaceData2D surface;
                InputData2D data;
                InitializeSurfaceData(own, input.color.a, half4(1, 1, 1, 1), half3(0, 0, 1), surface);
                InitializeInputData(input.uv, input.lightingUV, data);
                half4 lit = CombinedShapeLightShared(surface, data);
                half3 shown = clamp(lit.rgb, own * _Least, own * _Most);
                return half4(shown / max(1, max(shown.r, max(shown.g, shown.b))), lit.a);
            }
            ENDHLSL
        }
    }
}
