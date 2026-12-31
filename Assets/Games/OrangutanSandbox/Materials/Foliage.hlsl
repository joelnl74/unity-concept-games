#ifndef ORANGUTAN_FOLIAGE_INCLUDED
#define ORANGUTAN_FOLIAGE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    half4 _GlowColor;
    half _Wrap, _Through, _Vary, _Sheen, _Heart;
    float _Sway, _Flutter;
CBUFFER_END

// The colour of a corner is data from Blender (B.shade in osb_core.py), white when a model has none:
// red is how open to the sky it is, green how freely it moves.
float3 Windblown(float3 w, half sway)
{
    float t = _Time.y;
    float gust = 0.6 + 0.4 * sin(t * 0.37 + (w.x + w.z) * 0.035);
    float2 lean = float2(sin(t * 1.10 + w.x * 0.23 + w.z * 0.11), cos(t * 0.86 + w.z * 0.27 + w.x * 0.07)) * _Sway;
    float3 leaf = sin(t * float3(3.1, 3.7, 2.8) + w.zxy * float3(2.1, 1.7, 2.4)) * _Flutter;
    float3 d = (float3(lean.x, -0.25 * abs(lean.x), lean.y) + leaf) * gust * sway;
    // nothing to see from far away, and it would only shimmer
    return w + d * saturate(1.4 - distance(w, _WorldSpaceCameraPos) / 90.0);
}
#endif
