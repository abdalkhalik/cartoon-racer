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

            #pragma multi_compile_fragment _ _CR_LIGHT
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

            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                output.shadowCoord = TransformWorldToShadowCoord(posWS);
            #endif

                return output;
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
                // Fade micro-ripples smoothly into distance so horizon water stays crisp on phones.
                half rippleFade = (half)saturate(1.0 - (camDist - 42.0) / 170.0);
                float rippleTime = _CRWave0.w > 0.001 ? _CRWaveTime : _Time.y;

                half2 gradA;
                half2 gradB;
                EvalProceduralRipples(input.positionWS.xz, rippleTime, _RippleScale,
                                      _RippleSpeedA.xy, _RippleSpeedB.xy, gradA, gradB);

                half2 ripGrad = (gradA + gradB * 0.82h) * (_RippleStrength * 0.24h * rippleFade);
                half3 baseN = normalize(input.normalWS);
                half3 normalWS = normalize(half3(baseN.x - ripGrad.x, baseN.y, baseN.z - ripGrad.y));

                half ndotv = saturate(dot(normalWS, viewDirWS));
                half depthMask = saturate(input.color.r);
                half crestNorm = saturate(input.waveData.x);
                half slopeMag  = input.waveData.y;

                // Deep teal to turquoise blend driven by both water depth and view angle.
                half rippleTint = (ripGrad.x + ripGrad.y) * 0.14h;
                half deepFactor = saturate(depthMask * 0.76h + (1.0h - ndotv) * 0.34h + rippleTint);
                half3 tealDeep = lerp(_DeepColor.rgb, half3(0.03h, 0.30h, 0.42h), 0.32h);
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
                half3 litWater = lerp(litBody, skyRefl * (0.55h + 0.45h * atten), reflMask);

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
