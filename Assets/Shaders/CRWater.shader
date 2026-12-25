Shader "CartoonRacer/Water"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.14, 0.78, 0.78, 1)
        _DeepColor ("Deep Color", Color) = (0.04, 0.28, 0.44, 1)
        _SkyTintColor ("Fresnel Sky Tint", Color) = (0.70, 0.89, 1.0, 1)
        _FoamColor ("Foam Color", Color) = (0.95, 0.98, 1.0, 1)
        _AccentColor ("River Mouth Accent", Color) = (0.30, 0.14, 0.06, 1)
        _SunGlintColor ("Sun Glint Color", Color) = (1.0, 0.97, 0.86, 1)

        // Kept for MaterialTemplates / MatFactory / WaterSkyDecorator compatibility;
        // surface ripples are computed procedurally in the fragment shader with zero texture reads.
        _RippleNormalMap ("Ripple Normal Map", 2D) = "bump" {}
        _RippleScale ("Ripple World Scale", Float) = 0.075
        _RippleStrength ("Ripple Strength", Range(0.0, 1.0)) = 0.34
        _RippleSpeedA ("Ripple Scroll A (xy)", Vector) = (0.042, 0.028, 0, 0)
        _RippleSpeedB ("Ripple Scroll B (xy)", Vector) = (-0.031, 0.039, 0, 0)

        // Kept for material asset compatibility; actual displacement uses _CRWave0.._CRWave3 globals.
        _WaveAmp ("Wave Amplitude", Range(0.0, 1.5)) = 0.055
        _WaveFreq ("Wave Frequency", Float) = 0.22
        _WaveSpeed ("Wave Speed", Float) = 1.65

        _FresnelPower ("Fresnel Power", Range(1.0, 8.0)) = 3.6
        _FresnelStrength ("Fresnel Strength", Range(0.0, 1.0)) = 0.52

        _GlintPower ("Sun Glint Tightness", Range(16.0, 256.0)) = 96.0
        _GlintIntensity ("Sun Glint Intensity", Range(0.0, 3.0)) = 1.15

        _FoamScale ("Foam Pattern Scale", Float) = 0.22
        _FoamSpeed ("Foam Scroll Speed", Float) = 0.42
        _FoamStrength ("Foam Strength", Range(0.0, 1.5)) = 1.0

        // Real-look photographic water & chocolate controls (0 = 1.3 look, 0.25 = rivers, ponds and lagoons
        // of the real look with broken wind ripples, 1 = sea and chocolate).
        _RealWater ("Real Water Mode", Range(0.0, 1.0)) = 0.0
        _ChocoAmount ("Chocolate Flow Amount", Range(0.0, 1.0)) = 0.0
        _StormFactor ("Base Storm Roughness", Range(0.0, 1.0)) = 0.0
        _SeabedColor ("Shallow Seabed Color", Color) = (0.64, 0.58, 0.42, 1)
        _CreamColor ("Chocolate Cream Swirl Color", Color) = (0.85, 0.74, 0.55, 1)
        _BankMirror ("Banks And Trees Mirrored In Calm Water (alpha = height)", Color) = (0, 0, 0, 0)
        _FallAmount ("Falling Water (1 = waterfall)", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        #define CR_WATER_GRAVITY 9.81
        #define CR_WATER_TWO_PI  6.28318530718

        // Shared globals uploaded by WaterSurface.PushToShader() (outside UnityPerMaterial for SRP Batcher).
        float4 _CRWave0; // (dir.x, dir.z, amplitude, wavelength)
        float4 _CRWave1;
        float4 _CRWave2;
        float4 _CRWave3;
        float  _CRWaveTime;
        float4 _CRWaterWind; // (dir.x, dir.z, windSpeed, storm01)

        // Global weather & real-sky uniforms shared with SceneryReal / WorldLook (outside UnityPerMaterial).
        float  _CRWet;
        float  _CRRain;
        half4  _CRSkyTopColor;
        half4  _CRSkyHorizonColor;
        float  _CRRealSkyYaw;
        float4 _CRSkyGrade; // x = desaturation, y = haze strength, z = haze height (v = deg / 90)

        TEXTURE2D(_CRRealSky);
        SAMPLER(sampler_CRRealSky);

        TEXTURE2D(_RippleNormalMap);
        SAMPLER(sampler_RippleNormalMap);

        CBUFFER_START(UnityPerMaterial)
            half4 _ShallowColor;
            half4 _DeepColor;
            half4 _SkyTintColor;
            half4 _FoamColor;
            half4 _AccentColor;
            half4 _SunGlintColor;

            float4 _RippleNormalMap_ST;
            float  _RippleScale;
            half   _RippleStrength;
            float4 _RippleSpeedA;
            float4 _RippleSpeedB;

            float  _WaveAmp;
            float  _WaveFreq;
            float  _WaveSpeed;

            half   _FresnelPower;
            half   _FresnelStrength;

            half   _GlintPower;
            half   _GlintIntensity;

            float  _FoamScale;
            float  _FoamSpeed;
            half   _FoamStrength;

            half   _RealWater;
            half   _ChocoAmount;
            half   _StormFactor;
            half4  _SeabedColor;
            half4  _CreamColor;
            half4  _BankMirror;
            half   _FallAmount;
        CBUFFER_END

        void EvalCRSingleWave(float4 w, float2 xz, float t, inout float h, inout float dhdx, inout float dhdz)
        {
            if (w.z <= 0.00001 || w.w <= 0.001) return;
            float k = CR_WATER_TWO_PI / w.w;
            float speed = sqrt(CR_WATER_GRAVITY * w.w / CR_WATER_TWO_PI);
            float phase = k * (xz.x * w.x + xz.y * w.y - speed * t);
            float s, c;
            sincos(phase, s, c);
            h += w.z * s;
            float akc = w.z * k * c;
            dhdx += akc * w.x;
            dhdz += akc * w.y;
        }

        // Exact match to CPU WaterSurface.Height / WaterSurface.Normal, modulated by vertex-alpha calm factor.
        void EvalCRWaterWave(float3 posWS, float calmMask,
                             out float heightOffset, out float3 waveNormalWS,
                             out float slopeMag, out float crestNorm)
        {
            float calm = saturate(calmMask);
            float h = 0.0;
            float dhdx = 0.0;
            float dhdz = 0.0;

            if (calm > 0.0001)
            {
                float2 xz = posWS.xz;
                float t = _CRWaveTime;
                EvalCRSingleWave(_CRWave0, xz, t, h, dhdx, dhdz);
                EvalCRSingleWave(_CRWave1, xz, t, h, dhdx, dhdz);
                EvalCRSingleWave(_CRWave2, xz, t, h, dhdx, dhdz);
                EvalCRSingleWave(_CRWave3, xz, t, h, dhdx, dhdz);
            }

            heightOffset = calm * h;
            float gx = calm * dhdx;
            float gz = calm * dhdz;
            slopeMag = sqrt(gx * gx + gz * gz);
            waveNormalWS = normalize(float3(-gx, 1.0, -gz));

            float peakAmp = max(0.05, _CRWave0.z + _CRWave1.z + _CRWave2.z + _CRWave3.z);
            crestNorm = saturate(heightOffset / peakAmp);
        }
        ENDHLSL

        // =====================================================================
        //  UNIVERSAL FORWARD — real-wave stylized racing water & open sea
        //  Vertex COLOR channels (raw 0..1 masks):
        //    R = depth blend (0 shallow turquoise -> 1 deep teal/blue)
        //    G = shore / object foam mask (0 clear -> 1 foam rim)
        //    B = optional river-mouth accent blend (e.g. Choco Rapids inflow)
        //    A = local calm factor baked from WaterSurface.Calm (0 calm -> 1 full waves)
        // =====================================================================
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile_fragment _ _CR_LIGHT _CR_RICH
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ FOG_LINEAR

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                float2 flow       : TEXCOORD0; // waterfalls only: x = metres across, y = seconds since the edge
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                half3  normalWS    : TEXCOORD1;
                half4  color       : TEXCOORD2;
                half   fogFactor   : TEXCOORD3;
                half2  waveData    : TEXCOORD4; // x = crestNorm (0..1), y = slopeMag
                float2 flow        : TEXCOORD6;
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD5;
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash21(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float2 Hash22(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.xx + p3.yz) * p3.zy);
            }

            float ValueNoise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // Distance to the nearest of four scattered points: 0 in the middle of a bubble, 0.5 and more in the
            // web between bubbles. Four cells are enough because the points stay near the middle of their cell.
            float FoamBubble(float2 p)
            {
                float2 i = floor(p);
                float2 f = p - i;
                float2 a = Hash22(i) * 0.7 - 0.35 - f;
                float2 b = Hash22(i + float2(1.0, 0.0)) * 0.7 - 0.35 + float2(1.0, 0.0) - f;
                float2 c = Hash22(i + float2(0.0, 1.0)) * 0.7 - 0.35 + float2(0.0, 1.0) - f;
                float2 d = Hash22(i + float2(1.0, 1.0)) * 0.7 - 0.35 + float2(1.0, 1.0) - f;
                return sqrt(min(min(dot(a, a), dot(b, b)), min(dot(c, c), dot(d, d))));
            }

            // Analytical value noise returning (value, d/dx, d/dy) for non-repeating wave slopes.
            float3 ValueNoiseGrad2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float2 du = 6.0 * f * (1.0 - f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                float k0 = a;
                float k1 = b - a;
                float k2 = c - a;
                float k3 = a - b - c + d;

                float val = k0 + k1 * u.x + k2 * u.y + k3 * u.x * u.y;
                float2 grad = du * float2(k1 + k3 * u.y, k2 + k3 * u.x);
                return float3(val, grad.x, grad.y);
            }

            // Expanding circular raindrop ring gradient on open water.
            float2 WaterRainRingCell(float2 wp, float timeScale, float cellScale, float seedOffset, out float ringCrest)
            {
                float2 gp = wp * cellScale + float2(seedOffset, seedOffset * 1.43);
                float2 cell = floor(gp);
                float2 local = frac(gp) - 0.5;

                float2 rnd = Hash22(cell);
                float2 center = (rnd - 0.5) * 0.44;
                float phase = frac(_Time.y * timeScale + rnd.x * 3.17 + rnd.y * 2.09);

                float2 dVec = local - center;
                float dist = length(dVec);
                float ringDelta = dist - phase * 0.46;

                float env = exp(-ringDelta * ringDelta * 135.0) * smoothstep(0.0, 0.08, phase) * (1.0 - phase);
                float wave = cos(ringDelta * 46.0) * env;
                ringCrest = env * saturate(sin(ringDelta * 46.0) * 0.5 + 0.5);
                float2 dir = dVec / max(dist, 0.001);
                return dir * wave;
            }

            half3 GetWaterFogColor()
            {
                return (_CRSkyHorizonColor.a > 0.5h) ? _CRSkyHorizonColor.rgb : (half3)unity_FogColor.rgb;
            }

            half3 ApplyRealSkyGrade(half3 skyCol, float v)
            {
                half desatBase = saturate((half)_CRSkyGrade.x);
                half luma = dot(skyCol, half3(0.299h, 0.587h, 0.114h));
                half blueExcess = saturate((skyCol.b - max(skyCol.r, skyCol.g)) * 2.5h);
                half desat = saturate(desatBase * lerp(0.80h, 1.12h, blueExcess));
                skyCol = lerp(skyCol, half3(luma, luma, luma), desat);

                half3 fogCol = GetWaterFogColor();
                half hazeStrength = saturate((half)_CRSkyGrade.y);
                float seamH = max(_CRSkyGrade.z, 0.0556);
                half lowHaze = 1.0h - (half)smoothstep(0.0, seamH, v);
                half seamBlend = 1.0h - (half)smoothstep(0.0, 0.0556, v);
                float invV = 1.0 - saturate(v);
                float invV2 = invV * invV;
                half highTail = (half)(invV2 * invV2 * 0.14) * hazeStrength;
                half lowCombined = max(seamBlend, lowHaze * hazeStrength);
                half hazeAmt = saturate(lowCombined + highTail * (1.0h - lowCombined));
                return lerp(skyCol, fogCol, hazeAmt);
            }

            // Mirrors global photo sky _CRRealSky with _CRRealSkyYaw and world sky grade.
            // 1 texture sample on Balanced, 2 softened taps on Best (_CR_RICH).
            half3 SampleWaterPhotoSky(float3 reflDir)
            {
                float3 d = normalize(reflDir);
                float u = atan2(d.x, d.z) * 0.159154943 + _CRRealSkyYaw;
                float rawElev = d.y;
                float v = saturate(asin(clamp(max(rawElev, 0.015), 0.0, 1.0)) * 0.636619772);

            #if defined(_CR_RICH)
                half3 tapA = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, float2(frac(u + 0.0025), saturate(v + 0.006)), 0.0).rgb;
                half3 tapB = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, float2(frac(u - 0.0025), saturate(v - 0.006)), 0.0).rgb;
                half3 skyCol = (tapA + tapB) * 0.5h;
            #else
                half3 skyCol = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, float2(frac(u), v), 0.0).rgb;
            #endif
                skyCol = ApplyRealSkyGrade(skyCol, v);

                // Steep wave back-slopes dipping below horizon reflect darkened horizon/sea instead of clipping.
                half dipFade = (half)smoothstep(-0.18, 0.04, rawElev);
                half3 seaBounce = GetWaterFogColor() * 0.42h;
                return lerp(seaBounce, skyCol, dipFade);
            }

            // Three non-repeating procedural normal scales + anisotropic long wind-wave lines (0 texture reads).
            void EvalRealWaterNormals(float2 xz, float t, float2 windDir, float stormAmt, float camDist,
                                      out half2 totalGrad, out half2 fineGrad, out half windLineMask)
            {
                float2 wDir = dot(windDir, windDir) > 0.01 ? normalize(windDir) : float2(0.42, 0.91);
                float2 wPerp = float2(-wDir.y, wDir.x);

                // Project into wind-aligned coordinates (along wind, across wind crest lines).
                float along = dot(xz, wDir);
                float across = dot(xz, wPerp);

                // Low-frequency domain warp breaks up any regular periodicity across the entire bay.
                float warpA = (ValueNoise2D(xz * 0.037 + float2(t * 0.05, -t * 0.04)) - 0.5) * 4.8;
                float warpB = (ValueNoise2D(xz * 0.089 - float2(t * 0.08,  t * 0.06)) - 0.5) * 2.1;

                float speedBoost = lerp(1.0, 1.38, stormAmt);
                float ampBoost = lerp(1.0, 1.52, stormAmt);
                float ts = t * speedBoost;

                // Scale 1: Medium cross-swell & wind chop (~5-8 m), domain-warped gradient noise (non-repeating).
                float2 p1a = float2(along * 0.24 - ts * 0.58 + warpA * 0.35, across * 0.16 + warpB * 0.22);
                float2 p1b = float2(along * 0.31 + across * 0.23 - ts * 0.72, across * 0.29 - along * 0.14 + ts * 0.38);
                float3 n1a = ValueNoiseGrad2D(p1a);
                float3 n1b = ValueNoiseGrad2D(p1b);
                float2 g1 = float2(n1a.y * 0.24, n1a.z * 0.16) * 0.85
                          + float2(n1b.y * 0.31 - n1b.z * 0.14, n1b.y * 0.23 + n1b.z * 0.29) * 0.62;
                float2 g1WS = wDir * g1.x + wPerp * g1.y;

                // Scale 2: short wind waves. Three trains of short-crested noise, each turned a little against the
                // others, with its own length and speed. Cosine trains, straight or crossing, look woven in the sun.
                float2 dB = float2(along * 0.875 + across * 0.485, across * 0.875 - along * 0.485);
                float2 dC = float2(along * 0.934 - across * 0.358, across * 0.934 + along * 0.358);
                float3 n2A = ValueNoiseGrad2D(float2(along * 1.02 - ts * 1.35 + warpB * 0.65, across * 0.41 + warpA * 0.18));
                float3 n2B = ValueNoiseGrad2D(float2(dB.x * 1.63 - ts * 1.95 + warpA * 0.30 + 17.3, dB.y * 0.62 + 4.1));
                float3 n2C = ValueNoiseGrad2D(float2(dC.x * 2.47 - ts * 2.60 + 31.7, dC.y * 0.98 - 9.4));
                float2 gA = float2(n2A.y * 1.02, n2A.z * 0.41) * 0.40;
                float2 gB = float2(n2B.y * 1.63, n2B.z * 0.62) * 0.27;
                float2 gC = float2(n2C.y * 2.47, n2C.z * 0.98) * 0.17;
                float2 g2 = gA + float2(gB.x * 0.875 - gB.y * 0.485, gB.x * 0.485 + gB.y * 0.875)
                               + float2(gC.x * 0.934 + gC.y * 0.358, gC.y * 0.934 - gC.x * 0.358);
                // Gusts: rough patches next to smoother ones.
                float gust = 0.50 + 0.65 * smoothstep(0.25, 0.75, ValueNoise2D(float2(along * 0.11 - ts * 0.16, across * 0.07 + 3.1)));
                g2 *= lerp(gust, 1.0, stormAmt);
                float2 g2WS = wDir * g2.x + wPerp * g2.y;
                windLineMask = (half)saturate(n2A.x * 0.55 + n2B.x * 0.45);

                // Scale 3: Fine capillary wavelets (~0.1-0.6 m) with extra near-camera detail to break up close sun patches.
                float midFade = 1.0 - smoothstep(38.0, 195.0, camDist);
                float capFade = 1.0 - smoothstep(14.0, 82.0, camDist);
                float nearMicroFade = 1.0 - smoothstep(8.0, 42.0, camDist);
                float2 g3WS = float2(0.0, 0.0);
                float2 gMicroWS = float2(0.0, 0.0);
                if (capFade > 0.01)
                {
                    float2 p3a = float2(along * 3.1 - ts * 3.3 + warpB, across * 1.4 + ts * 0.9);
                    float2 p3b = float2(along * 4.7 - across * 2.3 - ts * 4.1, across * 3.8 + along * 1.7 + ts * 2.2);
                    float3 n3a = ValueNoiseGrad2D(p3a);
                    float3 n3b = ValueNoiseGrad2D(p3b);
                    float2 g3 = float2(n3a.y * 0.55 + n3b.y * 0.38, n3a.z * 0.38 + n3b.z * 0.35);
                #if defined(_CR_RICH)
                    float3 n3c = ValueNoiseGrad2D(xz * 6.8 + float2(-ts * 3.7, ts * 2.9));
                    g3 += float2(n3c.y, n3c.z) * 0.28;
                #endif
                    g3WS = (wDir * g3.x + wPerp * g3.y) * capFade;

                    if (nearMicroFade > 0.01)
                    {
                        float3 nmA = ValueNoiseGrad2D(xz * 9.4 + float2(ts * 4.2, -ts * 3.1));
                        float3 nmB = ValueNoiseGrad2D(xz * 15.8 - float2(ts * 5.3, ts * 4.4));
                        float2 gMicro = float2(nmA.y * 0.62 + nmB.y * 0.45, nmA.z * 0.62 + nmB.z * 0.45);
                        gMicroWS = gMicro * nearMicroFade;
                    }
                }

                float scale = (float)_RippleStrength * ampBoost;
                totalGrad = half2((g1WS * 0.62 + g2WS * (0.44 * midFade) + g3WS * 0.30 + gMicroWS * 0.22) * scale);
                fineGrad  = half2((g2WS * (0.54 * midFade) + g3WS * 0.78 + gMicroWS * 0.85) * scale);
            }

            // Thick slow viscous chocolate folds + marbled cream swirls (0 texture reads).
            void EvalRealChocolateFlow(float2 xz, float t, float2 flowDir, out half2 foldGrad, out half creamSwirl, out half foldCrest)
            {
                float2 fDir = dot(flowDir, flowDir) > 0.01 ? normalize(flowDir) : float2(0.42, 0.91);
                float2 fPerp = float2(-fDir.y, fDir.x);
                float along = dot(xz, fDir);
                float across = dot(xz, fPerp);

                float slowT = t * 0.32;
                float2 pWarp = float2(along * 0.11 - slowT * 0.45, across * 0.14);
                float3 wA = ValueNoiseGrad2D(pWarp + float2(3.7, 9.1));
                float3 wB = ValueNoiseGrad2D(pWarp * 1.9 + float2(wA.x * 1.8, -wA.x * 1.5 - slowT * 0.30));

                // Broad rounded viscous folds (smooth low-frequency slopes, zero crisp chop).
                float2 pFold = float2(along * 0.34 - slowT * 0.85 + wA.x * 1.45, across * 0.28 + wB.x * 1.15);
                float3 f1 = ValueNoiseGrad2D(pFold);
                float3 f2 = ValueNoiseGrad2D(pFold * 1.85 + float2(wB.x * 0.9, slowT * 0.40));
                float2 gLocal = float2(f1.y * 0.34 + f2.y * 0.18, f1.z * 0.28 + f2.z * 0.15) * 0.58;
                foldGrad = half2(fDir * gLocal.x + fPerp * gLocal.y);
                foldCrest = (half)saturate(f1.x * 0.65 + f2.x * 0.35);

                // Marbled cream ribbons curving slowly through the molten chocolate.
                float swirlPhase = across * 0.42 + wA.x * 4.6 + wB.x * 2.8 - slowT * 0.35;
                float ribbonA = abs(sin(swirlPhase * 2.1));
                float ribbonB = abs(sin(swirlPhase * 3.7 + wA.x * 3.1));
                float patchEnv = smoothstep(0.32, 0.76, ValueNoise2D(float2(along * 0.075 - slowT * 0.22, across * 0.085)));
                float thinCream = smoothstep(0.90, 0.992, ribbonA) * 0.78 + smoothstep(0.93, 0.996, ribbonB) * 0.46;
                creamSwirl = (half)saturate(thinCream * patchEnv);
            }

            // Two scrolling procedural ripple normal layers (analytical crossing waves, zero texture reads).
            void EvalProceduralRipples(float2 xz, float t, float scale, float2 speedA, float2 speedB,
                                       out half2 gradA, out half2 gradB)
            {
                float kA = max(0.35, scale * 32.0);
                float kB = max(0.55, scale * 58.0);
                float2 pA = xz + t * (speedA * 22.0);
                float2 pB = xz + t * (speedB * 24.0);

                float phA0 = dot(pA, float2( 0.86,  0.51)) * kA + t * 1.45;
                float phA1 = dot(pA, float2(-0.37,  0.93)) * (kA * 1.24) - t * 1.18;
                float cA0 = cos(phA0);
                float cA1 = cos(phA1);
                gradA = half2(
                    (half)(cA0 * 0.86 - cA1 * 0.37 * 0.78),
                    (half)(cA0 * 0.51 + cA1 * 0.93 * 0.78));

                float phB0 = dot(pB, float2(-0.82,  0.57)) * kB + t * 1.92;
                float phB1 = dot(pB, float2( 0.49,  0.87)) * (kB * 1.19) + t * 1.64;
                float cB0 = cos(phB0);
                float cB1 = cos(phB1);
                gradB = half2(
                    (half)(-cB0 * 0.82 + cB1 * 0.49 * 0.75),
                    (half)( cB0 * 0.57 + cB1 * 0.87 * 0.75));
            }

            // One train of short, broken wind ripples. The slope does not depend on the wave length.
            float2 RippleTrain(float2 p, float2 dir, float freq, float stretch)
            {
                float2 side = float2(-dir.y, dir.x);
                float3 n = ValueNoiseGrad2D(float2(dot(p, dir) * freq, dot(p, side) * freq * stretch));
                return dir * n.y + side * (n.z * stretch);
            }

            // Rivers, ponds and lagoons of the real look. Crossing cosine trains look like a woven net, above all
            // from far away, so these are three trains of noise that blow roughly one way, bent by slow eddies.
            // Ripples smaller than a pixel fade out instead of flickering; 'lost' tells how much roughness that was.
            void EvalRealRipples(float2 xz, float t, float scale, float2 speedA, float2 speedB,
                                 out half2 gradA, out half2 gradB, out half lost)
            {
                float fA = max(0.35, scale * 32.0) * 0.30;
                float fB = max(0.55, scale * 58.0) * 0.32;
                float2 foot = max(abs(ddx(xz)), abs(ddy(xz)));
                float pixel = max(foot.x, foot.y);
                float keepA = saturate(1.55 - pixel * fA * 1.9);
                float keepB = saturate(1.45 - pixel * fB * 1.9);
                float fC = fB * 2.7;
                float keepC = saturate(1.40 - pixel * fC * 1.9);

                float2 pA = xz + t * (speedA * 22.0);
                float2 pB = xz + t * (speedB * 24.0);
                float2 eddy = ValueNoiseGrad2D(xz * 0.071 + t * 0.021).yz * 1.7;

                // Cat's paws: rough and smooth patches, drawn out along the flow.
                float gust = ValueNoise2D(float2(xz.x * 0.023 - t * 0.030, xz.y * 0.068)) * 0.62
                           + ValueNoise2D(float2(xz.x * 0.081 - t * 0.052 + 5.7, xz.y * 0.190 + 2.3)) * 0.38;
                float rough = 0.42 + 0.95 * smoothstep(0.30, 0.70, gust);

                float2 a = float2(0.0, 0.0);
                float2 b = float2(0.0, 0.0);
                if (keepA > 0.01)
                    a = RippleTrain(pA + eddy + t * float2(0.42, 0.31), float2(0.788, 0.616), fA, 0.36) * 1.75
                      + RippleTrain(pA - eddy * 0.7 + t * float2(0.47, 0.06), float2(0.978, 0.208), fA * 1.37, 0.42) * 1.15;
                if (keepB > 0.01)
                    b = RippleTrain(pB + eddy * 0.5 + t * float2(0.22, 0.36), float2(0.485, 0.875), fB, 0.45) * 1.95;
                // Small ripples close to the camera: without them near water has large smooth patches, like oil.
                UNITY_BRANCH
                if (keepC > 0.01)
                    b += (RippleTrain(pA - eddy * 0.4 + t * float2(0.26, 0.10), float2(0.906, 0.423), fC, 0.50) * 1.45
                        + RippleTrain(pB + eddy * 0.3 + t * float2(0.12, 0.17), float2(0.643, 0.766), fC * 1.83, 0.56) * 1.15) * keepC;
                gradA = half2(a * (rough * keepA));
                gradB = half2(b * (rough * keepB));
                lost = (half)(rough * (1.0 - 0.42 * (keepA + keepB) - 0.16 * keepC));
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 baseNormWS = normalize(TransformObjectToWorldNormal(input.normalOS));

                float waveOffset;
                float3 waveNormWS;
                float slopeMag;
                float crestNorm;
                EvalCRWaterWave(posWS, (float)input.color.a, waveOffset, waveNormWS, slopeMag, crestNorm);
                posWS.y += waveOffset;

                float4 posCS = TransformWorldToHClip(posWS);
                float3 combinedNorm = normalize(lerp(baseNormWS, waveNormWS, 0.92));

                output.positionCS = posCS;
                output.positionWS = posWS;
                output.normalWS = half3(combinedNorm);
                output.color = input.color;
                output.fogFactor = (half)ComputeFogFactor(posCS.z);
                output.waveData = half2((half)crestNorm, (half)slopeMag);
                output.flow = input.flow;

            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                output.shadowCoord = TransformWorldToShadowCoord(posWS);
            #endif

                return output;
            }

            // A waterfall: white threads that drop and grow longer while they fall, with clearer water between them.
            // A thread keeps its place in the noise (seconds since the edge minus time), so it speeds up like water does.
            half3 FallingWater(Varyings input, half3 viewDirWS, float camDist)
            {
                float x = input.flow.x;
                float s = input.flow.y - _Time.y;
                half full = saturate(input.color.r);
                half white = saturate(input.color.g);

                float3 broad = ValueNoiseGrad2D(float2(x * 0.95, s * 1.15));
                float bent = x + (broad.x - 0.5) * 0.60;
                float3 cord = ValueNoiseGrad2D(float2(bent * 2.9 + 7.3, s * 2.1));
                float fineNear = 1.0 - smoothstep(22.0, 75.0, camDist);
                float fine = lerp(0.5, ValueNoise2D(float2(bent * 9.5, s * 4.6 + 3.1)), fineNear);
                half thread = (half)(broad.x * 0.30 + cord.x * 0.42 + fine * 0.28);
                half foam = smoothstep(lerp(0.60h, 0.26h, white), lerp(0.86h, 0.62h, white), thread);

                // Threads stand out a little and catch the light on one side.
                half3 normalWS = normalize(input.normalWS);
                half3 side = normalize(half3(normalWS.z + 0.0001h, 0.0h, -normalWS.x));
                normalWS = normalize(normalWS - side * (half)(cord.y * 0.17 + broad.y * 0.08));

            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord = input.shadowCoord;
            #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
            #else
                float4 shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
            #endif
                Light mainLight = GetMainLight(shadowCoord);
                half atten = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                half wrapped = saturate((dot(normalWS, mainLight.direction) + 0.45h) / 1.45h);
                half through = pow(saturate(dot(viewDirWS, -mainLight.direction)), 3.0h) * 0.40h; // sun behind the water
                half3 direct = mainLight.color * ((wrapped + through) * atten);
                half3 ambient = SampleSH(normalWS);

                half3 clear = lerp(_ShallowColor.rgb, _DeepColor.rgb, full * 0.72h) * (0.72h + 0.50h * (half)broad.x);
                half3 color = clear * (direct + ambient * 0.92h + 0.05h);
                half ndotv = saturate(dot(normalWS, viewDirWS));
                half rim = 1.0h - ndotv;
                color = lerp(color, _SkyTintColor.rgb * (0.45h + 0.55h * atten), 0.04h + 0.46h * rim * rim * rim);

                half3 halfVec = normalize(mainLight.direction + viewDirWS);
                half glint = pow(saturate(dot(normalWS, halfVec)), 42.0h) * _GlintIntensity * atten * (1.0h - foam * 0.6h);
                half3 foamLit = _FoamColor.rgb * (direct * 0.66h + ambient * 0.80h + 0.10h) * (0.84h + 0.24h * (half)fine);
                color = lerp(color, foamLit, foam) + _SunGlintColor.rgb * mainLight.color * (glint * 0.55h);
                return color;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 toCam = _WorldSpaceCameraPos - input.positionWS;
                float camDist = length(toCam);
                half3 viewDirWS = half3(toCam / max(camDist, 0.0001));

            #if defined(_CR_LIGHT)
                half3 normalWS = normalize(input.normalWS);
                half ndotv = saturate(dot(normalWS, viewDirWS));
                half depthMask = saturate(input.color.r);
                half accentMask = saturate(input.color.b);
                half deepFactor = saturate(depthMask * 0.76h + (1.0h - ndotv) * 0.34h);
                half3 waterAlbedo = lerp(_ShallowColor.rgb, _DeepColor.rgb, deepFactor);
                waterAlbedo = lerp(waterAlbedo, _AccentColor.rgb, accentMask);

                Light mainLight = GetMainLight();
                half ndotl = dot(normalWS, mainLight.direction);
                half diff = saturate((ndotl + 0.38h) / 1.38h);
                half3 ambient = SampleSH(normalWS);
                half3 litBody = waterAlbedo * (mainLight.color * diff + ambient * 0.92h + 0.10h);

                half oneMinusNdotV = 1.0h - ndotv;
                half fresnel = oneMinusNdotV * oneMinusNdotV * oneMinusNdotV * _FresnelStrength;
                half reflMask = saturate(fresnel * (1.0h - accentMask * 0.50h));
                half3 litWater = lerp(litBody, _SkyTintColor.rgb, reflMask);

                half3 halfVec = normalize(mainLight.direction + viewDirWS);
                half ndoth = saturate(dot(normalWS, halfVec));
                half3 glint = _SunGlintColor.rgb * mainLight.color * (pow(max(ndoth, 1e-4h), 40.0h) * _GlintIntensity * 0.85h);

                half foam = saturate(smoothstep(0.42h, 0.78h, saturate(input.color.g)) * _FoamStrength);
                half3 foamLit = _FoamColor.rgb * (mainLight.color * (diff * 0.62h) + ambient * 0.78h + 0.26h);
                half3 color = lerp(litWater + glint * (1.0h - foam * 0.85h), foamLit, foam);
                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            #else
                UNITY_BRANCH
                if (_FallAmount > 0.5h)
                    return half4(MixFog(FallingWater(input, viewDirWS, camDist), input.fogFactor), 1.0h);

                UNITY_BRANCH
                if (_RealWater > 0.5h)
                {
                    float waveTime = _CRWave0.w > 0.001 ? _CRWaveTime : _Time.y;
                    float2 windDir = (dot(_CRWaterWind.xy, _CRWaterWind.xy) > 0.01) ? _CRWaterWind.xy : float2(0.42, 0.91);
                    half stormAmt = saturate(max(_StormFactor, (half)_CRWaterWind.w));
                    half rainAmt = saturate((half)_CRRain);
                    half chocoMask = saturate(max(_ChocoAmount, input.color.b));
                    half depthMask = saturate(input.color.r);
                    half shoreMask = saturate(input.color.g);
                    half calmMask  = saturate(input.color.a);
                    half crestNorm = saturate(input.waveData.x);
                    half slopeMag  = input.waveData.y;

                    // 1. Multi-scale non-repeating sea normals + slow viscous chocolate fold normals.
                    half2 waterGrad;
                    half2 fineGrad;
                    half windLineMask;
                    EvalRealWaterNormals(input.positionWS.xz, waveTime, windDir, (float)stormAmt, camDist,
                                         waterGrad, fineGrad, windLineMask);

                    half2 chocoGrad = half2(0.0h, 0.0h);
                    half creamSwirl = 0.0h;
                    half chocoCrest = 0.5h;
                    UNITY_BRANCH
                    if (chocoMask > 0.01h)
                    {
                        EvalRealChocolateFlow(input.positionWS.xz, waveTime, windDir,
                                              chocoGrad, creamSwirl, chocoCrest);
                    }

                    // Rain rings when it rains (0 texture samples, distance faded).
                    half2 rainGrad = half2(0.0h, 0.0h);
                    half rainHighlight = 0.0h;
                    if (rainAmt > 0.01h && chocoMask < 0.85h)
                    {
                        float rainFade = (1.0 - smoothstep(14.0, 64.0, camDist)) * (float)rainAmt * (1.0 - (float)chocoMask);
                        if (rainFade > 0.01)
                        {
                            float cA = 0.0;
                            float2 rA = WaterRainRingCell(input.positionWS.xz, 1.45, 0.78, 2.3, cA);
                            float2 rSum = rA;
                            float cSum = cA;
                        #if defined(_CR_RICH)
                            float cB = 0.0;
                            float2 rB = WaterRainRingCell(input.positionWS.xz, 1.85, 1.24, 17.7, cB);
                            rSum = rA * 0.65 + rB * 0.55;
                            cSum = max(cA, cB * 0.85);
                        #endif
                            rainGrad = half2(rSum * (0.20 * rainFade));
                            rainHighlight = (half)(cSum * rainFade * 0.24);
                        }
                    }

                    half2 surfGrad = lerp(waterGrad + rainGrad, chocoGrad, chocoMask);
                    half3 baseN = normalize(input.normalWS);
                    half3 normalWS = normalize(half3(baseN.x - surfGrad.x, baseN.y, baseN.z - surfGrad.y));
                    half3 fineNormalWS = normalize(half3(baseN.x - fineGrad.x - rainGrad.x, baseN.y, baseN.z - fineGrad.y - rainGrad.y));

                    half ndotv = saturate(dot(normalWS, viewDirWS));

                    // 2. Shadows & SSAO.
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    float4 shadowCoord = input.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #else
                    float4 shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
                #endif

                    half indirectAO = 1.0h;
                    half directAO = 1.0h;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS.xy);
                    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(screenUV);
                    indirectAO = aoFactor.indirectAmbientOcclusion;
                    directAO = aoFactor.directAmbientOcclusion;
                #endif

                    Light mainLight = GetMainLight(shadowCoord);
                    half atten = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                    half ndotl = saturate(dot(normalWS, mainLight.direction));
                    half wrappedDiff = saturate((dot(normalWS, mainLight.direction) + 0.28h) / 1.28h);
                    half3 direct = mainLight.color * (wrappedDiff * atten * directAO);
                    half3 ambient = SampleSH(normalWS) * indirectAO;

                    // 3. Real optical depth colour (clear green over sunlit sand near banks -> dark marine water far out).
                    half optDepth = pow(depthMask, 0.72h);
                    half shallowClear = (1.0h - smoothstep(0.0h, 0.42h, depthMask)) * (1.0h - stormAmt * 0.55h);
                    half sandMottle = (half)(ValueNoise2D(input.positionWS.xz * 0.42 + float2(waveTime * 0.25, -waveTime * 0.18)) - 0.5) * 0.16h;
                    half3 shallowBed = lerp(_ShallowColor.rgb, _SeabedColor.rgb * (0.85h + sandMottle), shallowClear * 0.48h);
                    half3 deepSea = _DeepColor.rgb;
                    half3 seaAlbedo = lerp(shallowBed, deepSea, saturate(optDepth * 0.88h + (1.0h - ndotv) * 0.20h));

                    // Subtle sunlight subsurface scatter through thin sunlit wave crests (suppressed in storms).
                    half backSun = saturate(dot(viewDirWS, -mainLight.direction) * 0.5h + 0.5h);
                    half sssMask = crestNorm * (0.16h + 0.26h * backSun) * (1.0h - stormAmt * 0.75h) * atten;
                    seaAlbedo += _ShallowColor.rgb * half3(0.45h, 0.82h, 0.68h) * sssMask;

                    // Stormy sea: keep cohesive grey-green body (~85/255 mean brightness) with slightly lighter wave crests.
                    if (stormAmt > 0.01h)
                    {
                        half stormCrestLift = smoothstep(0.28h, 0.88h, crestNorm) * stormAmt;
                        half3 lighterCrest = seaAlbedo * half3(1.24h, 1.32h, 1.28h) + half3(0.024h, 0.036h, 0.032h);
                        seaAlbedo = lerp(seaAlbedo, lighterCrest, stormCrestLift * 0.72h);
                    }

                    // Chocolate body: thick dark couverture + warm milk-choco on folds/banks + swirling cream ribbons.
                    half3 chocoBody = lerp(_AccentColor.rgb * 0.84h, _ShallowColor.rgb, saturate((1.0h - depthMask) * 0.48h + chocoCrest * 0.34h));
                    half bankCream = smoothstep(0.55h, 0.94h, shoreMask) * (half)ValueNoise2D(input.positionWS.xz * 0.35 + float2(waveTime * 0.12, -waveTime * 0.09)) * 0.36h;
                    half totalCream = saturate(creamSwirl * 0.72h + bankCream);
                    half3 creamTint = lerp(lerp(_ShallowColor.rgb, _CreamColor.rgb, 0.48h), _CreamColor.rgb, saturate(creamSwirl * 1.15h));
                    chocoBody = lerp(chocoBody, creamTint, totalCream);

                    half3 waterAlbedo = lerp(seaAlbedo, chocoBody, chocoMask);

                    // 4. Mirror of global photo sky _CRRealSky by physical Schlick Fresnel.
                    half oneMinusV = 1.0h - ndotv;
                    half f2 = oneMinusV * oneMinusV;
                    half schlickWater = 0.02h + 0.98h * (f2 * f2 * oneMinusV);
                    half seaFres = saturate(schlickWater * _FresnelStrength);
                    half chocoFres = saturate((0.035h + 0.36h * f2 * oneMinusV) * (1.0h - totalCream * 0.45h));
                    half reflWeight = lerp(seaFres, chocoFres, chocoMask);

                    float3 reflDir = reflect(-(float3)viewDirWS, (float3)normalWS);
                    half3 skyMirror = SampleWaterPhotoSky(reflDir);
                    // Warm & soften reflections slightly on glossy chocolate so it reads as couverture ganache, not chrome.
                    skyMirror = lerp(skyMirror, skyMirror * half3(0.74h, 0.62h, 0.50h), chocoMask * 0.62h);
                    // Prevent storm cloud reflections from collapsing to black troughs.
                    half3 stormSkyFloor = half3(0.085h, 0.105h, 0.105h);
                    skyMirror = lerp(skyMirror, max(skyMirror, stormSkyFloor), stormAmt * (1.0h - chocoMask));
                    skyMirror *= (0.68h + 0.32h * atten) * indirectAO;
                    skyMirror = min(skyMirror, half3(1.6h, 1.6h, 1.6h));

                    half3 litBody = waterAlbedo * (direct * 0.88h + ambient * lerp(0.96h, 1.08h, stormAmt) + lerp(0.04h, 0.065h, stormAmt));
                    half3 litWater = lerp(litBody, skyMirror, reflWeight);
                    litWater += skyMirror * (rainHighlight * 0.45h);

                    // 5. Sun glitter: sharp small glints near camera (no blown-out blurred patch) capped <= 1.6 before tone mapping.
                    half3 halfVec = normalize(mainLight.direction + viewDirWS);
                    half ndoth = saturate(dot(normalWS, halfVec));
                    half ndothFine = saturate(dot(fineNormalWS, halfVec));
                    half nearCam = (half)(1.0 - smoothstep(10.0, 44.0, camDist));
                    half sunPath = pow(max(ndoth, 1e-4h), lerp(max(22.0h, _GlintPower * 0.28h), 72.0h, nearCam));

                    // Sea glitter: small sharp micro-facet sparks along sunlit track (muted in overcast storm).
                    float sparkScaleA = lerp(3.4, 8.2, (float)nearCam);
                    float sparkScaleB = lerp(7.2, 14.6, (float)nearCam);
                    float sparkCell = ValueNoise2D(input.positionWS.xz * sparkScaleA + float2(waveTime * 2.1, -waveTime * 1.6));
                    float sparkCell2 = ValueNoise2D(input.positionWS.xz * sparkScaleB - float2(waveTime * 2.7, waveTime * 1.9));
                    half sparkNoise = (half)(sparkCell * sparkCell2);
                    half sharpExp = lerp(max(120.0h, _GlintPower * 1.25h), 320.0h, nearCam);
                    half tightGlint = pow(max(ndothFine, 1e-4h), sharpExp) * lerp(1.05h, 0.90h, nearCam);
                    half sparkDots = smoothstep(lerp(0.86h, 0.91h, nearCam), 0.992h, ndothFine * 0.80h + sparkNoise * 0.34h)
                                   * smoothstep(0.16h, 0.72h, sunPath) * 1.65h;
                    half broadWeight = lerp(0.10h, 0.025h, nearCam);
                    half seaGlintFactor = (sunPath * broadWeight + tightGlint + sparkDots)
                                        * _GlintIntensity * (1.0h - stormAmt * 0.72h);

                    // Chocolate highlight: broad soft velvety specular sheen across slow folds (zero hard sparks).
                    half chocoSpec = (pow(max(ndoth, 1e-4h), 24.0h) * 0.48h + pow(max(ndoth, 1e-4h), 72.0h) * 0.34h)
                                   * (1.0h - totalCream * 0.35h);

                    half3 glint = _SunGlintColor.rgb * mainLight.color
                                * (lerp(seaGlintFactor, chocoSpec, chocoMask) * atten * directAO);
                    glint = min(glint, half3(1.6h, 1.6h, 1.6h));

                    // 6. Narrow broken lacy shore foam (0.5-1.6 m, two moving noise layers, transparent holes, thinner away)
                    //    + crest-only whitecaps (zero wind stripes, zero foam on chocolate!).
                    half foam = 0.0h;
                    if (chocoMask < 0.98h)
                    {
                        half capSlopeThresh = lerp(0.115h, 0.092h, stormAmt);
                        half capCrestThresh = lerp(0.50h, 0.46h, stormAmt);
                        half steepCrestMask = smoothstep(capSlopeThresh, capSlopeThresh + 0.095h, slopeMag)
                                            * smoothstep(capCrestThresh, capCrestThresh + 0.26h, crestNorm)
                                            * calmMask;
                        half capDrive = saturate(steepCrestMask);

                        if (shoreMask > 0.52h || capDrive > 0.015h)
                        {
                            float2 wpXZ = input.positionWS.xz;
                            // Two independent moving noise layers + fine bubble detail breaking up the lace.
                            float nMoveA = ValueNoise2D(wpXZ * 0.46 + float2(waveTime * 0.40, -waveTime * 0.29));
                            float nMoveB = ValueNoise2D(wpXZ * 1.32 - float2(waveTime * 0.54,  waveTime * 0.46) + nMoveA * 1.15);
                            float nFine  = ValueNoise2D(wpXZ * 3.15 + float2(waveTime * 0.76, -waveTime * 0.58));

                            float webRidge = 1.0 - abs(nMoveB * 2.0 - 1.0);
                            float webStrands = smoothstep(0.56, 0.88, webRidge * 0.72 + nFine * 0.40);
                            float waterHoles = smoothstep(0.36, 0.72, nMoveB * 0.55 + nFine * 0.45);
                            float lacePattern = saturate(max(webStrands * 0.94, waterHoles * 0.62));
                            float holePunch = smoothstep(0.28, 0.58, nFine * 0.58 + nMoveB * 0.42);

                            half shoreFoam = 0.0h;
                            if (shoreMask > 0.52h)
                            {
                                // TrackBuilder encodes shoreMask = 1 - SmoothStep(0.2m, 3.6m, distToWall):
                                // shoreMask 0.58..0.88 corresponds to ~1.6 m down to ~0.5 m from the bank/boom.
                                float reachStart = lerp(0.86, 0.56, nMoveA);
                                float shoreFalloff = smoothstep(reachStart, 0.985, (float)shoreMask);
                                // Thinner and sparser further away from shore, with transparent water holes throughout.
                                float thinCutoff = lerp(0.76, 0.22, shoreFalloff);
                                float lacyAlpha = smoothstep(thinCutoff, thinCutoff + 0.24, lacePattern) * shoreFalloff;
                                shoreFoam = (half)(lacyAlpha * (0.16 + 0.84 * holePunch) * 0.82);
                            }

                            half crestFoam = 0.0h;
                            if (capDrive > 0.015h)
                            {
                                float capBroken = smoothstep(0.34, 0.74, lacePattern + (float)capDrive * 0.36) * holePunch;
                                crestFoam = (half)(capBroken * (float)capDrive * lerp(0.75, 0.96, (float)stormAmt));
                            }

                            half cover = max(shoreFoam, crestFoam);
                            // Close to the camera the soft patches break up into a see-through lace of bubbles of two sizes
                            // (about 35 and 15 cm): dense foam keeps small holes, thin foam only its strands and a film.
                            float laceNear = 1.0 - smoothstep(14.0, 38.0, camDist);
                            if (laceNear > 0.01 && cover > 0.02h)
                            {
                                float soft = (float)cover;
                                float dense = smoothstep(0.05, 0.85, soft);
                                float fineNear = 1.0 - smoothstep(6.0, 18.0, camDist);
                                float2 laceXZ = wpXZ * 2.8 + float2(nMoveB, nFine) * 1.25 - windDir * (waveTime * 0.20);
                                float webA = smoothstep(lerp(0.58, 0.10, dense), lerp(0.74, 0.46, dense), FoamBubble(laceXZ));
                                float webB = smoothstep(lerp(0.52, 0.14, dense), lerp(0.72, 0.50, dense), FoamBubble(laceXZ * 2.4 + 7.7));
                                float lace = webA * lerp(1.0, webB, 0.55 * fineNear + 0.10);
                            #if defined(_CR_RICH)
                                lace *= 1.0 - 0.30 * fineNear * (1.0 - ValueNoise2D(wpXZ * 31.0));
                            #endif
                                float film = 0.18 * smoothstep(0.03, 0.45, soft);
                                cover = (half)lerp(soft, min(film + lace * 0.80, 0.90) * smoothstep(0.02, 0.12, soft), laceNear);
                            }

                            foam = saturate(cover * _FoamStrength * (1.0h - chocoMask));
                        }
                    }

                    half3 foamLit = _FoamColor.rgb * (mainLight.color * (ndotl * 0.68h * atten * directAO) + ambient * 0.86h + 0.14h);
                    half3 color = lerp(litWater + glint * (1.0h - foam * 0.88h), foamLit, foam);

                    color = MixFog(color, input.fogFactor);
                    return half4(color, 1.0h);
                }

                // Fade micro-ripples smoothly into distance so horizon water stays crisp on phones.
                half rippleFade = (half)saturate(1.0 - (camDist - 42.0) / 170.0);
                float rippleTime = _CRWave0.w > 0.001 ? _CRWaveTime : _Time.y;

                half2 gradA;
                half2 gradB;
                half lostRipples = 0.0h;
                UNITY_BRANCH
                if (_RealWater > 0.1h)
                {
                    EvalRealRipples(input.positionWS.xz, rippleTime, _RippleScale,
                                    _RippleSpeedA.xy, _RippleSpeedB.xy, gradA, gradB, lostRipples);
                }
                else
                {
                    EvalProceduralRipples(input.positionWS.xz, rippleTime, _RippleScale,
                                          _RippleSpeedA.xy, _RippleSpeedB.xy, gradA, gradB);
                }

                half2 ripGrad = (gradA + gradB * 0.82h) * (_RippleStrength * 0.24h * rippleFade);
                half3 baseN = normalize(input.normalWS);
                half3 normalWS = normalize(half3(baseN.x - ripGrad.x, baseN.y, baseN.z - ripGrad.y));

                // Ripples too small to draw still turn some water towards the eye: rough patches far away look darker.
                half ndotv = saturate(dot(normalWS, viewDirWS) + lostRipples * _RippleStrength * 0.16h);
                half depthMask = saturate(input.color.r);
                half crestNorm = saturate(input.waveData.x);
                half slopeMag  = input.waveData.y;

                // Deep teal to turquoise blend driven by both water depth and view angle.
                half rippleTint = (ripGrad.x + ripGrad.y) * 0.14h;
                half deepFactor = saturate(depthMask * 0.76h + (1.0h - ndotv) * 0.34h + rippleTint);
                // Ponds, brooks and swamps with their own mirrored banks keep their own colour, without the teal.
                half3 tealDeep = lerp(_DeepColor.rgb, half3(0.03h, 0.30h, 0.42h), 0.32h * step(_BankMirror.a, 0.1h));
                half3 waterAlbedo = lerp(_ShallowColor.rgb, tealDeep, deepFactor);

                // Sunlit turquoise scatter glowing through thin wave crests.
                half crestGlow = crestNorm * (0.20h + 0.16h * (1.0h - depthMask));
                waterAlbedo += _ShallowColor.rgb * crestGlow;

                // Optional river-mouth accent tint (e.g. Choco Rapids chocolate inflow in vertex color B).
                half accentMask = saturate(input.color.b);
                waterAlbedo = lerp(waterAlbedo, _AccentColor.rgb, accentMask);

                // Fresnel sky reflection at grazing angles.
                half3 reflDir = reflect(-viewDirWS, normalWS);
                half skyGrad = saturate(reflDir.y * 0.85h + 0.25h);
                half3 skyRefl = lerp(_SkyTintColor.rgb * 0.92h, _SkyTintColor.rgb * 1.12h, skyGrad);

                // Calm water of the real look mirrors the sky photo, and low down its own banks and trees.
                half bankMask = 0.0h;
                UNITY_BRANCH
                if (_RealWater > 0.1h)
                {
                    skyRefl = lerp(skyRefl, SampleWaterPhotoSky(float3(reflDir.x, max(reflDir.y, 0.06h), reflDir.z)), 0.60h);
                    // Tree tops and houses are uneven, so the mirrored edge is too.
                    half bankTop = _BankMirror.a * (0.62h + 0.76h * (half)ValueNoise2D(float2(atan2(reflDir.x, reflDir.z) * 19.0, 3.7)));
                    bankMask = (1.0h - smoothstep(bankTop * 0.55h, bankTop * 1.25h + 0.01h, reflDir.y)) * step(0.001h, _BankMirror.a);
                }
                half fresnel = pow(1.0h - ndotv, _FresnelPower) * _FresnelStrength;
                half reflMask = saturate(fresnel * (1.0h - accentMask * 0.50h));

            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord = input.shadowCoord;
            #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
            #else
                float4 shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
            #endif

                half indirectAO = 1.0h;
                half directAO = 1.0h;
            #if defined(_SCREEN_SPACE_OCCLUSION)
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS.xy);
                AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(screenUV);
                indirectAO = aoFactor.indirectAmbientOcclusion;
                directAO = aoFactor.directAmbientOcclusion;
            #endif

                Light mainLight = GetMainLight(shadowCoord);
                half ndotl = dot(normalWS, mainLight.direction);
                half wrapped = saturate((ndotl + 0.38h) / 1.38h);
                half diff = lerp(saturate(ndotl), wrapped, 0.72h);

                half atten = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                half3 direct = mainLight.color * (diff * atten * directAO);
                half3 ambient = SampleSH(normalWS) * indirectAO;

                half3 litBody = waterAlbedo * (direct + ambient * 0.92h + 0.10h);
                half3 mirror = skyRefl * (0.55h + 0.45h * atten);
                mirror = lerp(mirror, _BankMirror.rgb * (mainLight.color * 0.42h + ambient * 0.80h), bankMask);
                half3 litWater = lerp(litBody, mirror, reflMask);

                // Sun glitter (broad shimmer path + tight specular + animated procedural sparkle).
                half3 halfVec = normalize(mainLight.direction + viewDirWS);
                half ndoth = saturate(dot(normalWS, halfVec));
                half specBroad = pow(ndoth, max(12.0h, _GlintPower * 0.20h)) * 0.28h;
                half specTight = pow(ndoth, _GlintPower) * 1.45h;
                half sparklePattern = abs(gradA.x * gradB.y - gradA.y * gradB.x);
                half sparkleCore = pow(ndoth, max(18.0h, _GlintPower * 0.52h));
                half specSpark = smoothstep(0.56h, 0.94h, saturate(sparkleCore + sparklePattern * 0.34h * rippleFade)) * 0.72h;
                half3 glint = _SunGlintColor.rgb * mainLight.color * ((specBroad + specTight + specSpark) * _GlintIntensity * atten);

                // Animated shore foam (vertex color G) + whitecap foam on steep wave crests.
                half shoreMask = saturate(input.color.g);
                half steepCrestMask = smoothstep(0.085h, 0.20h, slopeMag) * smoothstep(0.32h, 0.78h, crestNorm) * saturate(input.color.a);
                half foam = 0.0h;

                if (shoreMask > 0.01h || steepCrestMask > 0.01h)
                {
                    float2 fUV = input.positionWS.xz * _FoamScale;
                    float fn0 = ValueNoise2D(fUV + float2(rippleTime * _FoamSpeed, -rippleTime * _FoamSpeed * 0.63));
                    float fn1 = ValueNoise2D(fUV * 2.15 - float2(rippleTime * _FoamSpeed * 0.71, rippleTime * _FoamSpeed * 0.89));
                    float fPat = fn0 * 0.60 + fn1 * 0.40;

                    half shoreFoam = 0.0h;
                    if (shoreMask > 0.01h)
                    {
                        float lap = sin((float)shoreMask * 14.0 - rippleTime * 2.5 + fPat * 4.0) * 0.5 + 0.5;
                        float innerRim = smoothstep(0.56, 0.80, (float)shoreMask + (fPat - 0.5) * 0.28);
                        float outerLace = smoothstep(0.24, 0.58, (float)shoreMask) * smoothstep(0.45, 0.78, lap * 0.52 + fPat * 0.58) * 0.80;
                        shoreFoam = (half)max(innerRim, outerLace);
                    }

                    half crestFoam = 0.0h;
                    if (steepCrestMask > 0.01h)
                    {
                        float capNoise = smoothstep(0.34, 0.72, fPat + (float)steepCrestMask * 0.45);
                        crestFoam = (half)(capNoise * (float)steepCrestMask * 0.95);
                    }

                    foam = saturate(max(shoreFoam, crestFoam) * _FoamStrength);
                }

                half3 foamLit = _FoamColor.rgb * (direct * 0.62h + ambient * 0.78h + 0.26h);
                half3 color = lerp(litWater + glint * (1.0h - foam * 0.85h), foamLit, foam);

                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            #endif
            }
            ENDHLSL
        }

        // =====================================================================
        //  SHADOW CASTER
        // =====================================================================
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float waveOffset;
                float3 waveNormWS;
                float dummySlope;
                float dummyCrest;
                EvalCRWaterWave(positionWS, (float)input.color.a, waveOffset, waveNormWS, dummySlope, dummyCrest);
                positionWS.y += waveOffset;

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, waveNormWS, _LightDirection));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif

                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return 0;
            }
            ENDHLSL
        }

        // =====================================================================
        //  DEPTH ONLY
        // =====================================================================
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthOnlyVert
            #pragma fragment DepthOnlyFrag

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthOnlyVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float waveOffset;
                float3 dummyN;
                float dummySlope;
                float dummyCrest;
                EvalCRWaterWave(posWS, (float)input.color.a, waveOffset, dummyN, dummySlope, dummyCrest);
                posWS.y += waveOffset;

                output.positionCS = TransformWorldToHClip(posWS);
                return output;
            }

            half DepthOnlyFrag(Varyings input) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return (half)input.positionCS.z;
            }
            ENDHLSL
        }

        // =====================================================================
        //  DEPTH NORMALS — required for Best-tier SSAO
        // =====================================================================
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3  normalWS   : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float waveOffset;
                float3 waveNormWS;
                float dummySlope;
                float dummyCrest;
                EvalCRWaterWave(posWS, (float)input.color.a, waveOffset, waveNormWS, dummySlope, dummyCrest);
                posWS.y += waveOffset;

                output.positionCS = TransformWorldToHClip(posWS);
                output.normalWS = half3(waveNormWS);
                return output;
            }

            half4 DepthNormalsFrag(Varyings input) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return half4(normalize(input.normalWS), 0.0h);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
