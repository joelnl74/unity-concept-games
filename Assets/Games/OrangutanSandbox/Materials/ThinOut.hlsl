#ifndef ORANGUTAN_THIN_OUT_INCLUDED
#define ORANGUTAN_THIN_OUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"

// Set by ChaseCamera for the picture of that one camera. The other player, the map, the menus and all shadows see everything whole.
float4 _ThinEye;        // place of the chase camera, and in w how close to it everything of this kind is thinned out, m. 0: nothing is
float4 _ThinBody;       // middle of the orangutan, and in w how wide the view to it is kept open there, m

// Leaves out pixels in a fine grain between the lens and the orangutan, and right in front of the lens. near is how much of the
// distance to the lens counts for this kind of thing: a crown is thinned out all round, goods on a shelf beside the way are not.
void ThinOut(float4 positionCS, float near)
{
    float3 view = GetCameraPositionWS() - _ThinEye.xyz;
    if (_ThinEye.w <= 0 || dot(view, view) > 0.0001) return;
    float3 thing = ComputeWorldSpacePosition(GetNormalizedScreenSpaceUV(positionCS), positionCS.z, UNITY_MATRIX_I_VP) - _ThinEye.xyz;
    float3 way = _ThinBody.xyz - _ThinEye.xyz;
    float far = max(length(way), 0.1);
    float along = dot(thing, way) / (far * far);                            // 0 at the lens, 1 at the orangutan
    float off = length(thing - way * along) / max(along, 0.001);             // how far beside it, measured where it is
    float gone = max((1 - smoothstep(_ThinBody.w * 0.6, _ThinBody.w, off)) * step(0, along), 1 - smoothstep(_ThinEye.w * near * 0.6, _ThinEye.w * near, length(thing)));
    gone *= smoothstep(0.1, 0.35, (1 - along) * far);                        // not what it stands in or holds on to
    clip(InterleavedGradientNoise(positionCS.xy, 0) - gone * 1.01 + 0.0001);
}
#endif
