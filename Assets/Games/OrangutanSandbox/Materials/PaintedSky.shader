// The sky for every hour: a painted gradient, the sun and the moon where they really are, stars, and the painted clouds of
// osb_clouds.png in the colours of the light. DayNightLook sets the colours, all as they look in a colour field (sRGB): the
// mixing is done like that too, as a painter would, and only the result is converted, and only if the project renders in linear colours (this one renders in gamma).
Shader "OrangutanSandbox/PaintedSky"
{
    Properties
    {
        [NoScaleOffset] _Clouds ("Clouds: cover, light, high veil", 2D) = "black" {}
        _SunSize ("Half the width of the sun, degrees", Range(0.5, 6)) = 1.6
        _MoonSize ("Half the width of the moon, degrees", Range(0.5, 8)) = 2.6
        _StarSize ("Size of the stars", Range(0.2, 3)) = 1
        _Veil ("High thin clouds", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            Name "Sky"
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_Clouds); SAMPLER(sampler_Clouds);
            CBUFFER_START(UnityPerMaterial)
                float _SunSize, _MoonSize, _StarSize, _Veil;
            CBUFFER_END

            float4 _DaySkyTop, _DaySkyHigh, _DaySkyMiddle, _DaySkyLow, _DaySkyHorizon, _DaySkyBelow;
            float4 _DaySkyGlow, _DaySkyBlaze;           // a: strength
            float4 _DaySkyDisc, _DaySkyCloudLight, _DaySkyCloudShade;
            float4 _DaySkySun, _DaySkyMoon;             // towards them; w: the sun is out, how clear the stars are

            struct A { float4 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            V vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = TransformObjectToHClip(i.pos.xyz);
                o.dir = i.pos.xyz;
                return o;
            }

            float2 Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.xx + q.yz) * q.zy);
            }

            float Between(float el, float a, float b) { return saturate((el - a) / (b - a)); }

            float3 Gradient(float el)
            {
                float3 c = lerp(_DaySkyBelow.rgb * float3(0.7515, 0.8164, 0.8596), _DaySkyBelow.rgb, Between(el, -90, -6));
                c = lerp(c, _DaySkyHorizon.rgb, Between(el, -6, 0));
                c = lerp(c, _DaySkyLow.rgb, Between(el, 0, 5));
                c = lerp(c, _DaySkyMiddle.rgb, Between(el, 5, 16));
                c = lerp(c, _DaySkyHigh.rgb, Between(el, 16, 38));
                return lerp(c, _DaySkyTop.rgb, Between(el, 38, 90));
            }

            float Angle(float3 a, float3 b) { return degrees(2 * asin(min(length(a - b) * 0.5, 1))); }      // exact close by, unlike acos

            // one star at most in each patch of the sky, never at its edge
            float Stars(float3 dir, float el, float az, float patch, float share, float size)
            {
                float row = floor((el + 90) / patch);
                float middle = (row + 0.5) * patch - 90;
                float columns = max(3, floor(360 * cos(radians(middle)) / patch));
                float column = floor((az / (2 * PI) + 0.5) * columns);
                float2 id = float2(column, row + patch * 100), r = Hash(id), q = Hash(id + 57.3);
                float2 at = 0.2 + 0.6 * r;
                float e = radians((row + at.y) * patch - 90), a = ((column + at.x) / columns - 0.5) * 2 * PI;
                float3 star = float3(cos(e) * cos(a), sin(e), cos(e) * sin(a));
                float big = size * lerp(0.5, 1.25, q.y * q.y);
                float twinkle = 0.82 + 0.18 * sin(_Time.y * (1.2 + 2.5 * q.x) + q.y * 40);
                return step(q.x, share) * twinkle * lerp(0.45, 1, q.y) * (1 - smoothstep(big * 0.45, big, Angle(dir, star)));
            }

            float4 Moon(float3 dir)
            {
                float3 m = _DaySkyMoon.xyz, right = normalize(cross(float3(0, 1, 0), m)), up = cross(m, right);
                float ang = Angle(dir, m);
                float2 p = float2(dot(dir, right), dot(dir, up)) / sin(radians(_MoonSize));
                float shade = 0;
                const float3 craters[5] = { float3(-0.34, 0.30, 0.30), float3(0.30, 0.42, 0.19), float3(0.16, -0.20, 0.34), float3(-0.42, -0.36, 0.20), float3(0.58, -0.02, 0.14) };
                for (int i = 0; i < 5; i++)
                {
                    shade = max(shade, 1 - smoothstep(craters[i].z * 0.8, craters[i].z, length(p - craters[i].xy)));
                }
                float3 c = lerp(float3(1.0, 0.985, 0.92), float3(0.86, 0.87, 0.90), shade * 0.75);
                c *= lerp(1, 0.90, smoothstep(-0.2, 1.1, dot(p, float2(0.55, -0.75))));
                return float4(c, 1 - smoothstep(_MoonSize - 0.07, _MoonSize + 0.07, ang));
            }

            float4 frag(V i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float el = degrees(asin(clamp(dir.y, -1, 1))), az = atan2(dir.z, dir.x);
                float3 sky = Gradient(el);

                float2 uv = float2(0.5 - az / (2 * PI), el / 180 + 0.5);
                float3 cloud = SAMPLE_TEXTURE2D_LOD(_Clouds, sampler_Clouds, uv, 0).rgb;
                float above = smoothstep(-0.6, 0.4, el);

                // stars and moon
                float night = _DaySkyMoon.w;
                if (night > 0.001)
                {
                    float faint = Stars(dir, el, az, 3.1, 0.55, 0.11 * _StarSize), bright = Stars(dir, el, az, 9.7, 0.6, 0.21 * _StarSize);
                    sky += (faint * 0.55 + bright) * night * above * smoothstep(1, 16, el) * float3(0.95, 0.97, 1);
                    float away = Angle(dir, _DaySkyMoon.xyz);
                    sky += (_DaySkyGlow.rgb - sky) * saturate((0.42 * exp(-max(away - _MoonSize, 0) / 3.5) + 0.20 * exp(-away / 22)) * night * _DaySkyGlow.a * above);
                    float4 moon = Moon(dir);
                    sky = lerp(sky, moon.rgb, moon.a * saturate(night * 1.6) * above);
                }

                // a low sun sets fire to the strip along the horizon
                float3 sun = _DaySkySun.xyz;
                float2 flatSun = normalize(sun.xz + 1e-4), flatDir = normalize(dir.xz + 1e-4);
                float facing = saturate(dot(flatSun, flatDir) * 0.5 + 0.5);
                float strip = exp(-abs(el - 1.5) / 7.5) * (0.22 + 0.78 * facing * facing * facing);
                sky = lerp(sky, _DaySkyBlaze.rgb, saturate(strip * _DaySkyBlaze.a));

                float ang = Angle(dir, sun);
                if (_DaySkySun.w > 0.5)
                {
                    float glow = saturate((0.55 * exp(-ang / 9) + 0.22 * exp(-ang / 34)) * _DaySkyGlow.a);
                    sky += (_DaySkyGlow.rgb - sky) * glow;
                    sky = lerp(sky, _DaySkyDisc.rgb, (1 - smoothstep(_SunSize - 0.06, _SunSize + 0.06, ang)) * above);
                }

                // clouds take the colour of the light, and burn at the edge towards a low sun
                float warm = _DaySkyBlaze.a * exp(-ang / 26) * _DaySkySun.w;
                float3 light = lerp(_DaySkyCloudLight.rgb, _DaySkyGlow.rgb * 1.05, saturate(warm));
                sky += (light - sky) * (cloud.b * _Veil);
                sky = lerp(sky, lerp(_DaySkyCloudShade.rgb, light, cloud.g), cloud.r * 0.93);

                sky += (Hash(i.pos.xy).x - 0.5) / 255;      // hides banding
                sky = max(sky, 0);
            #ifndef UNITY_COLORSPACE_GAMMA
                sky = SRGBToLinear(sky);
            #endif
                return float4(sky, 1);
            }
            ENDHLSL
        }
    }
}
