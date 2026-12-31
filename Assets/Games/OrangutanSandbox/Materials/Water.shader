// The bay and the fountain. Rolling waves (the same sum as WaterSurface.Height, so boats sit on them), fine ripples from
// osb_water.png, a view down to the sand, reflections of whatever is on screen with the sky as fallback, foam where the
// water touches something, rings where something fell in, and wakes behind moving boats.
Shader "OrangutanSandbox/Water"
{
    Properties
    {
        [NoScaleOffset] _Ripples ("Ripples (slope xy, height, foam cells)", 2D) = "gray" {}
        _Shallow ("Shallow", Color) = (0.24, 0.78, 0.78, 1)
        _Deep ("Deep", Color) = (0.07, 0.42, 0.66, 1)
        _Crest ("Light through crests", Color) = (0.20, 0.66, 0.68, 1)
        _Clarity ("Metres you can see down", Float) = 2.6
        _Choppy ("Ripple strength", Range(0, 2)) = 1
        _Reflect ("Reflection", Range(0, 1)) = 0.9
        _Foam ("Foam", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_Ripples); SAMPLER(sampler_Ripples);
            CBUFFER_START(UnityPerMaterial)
                float4 _Shallow, _Deep, _Crest;
                float _Clarity, _Choppy, _Reflect, _Foam;
            CBUFFER_END

            // set by WaterSurface for all water at once
            #define WAVES 5
            #define RINGS 12
            #define WAKES 4
            float4 _WaterWaves[WAVES];      // direction x and z, wave number, height
            float4 _WaterPhase[WAVES];      // x: phase right now
            float4 _WaterRings[RINGS];      // centre x and z, age in seconds, strength
            float4 _WaterWakes[WAKES];      // stern x and z, heading x and z
            float4 _WaterWakeSize[WAKES];   // length, half width of the boat, strength
            float4 _DayWaterDark;           // set by DayNightLook: what the hour takes from the colours of the water, 0 by day
            float _WaterTime, _WaterPlain;  // plain: a flat tint for the map picture, which has no scene to look into

            struct A { float4 pos : POSITION; float4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float4 screen : TEXCOORD1; float2 flat : TEXCOORD2; float swell : TEXCOORD3; };

            V vert(A i)
            {
                V o;
                float3 w = TransformObjectToWorld(i.pos.xyz);
                o.flat = w.xz;
                o.swell = i.col.r;
                float3 d = 0;
                for (int k = 0; k < WAVES; k++)
                {
                    float4 a = _WaterWaves[k];
                    float p = dot(o.flat, a.xy) * a.z + _WaterPhase[k].x;
                    d += float3(a.x * cos(p) * 0.7, sin(p), a.y * cos(p) * 0.7) * a.w;
                }
                w += d * i.col.r;
                o.w = w;
                o.pos = TransformWorldToHClip(w);
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            float4 Rip(float2 p, float size, float2 drift) { return SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, p / size + drift * _WaterTime); }

            float3 ScenePoint(float2 uv, float raw)
            {
                #if !UNITY_REVERSED_Z
                raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
                #endif
                return ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
            }

            // Follows the reflected ray across the picture. a: how sure we are of the hit.
            float4 OnScreen(float3 from, float3 dir, float jitter)
            {
                float3 v0 = TransformWorldToView(from), vd = TransformWorldToViewDir(dir);
                float t = 0.25 + jitter * 0.35, stride = 0.45, last = 0;
                for (int k = 0; k < 30; k++)
                {
                    float3 v = v0 + vd * t;
                    if (v.z > -0.1) break;
                    float4 c = mul(UNITY_MATRIX_P, float4(v, 1));
                    float2 uv = c.xy / c.w * 0.5 + 0.5;
                    #if UNITY_UV_STARTS_AT_TOP
                    uv.y = 1 - uv.y;
                    #endif
                    if (any(uv < 0) || any(uv > 1)) break;
                    float eye = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams), gap = -v.z - eye;
                    if (gap > 0 && gap < stride * 1.6 + 0.3)
                    {
                        // home in between the last two steps
                        float lo = last, hi = t;
                        [unroll] for (int j = 0; j < 4; j++)
                        {
                            float m = (lo + hi) * 0.5;
                            v = v0 + vd * m;
                            c = mul(UNITY_MATRIX_P, float4(v, 1));
                            float2 q = c.xy / c.w * 0.5 + 0.5;
                            #if UNITY_UV_STARTS_AT_TOP
                            q.y = 1 - q.y;
                            #endif
                            if (-v.z > LinearEyeDepth(SampleSceneDepth(q), _ZBufferParams)) { hi = m; uv = q; } else lo = m;
                        }
                        float2 e = min(uv, 1 - uv);
                        return float4(SampleSceneColor(uv), saturate(e.x * 12) * saturate(e.y * 12));
                    }
                    last = t;
                    t += stride;
                    stride *= 1.2;
                }
                return 0;
            }

            float3 Hazy(float3 c, float3 w)
            {
                float z = -TransformWorldToView(w).z;
                return lerp(unity_FogColor.rgb, c, saturate(z * unity_FogParams.z + unity_FogParams.w));
            }

            float4 frag(V i) : SV_Target
            {
                float3 view = GetCameraPositionWS() - i.w;
                float dist = length(view);
                view /= dist;
                float2 p = i.flat;

                // ---- shape
                float2 slope = 0;
                float lift = 0;
                for (int k = 0; k < WAVES; k++)
                {
                    float4 a = _WaterWaves[k];
                    float q = dot(p, a.xy) * a.z + _WaterPhase[k].x;
                    slope += a.xy * (cos(q) * a.z * a.w);
                    lift += sin(q) * a.w;
                }
                slope *= i.swell; lift *= i.swell;
                float4 r1 = Rip(p, 9.5, float2(0.021, 0.013)), r2 = Rip(p.yx + 3.7, 4.3, float2(-0.034, 0.027)), r3 = Rip(p + 11.3, 31.0, float2(-0.006, 0.010));
                float2 fine = (r1.xy - 0.5) * 0.55 + (r2.yx - 0.5) * 0.40 + (r3.xy - 0.5) * 0.45;
                float far = saturate(dist / 260);
                slope += fine * _Choppy * lerp(0.40, 0.17, far);

                float foam = 0;
                float2 stir = 0;        // slope of the rings
                for (k = 0; k < RINGS; k++)
                {
                    float4 g = _WaterRings[k];
                    if (g.w <= 0) continue;
                    float2 d = p - g.xy;
                    float len = max(length(d), 0.01), off = len - 0.35 - g.z * 1.9;
                    float band = exp(-off * off * 3.2) * g.w * exp(-g.z * 0.9);
                    stir += d / len * (cos(off * 6.5) * band * 0.75);
                    foam += band * saturate(1 - g.z * 0.8) * 0.9;
                }
                slope += stir;
                for (k = 0; k < WAKES; k++)
                {
                    float4 g = _WaterWakes[k], s = _WaterWakeSize[k];
                    if (s.z <= 0) continue;
                    float2 d = p - g.xy;
                    float back = -dot(d, g.zw), side = dot(d, float2(g.w, -g.z)), at = abs(side);
                    float along = back / s.x;
                    if (along < -0.25 || along > 1) continue;
                    float fade = (1 - saturate(along)) * smoothstep(-0.25, -0.05, along) * s.z;
                    float arm = at - (s.y + max(back, 0) * 0.30);
                    float w = 0.5 + max(back, 0) * 0.045;
                    float line1 = exp(-arm * arm / (w * w));
                    slope += float2(g.w, -g.z) * (sign(side) * cos(arm / w * 1.6) * line1 * fade * 0.5);
                    float churn = exp(-at * at / (s.y * s.y * 0.9)) * saturate(back * 2);
                    foam += (line1 * 0.75 + churn * exp(-along * 5)) * fade * lerp(0.5, 1.3, r2.a);
                }
                float3 n = normalize(float3(-slope.x, 1, -slope.y));

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.w));
                // A ring is so steep that its far side would turn into a hard-edged mirror of the quay: reflections follow it only a little.
                float2 level = slope - stir * 0.85;
                float fres = 0.02 + 0.98 * pow(1 - saturate(dot(normalize(float3(-level.x, 1, -level.y)), view)), 5);
                float3 sky = reflect(-view, n);
                sky.y = abs(sky.y) + 0.02;

                if (_WaterPlain > 0.5) return float4(lerp(_Deep.rgb, _Shallow.rgb, 0.45 + (r3.b - 0.5) * 0.3), 1);

                // ---- what lies below
                float2 uv = i.screen.xy / i.screen.w;
                float raw = SampleSceneDepth(uv);
                float3 below = ScenePoint(uv, raw);
                float drop = max(0, i.w.y - below.y), reach = length(below - i.w);
                float2 bent = uv + n.xz * (0.055 * saturate(reach * 0.5) * saturate(12 / dist));
                float raw2 = SampleSceneDepth(bent);
                if (LinearEyeDepth(raw2, _ZBufferParams) > i.screen.w)      // never pull something above the water into it
                {
                    uv = bent;
                    float3 b2 = ScenePoint(uv, raw2);
                    drop = max(0, i.w.y - b2.y); reach = length(b2 - i.w);
                }
                float clear = exp(-(drop * 0.75 + reach * 0.25) / _Clarity);
                float3 hour = 1 - _DayWaterDark.rgb;
                float3 lit = lerp(0.62, 1, sun.shadowAttenuation) * hour;
                float3 body = lerp(_Deep.rgb, _Shallow.rgb, saturate(clear * 0.95 + 0.10 + (r3.b - 0.5) * 0.16)) * lit;
                // dancing light on the sand
                float web = pow(saturate(Rip(below.xz, 5.1, float2(0.02, 0.01)).a * Rip(below.zx + 2.1, 6.3, float2(-0.017, 0.013)).a * 1.6), 1.5);
                float3 floorCol = SampleSceneColor(uv) * (1 + web * 0.9 * saturate(1 - drop / 3.5) * sun.shadowAttenuation * hour.g);
                float3 col = lerp(body, floorCol * lerp(1, _Shallow.rgb * 1.5, saturate(drop * 0.7)), clear);
                col += _Crest.rgb * (saturate(lift * 3.2 + (r1.b - 0.5) * 0.7) * 0.30 * lit * (1 - clear));

                // ---- what lies above
                float3 env = GlossyEnvironmentReflection(sky, 0.10 + 0.15 * far, 1);
                float jitter = InterleavedGradientNoise(i.pos.xy, 0);
                float3 calm = normalize(float3(-level.x * 0.55, 1, -level.y * 0.55));
                float3 mirror = reflect(-view, calm);
                mirror.y = max(mirror.y, 0.03);
                float4 hit = OnScreen(i.w, normalize(mirror), jitter);
                env = lerp(env, hit.rgb, hit.a);
                float shine = saturate(fres * _Reflect * lerp(1, 0.80, far) + 0.05 + hit.a * 0.16);
                col = lerp(col, env, shine);
                // light and shade on the rings instead: the side towards the sun or moon is brighter
                col *= 1 + clamp(dot(stir, -sun.direction.xz) * 0.8, -0.12, 0.28);

                // ---- sun
                float3 h = normalize(sun.direction + view);
                float3 ns = normalize(float3(-slope.x * 1.25, 1, -slope.y * 1.25));
                float glint = pow(saturate(dot(ns, h)), 420) * 5 + pow(saturate(dot(ns, h)), 60) * 0.22;
                // the moon draws a broken, pale path; as strong as the sun it would be a white patch
                float day = smoothstep(0.25, 0.75, hour.g);
                glint = lerp(glint * 0.65 * (0.25 + 1.5 * r2.a * r1.a) + pow(saturate(dot(ns, h)), 60) * 0.10, glint, day);
                col += sun.color * (glint * sun.shadowAttenuation * (1 - hit.a * 0.6));

                // ---- foam: a lapping line where the water meets something, and lace on the crests
                float wall = saturate(1 - min(drop, reach * 0.8) / (0.42 + 0.16 * sin(_WaterTime * 1.3 + (p.x + p.y) * 0.35)));
                float lace = lerp(r1.a, r2.a, 0.5);
                foam += smoothstep(0.35, 0.95, wall + lace * 0.55 * step(0.001, wall)) * 0.95;
                foam += smoothstep(0.62, 1.05, saturate(lift * 3.6 + 0.12) + Rip(p, 7.0, float2(0.012, 0.008)).a * 0.55) * 0.42 * (1 - far) * i.swell;
                foam = saturate(foam * _Foam);
                col = lerp(col, float3(0.93, 0.98, 1.0) * lerp(0.70, 1, sun.shadowAttenuation) * hour, foam * 0.9);
                return float4(Hazy(col, i.w), 1);
            }
            ENDHLSL
        }
    }
}
