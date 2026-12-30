// Marks what Space would use. Drawn bright where it is in view and faintly through whatever hides it.
Shader "OrangutanSandbox/Highlight"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (1, 0.8, 0.3, 1)
        _Hidden ("Opacity behind scenery", Range(0, 1)) = 0.3
        _Rim ("Rim only", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Hidden;
            float _Rim;
        CBUFFER_END
        struct A { float4 pos : POSITION; float3 n : NORMAL; };
        struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 view : TEXCOORD1; };
        V vert(A i)
        {
            V o;
            float3 w = TransformObjectToWorld(i.pos.xyz);
            o.pos = TransformWorldToHClip(w);
            o.n = TransformObjectToWorldNormal(i.n);
            o.view = GetWorldSpaceViewDir(w);
            return o;
        }
        float4 Tint(V i, float opacity)
        {
            float edge = 1 - saturate(dot(normalize(i.n), normalize(i.view)));
            float4 c = _Color;
            c.a *= opacity * lerp(1, 0.3 + 0.7 * edge * edge, _Rim);
            return c;
        }
        ENDHLSL

        Pass
        {
            Name "Hidden"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZTest Greater
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(V i) : SV_Target { return Tint(i, _Hidden); }
            ENDHLSL
        }
        Pass
        {
            Name "Visible"
            Tags { "LightMode" = "UniversalForward" }
            ZTest LEqual
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(V i) : SV_Target { return Tint(i, 1); }
            ENDHLSL
        }
    }
}
