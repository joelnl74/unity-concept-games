// Leaves, needles, ferns and flowers: light wraps softly round them and shines through from behind, their hearts are dark and
// their tips move in the wind. SandboxModelImport gives it to every material from Blender whose name starts like a plant.
// In front of the lens of the chase camera they thin out, see ThinOut.hlsl.
Shader "OrangutanSandbox/Foliage"
{
    Properties
    {
        [MainColor] _BaseColor ("Colour", Color) = (0.4, 0.6, 0.2, 1)
        _GlowColor ("Light through the leaf", Color) = (0.95, 1.0, 0.45, 1)
        _Wrap ("How far light reaches round", Range(0, 1)) = 0.4
        _Through ("Light from behind", Range(0, 1)) = 0.35
        _Vary ("Difference from place to place", Range(0, 0.5)) = 0.14
        _Heart ("Light left deep inside the plant", Range(0, 1)) = 0.5
        _Sheen ("Sheen", Range(0, 1)) = 0.12
        _Sway ("Sway, m", Range(0, 0.3)) = 0.05
        _Flutter ("Flutter, m", Range(0, 0.1)) = 0.012
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" "UniversalMaterialType" = "SimpleLit" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Foliage.hlsl"
            #include "ThinOut.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 col : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; half4 shade : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

            V vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 still = TransformObjectToWorld(i.pos.xyz);
                o.w = Windblown(still, i.col.g);
                o.positionCS = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(i.n);
                // broad patches a few metres wide, and a difference from tree to tree
                float3 at = TransformObjectToWorld(float3(0, 0, 0));
                half patchy = sin(still.x * 0.31 + sin(still.z * 0.23) * 2.0) * cos(still.z * 0.29 + still.y * 0.17);
                half tree = frac(sin(dot(at.xz, float2(12.9898, 78.233))) * 43758.5453) * 2.0 - 1.0;
                o.shade = half4(lerp(_Heart, 1, i.col.r), (patchy * 0.6 + tree * 0.6) * _Vary, ComputeFogFactor(o.positionCS.z), 0);
                return o;
            }

            half3 Lit(half3 albedo, half3 n, half3 view, half open, Light l)
            {
                half d = dot(n, l.direction);
                half front = saturate((d + _Wrap) / (1.0 + _Wrap));
                front *= front * (3.0 - 2.0 * front) * 0.35 + 0.65;
                half behind = pow(saturate(dot(-view, normalize(l.direction + n * 0.35))), 3.0) * _Through + saturate(-d) * _Through * 0.45;
                half sheen = pow(saturate(dot(n, normalize(l.direction + view))), 18.0) * _Sheen;
                half3 c = l.color * (l.distanceAttenuation * l.shadowAttenuation);
                return c * (albedo * front + albedo * _GlowColor.rgb * behind * open + sheen * open * saturate(d));
            }

            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                ThinOut(i.positionCS, 1);
                half open = i.shade.r;
                half3 n = normalize(i.n) * (face ? 1.0 : -1.0);
                half3 view = GetWorldSpaceNormalizeViewDir(i.w);
                half3 albedo = _BaseColor.rgb * (1.0 + half3(i.shade.g * 1.25, i.shade.g, -i.shade.g * 0.6)) * open;
                float2 screen = GetNormalizedScreenSpaceUV(i.positionCS);
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(screen);

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.w), i.w, half4(1, 1, 1, 1));
                half3 c = Lit(albedo, n, view, open, sun) * ao.directAmbientOcclusion;
                // leaves hand light on to each other: the shaded side gets the sky from all round, not only from where it faces
                c += albedo * lerp(SampleSH(n), SampleSH(half3(0, 1, 0)), 0.6) * 1.15 * ao.indirectAmbientOcclusion;

                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.w;
                inputData.normalizedScreenSpaceUV = screen;
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.w, half4(1, 1, 1, 1));
                    c += Lit(albedo, n, view, open, l);
                LIGHT_LOOP_END
                #endif
                return half4(MixFog(c, i.shade.b), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Foliage.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 col : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(A i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 w = Windblown(TransformObjectToWorld(i.pos.xyz), i.col.g);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 to = normalize(_LightPosition - w);
                #else
                float3 to = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(i.n), to)));
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Foliage.hlsl"
            #include "ThinOut.hlsl"
            struct A { float4 pos : POSITION; half4 col : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(A i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                return TransformWorldToHClip(Windblown(TransformObjectToWorld(i.pos.xyz), i.col.g));
            }
            half frag(float4 p : SV_POSITION) : SV_Target { ThinOut(p, 1); return p.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Foliage.hlsl"
            #include "ThinOut.hlsl"
            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 col : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.pos = TransformWorldToHClip(Windblown(TransformObjectToWorld(i.pos.xyz), i.col.g));
                o.n = TransformObjectToWorldNormal(i.n);
                return o;
            }
            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target { ThinOut(i.pos, 1); return half4(NormalizeNormalPerPixel(i.n) * (face ? 1 : -1), 0); }
            ENDHLSL
        }
    }
}
