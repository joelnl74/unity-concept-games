// The beam of the lighthouse: light in the air that turns round the origin of its object. The day clock switches it like any lamp,
// through _EmissionColor (Lamps_Lighthouse); black by day, and then nothing of it is drawn.
Shader "OrangutanSandbox/LightBeam"
{
    Properties
    {
        [HDR] _EmissionColor ("Light, set by the hour", Color) = (0, 0, 0, 1)
        _Turn ("Seconds for one turn", Range(2, 60)) = 14
        _Edge ("How soft the sides are", Range(0.5, 6)) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "DisableBatching" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _EmissionColor;
                float _Turn, _Edge;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; half strength : TEXCOORD2; };
            V vert(A i)
            {
                V o = (V)0;
                half lit = max(_EmissionColor.r, max(_EmissionColor.g, _EmissionColor.b));
                if (lit < 0.002) { o.pos = float4(2, 2, 2, 1); return o; }
                float3 pivot = TransformObjectToWorld(float3(0, 0, 0)), w = TransformObjectToWorld(i.pos.xyz) - pivot;
                float s, c;
                sincos(_Time.y * TWO_PI / _Turn, s, c);
                o.w = float3(w.x * c - w.z * s, w.y, w.x * s + w.z * c) + pivot;
                float3 n = TransformObjectToWorldNormal(i.n);
                o.n = float3(n.x * c - n.z * s, n.y, n.x * s + n.z * c);
                o.pos = TransformWorldToHClip(o.w);
                o.strength = i.col.r;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                half facing = saturate(dot(normalize(i.n), GetWorldSpaceNormalizeViewDir(i.w)));
                return half4(_EmissionColor.rgb * (i.strength * pow(facing, _Edge)), 0);
            }
            ENDHLSL
        }
    }
}
