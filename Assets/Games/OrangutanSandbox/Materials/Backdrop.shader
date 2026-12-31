// Scenery nobody can reach, kilometres away in the picture: the haze of the scene colours it but never swallows it, so the
// snow stays white. SandboxModelImport gives it to the mountain, snow and far_ materials from Blender.
Shader "OrangutanSandbox/Backdrop"
{
    Properties
    {
        [MainColor] _BaseColor ("Colour", Color) = (0.5, 0.6, 0.75, 1)
        // named like a glow because the day clock changes it the way it changes glows (GlowMaterial, DayLook: materials that follow the daylight)
        _EmissionColor ("Daylight on it, set by the hour", Color) = (1, 1, 1, 1)
        _Haze ("Part of the haze it takes", Range(0, 1)) = 0.3
        _Fill ("Sunlight that gets through to the shaded side", Range(0, 1)) = 0
        _Wrap ("How far light reaches round", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _EmissionColor;
            half _Haze, _Fill, _Wrap;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 col : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; half3 n : TEXCOORD0; half2 shade : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = TransformObjectToHClip(i.pos.xyz);
                o.n = TransformObjectToWorldNormal(i.n);
                o.shade = half2(i.col.r, ComputeFogFactor(o.pos.z));
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.n);
                Light sun = GetMainLight();
                half3 c = _BaseColor.rgb * _EmissionColor.rgb * i.shade.x * (sun.color * lerp(saturate((dot(n, sun.direction) + _Wrap) / (1.0 + _Wrap)), 1, _Fill) + SampleSH(n));
                c = lerp(c, MixFog(c, i.shade.y), _Haze);
                // a low sun shines straight at the clouds: near white it eases off and keeps its colour, instead of glaring
                half top = max(max(c.r, c.g), max(c.b, 0.001));
                c *= top > 0.9 ? (0.9 + 0.1 * (1 - exp((0.9 - top) * 10))) / top : 1;
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct A { float4 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(A i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.pos.xyz); }
            half frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct A { float4 pos : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.pos = TransformObjectToHClip(i.pos.xyz); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target { return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
}
