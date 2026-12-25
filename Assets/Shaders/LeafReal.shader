Shader "CartoonRacer/LeafReal"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Cutoff ("Alpha Cutoff", Range(0.05, 0.95)) = 0.45
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
            "RenderPipeline" = "UniversalPipeline"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half  _Cutoff;
        CBUFFER_END

        // Global weather, sky and leaf-atlas bindings (outside UnityPerMaterial for SRP Batcher).
        float  _CRWet;
        float  _CRRain;
        float  _CRSnowCover;
        half4  _CRSkyTopColor;
        half4  _CRSkyHorizonColor;
        float  _CRRealSkyYaw;
        float4 _CRSkyGrade;

        TEXTURE2D(_CRRealLeaves);
        SAMPLER(sampler_CRRealLeaves);

        // Gentle wind sway driven strictly by vertex alpha (< 0.95 = foliage, >= 0.95 = zero sway).
        float3 ApplyFoliageWindWS(float3 positionWS, half vertexAlpha)
        {
            if (vertexAlpha >= 0.95h)
                return positionWS;

            float sway = saturate((0.90 - (float)vertexAlpha) * 1.1764706);
            if (sway <= 0.001)
                return positionWS;

            float rainGust = saturate(_CRRain);
            float gustBoost = 1.0 + rainGust * 0.72;
            float t = _Time.y * (1.42 + rainGust * 0.55);
            float phaseA = t + positionWS.x * 0.23 + positionWS.z * 0.19 + positionWS.y * 0.14;
            float phaseB = t * 1.73 - positionWS.x * 0.41 + positionWS.z * 0.37;

            float waveX = sin(phaseA) * 0.70 + sin(phaseB) * 0.30;
            float waveZ = cos(phaseA * 0.87 + 1.10) * 0.65 + cos(phaseB * 1.12) * 0.35;
            float amp = (0.042 + 0.095 * sway) * sway * gustBoost;

            positionWS.x += waveX * amp;
            positionWS.z += waveZ * amp * 0.82;
            positionWS.y += waveX * 0.16 * amp;
            return positionWS;
        }

        // Maps leaf card uv0 (xy = 0..1 local card, z = 100 + card 0..15, up to 0.25 more = in flower) into the 4x4 RealLeaves atlas
        // (card 0 top-left, then left-to-right, then down; Unity V points up).
        float2 ComputeLeafAtlasUV(float4 uv0)
        {
            if (uv0.z < 99.5)
                return uv0.xy;

            float card = clamp(floor(uv0.z - 100.0 + 0.5), 0.0, 15.0);
            float rowFromTop = floor(card * 0.25);
            float col = card - rowFromTop * 4.0;
            float rowFromBottom = 3.0 - rowFromTop;
            float2 localUV = lerp(0.002, 0.998, saturate(uv0.xy));
            return (float2(col, rowFromBottom) + localUV) * 0.25;
        }

        void ClipLeafAlpha(half texAlpha)
        {
            half sharpened = (texAlpha - _Cutoff) / max(fwidth(texAlpha), 0.0001h) + 0.5h;
            clip(sharpened - 0.5h);
        }
        ENDHLSL

        // =====================================================================
        //  UNIVERSAL FORWARD — two-sided alpha-cut leaf & grass cards (<= 2 taps)
        // =====================================================================
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile_fragment _ _CR_LIGHT _CR_RICH
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ FOG_LINEAR
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "HeadLights.hlsl"

            TEXTURE2D(_CRRealSky);
            SAMPLER(sampler_CRRealSky);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                float4 uv0        : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                half3  normalWS    : TEXCOORD1;
                half4  color       : TEXCOORD2;
                float4 atlasLocal  : TEXCOORD3; // xy = atlas UV, z = local V (0..1), w = shade (0..1)
                half   fogFactor   : TEXCOORD4;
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

            half3 GetFogHazeColor()
            {
                return (_CRSkyHorizonColor.a > 0.5h) ? _CRSkyHorizonColor.rgb : (half3)unity_FogColor.rgb;
            }

            half3 SampleGradedSky(float3 dir)
            {
                float3 d = normalize(dir);
                float u = frac(atan2(d.x, d.z) * 0.159154943 + _CRRealSkyYaw);
                float v = saturate(asin(clamp(d.y, 0.0, 1.0)) * 0.636619772);
                half3 skyCol = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, float2(u, v), 0.0).rgb;

                half desatBase = saturate((half)_CRSkyGrade.x);
                half luma = dot(skyCol, half3(0.299h, 0.587h, 0.114h));
                half blueExcess = saturate((skyCol.b - max(skyCol.r, skyCol.g)) * 2.5h);
                half desat = saturate(desatBase * lerp(0.80h, 1.12h, blueExcess));
                skyCol = lerp(skyCol, half3(luma, luma, luma), desat);

                half hazeStrength = saturate((half)_CRSkyGrade.y);
                float seamH = max(_CRSkyGrade.z, 0.0556);
                half lowHaze = 1.0h - (half)smoothstep(0.0, seamH, v);
                half seamBlend = 1.0h - (half)smoothstep(0.0, 0.0556, v);
                float invV = 1.0 - saturate(v);
                float invV2 = invV * invV;
                half highTail = (half)(invV2 * invV2 * 0.14) * hazeStrength;
                half lowCombined = max(seamBlend, lowHaze * hazeStrength);
                half hazeAmt = saturate(lowCombined + highTail * (1.0h - lowCombined));
                return lerp(skyCol, GetFogHazeColor(), hazeAmt);
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                if (input.color.a < 0.95h)
                {
                    posInputs.positionWS = ApplyFoliageWindWS(posInputs.positionWS, input.color.a);
                    posInputs.positionCS = TransformWorldToHClip(posInputs.positionWS);
                }
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = half3(normInputs.normalWS);
                output.color = input.color;
                // The wind weight is used up; from here on alpha says how much of the card is in flower.
                float cardNo = input.uv0.z - 100.0;
                output.color.a = (half)saturate((cardNo - floor(cardNo + 0.5)) * 4.0);
                output.atlasLocal = float4(ComputeLeafAtlasUV(input.uv0), saturate(input.uv0.y), saturate(input.uv0.w));
                output.fogFactor = (half)ComputeFogFactor(posInputs.positionCS.z);

            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                output.shadowCoord = GetShadowCoord(posInputs);
            #endif

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Sample 1: RealLeaves atlas (true sRGB colours + alpha cutout sharpened with fwidth).
                half4 leafTex = SAMPLE_TEXTURE2D(_CRRealLeaves, sampler_CRRealLeaves, input.atlasLocal.xy);
                ClipLeafAlpha(leafTex.a);

            #if !defined(UNITY_COLORSPACE_GAMMA)
                half3 vc = saturate(input.color.rgb);
                half3 vertCol = vc * (vc * (vc * 0.305306011h + 0.682171111h) + 0.0125222878h);
            #else
                half3 vertCol = input.color.rgb;
            #endif

                // Blossom: the clump keeps its light and shade, but the petals are pale and take their colour from the tint.
                half bloom = input.color.a;
                if (bloom > 0.01h)
                {
                    half petal = saturate(sqrt(dot(leafTex.rgb, half3(0.30h, 0.59h, 0.11h))) * 1.9h);
                    leafTex.rgb = lerp(leafTex.rgb, half3(petal, petal, petal), bloom);
                }

                half3 albedo = saturate(leafTex.rgb * vertCol * _BaseColor.rgb);
                // Keep soft crown-centred / upward normals intact on both sides (do not flip for back faces).
                half3 normalWS = SafeNormalize(input.normalWS);
                half localV = (half)input.atlasLocal.z;
                half occ = (half)input.atlasLocal.w;

            #if defined(_CR_LIGHT)
                Light mainLight = GetMainLight();
                half rawNdotL = dot(normalWS, mainLight.direction);
                half diff = saturate((rawNdotL + 0.45h) / 1.45h);
                half3 color = albedo * (mainLight.color * (diff * (1.0h - occ * 0.25h))
                                      + SampleSH(normalWS) * (1.0h - occ * 0.65h));
                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            #else
                half wetAmt = saturate((half)_CRWet);
                half snowAmt = saturate((half)_CRSnowCover);
                half snowMask = 0.0h;

                if (wetAmt > 0.001h)
                {
                    albedo *= lerp(1.0h, 0.70h, wetAmt);
                }

                // Snow collects on upward-facing upper portions of the leaf cards.
                if (snowAmt > 0.001h)
                {
                    float sn = ValueNoise2D(input.positionWS.xz * 0.22 + float2(7.1, 13.7));
                    // It lies in clumps on the boughs with green needles between them, never as one white sheet.
                    float clump = ValueNoise2D(float2((input.positionWS.x + input.positionWS.z) * 0.95, input.positionWS.y * 2.3) + float2(3.7, 19.1));
                    half topMask = smoothstep(0.40h, 0.82h, normalWS.y * 0.62h + localV * 0.18h + (half)((sn - 0.5) * 0.22 + (clump - 0.5) * 0.95));
                    snowMask = saturate(topMask * snowAmt * 1.2h);
                    albedo = lerp(albedo, half3(0.72h, 0.78h, 0.86h), snowMask);
                }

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
                half3 viewDirWS = half3(GetWorldSpaceNormalizeViewDir(input.positionWS));
                half ndotv = saturate(dot(normalWS, viewDirWS));

                half rawNdotL = dot(normalWS, mainLight.direction);
                half diff = saturate((rawNdotL + 0.45h) / 1.45h);
                half atten = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                half directOcc = (1.0h - occ * 0.25h) * directAO;
                half ambientOcc = (1.0h - occ * 0.65h) * indirectAO;

                half3 direct = albedo * mainLight.color * (diff * atten * directOcc);
                half3 ambient = albedo * SampleSH(normalWS) * ambientOcc;

                // Subtle warm sunlight transmission when viewing thin foliage against the sun.
                half sunOpp = saturate(dot(-viewDirWS, mainLight.direction));
                direct *= 1.0h - snowMask * smoothstep(0.0h, 0.75h, sunOpp) * 0.55h;
                half transBack = pow(max(sunOpp, 1e-4h), 3.0h) * 0.52h + sunOpp * 0.20h;
                half edgeRim = pow(max(1.0h - ndotv, 1e-4h), 2.0h);
                half3 transAlbedo = albedo * lerp(half3(1.26h, 1.20h, 0.72h), half3(1.02h, 0.96h, 0.96h), bloom) + albedo * 0.08h;
                half transWeight = (transBack + edgeRim * (0.14h + 0.24h * sunOpp))
                                 * (0.35h + 0.65h * atten)
                                 * (1.0h - snowMask);
                half3 transmission = mainLight.color * transAlbedo * (transWeight * directOcc);

                half3 headLocalDiff = albedo * (CRHeadAndLocalLights(input.positionWS, normalWS) * directOcc);
                half3 color = direct + headLocalDiff + ambient + transmission;

                // Sample 2 (only when wet): sky sheen & rain specular glint on damp leaves.
                // The normals point away from the middle of the crown and are not flipped, so on the far side of the
                // crown they face away from the eye: those leaves are seen from below and must not mirror the sky.
                half activeWet = wetAmt * (1.0h - snowMask);
                if (activeWet > 0.02h)
                {
                    half3 reflectWS = reflect(-viewDirWS, normalWS);
                    half oneMinusV = 1.0h - ndotv;
                    half facing = smoothstep(0.0h, 0.45h, dot(normalWS, viewDirWS));
                    half leafTone = saturate(dot(leafTex.rgb, half3(0.299h, 0.587h, 0.114h)) * 4.0h);
                    half fres = (0.04h + 0.24h * (oneMinusV * oneMinusV * oneMinusV)) * facing * lerp(0.30h, 1.0h, leafTone);
                    half3 skySheen = SampleGradedSky(reflectWS);
                    half3 halfDir = SafeNormalize(mainLight.direction + viewDirWS);
                    half wetSpec = pow(max(saturate(dot(normalWS, halfDir)), 1e-4h), 32.0h) * atten * directOcc;
                    color += (skySheen * fres + mainLight.color * (wetSpec * 0.28h)) * (activeWet * ambientOcc);
                }

                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            #endif
            }
            ENDHLSL
        }

        // =====================================================================
        //  SHADOW CASTER (with alpha cutout & wind sway)
        // =====================================================================
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                float4 uv0        : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 atlasUV    : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = ApplyFoliageWindWS(TransformObjectToWorld(input.positionOS.xyz), input.color.a);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif

                output.positionCS = positionCS;
                output.atlasUV = ComputeLeafAtlasUV(input.uv0);
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half alpha = SAMPLE_TEXTURE2D(_CRRealLeaves, sampler_CRRealLeaves, input.atlasUV).a;
                ClipLeafAlpha(alpha);
                return 0;
            }
            ENDHLSL
        }

        // =====================================================================
        //  DEPTH ONLY (with alpha cutout & wind sway)
        // =====================================================================
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthOnlyVert
            #pragma fragment DepthOnlyFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4  color      : COLOR;
                float4 uv0        : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 atlasUV    : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthOnlyVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = ApplyFoliageWindWS(TransformObjectToWorld(input.positionOS.xyz), input.color.a);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.atlasUV = ComputeLeafAtlasUV(input.uv0);
                return output;
            }

            half DepthOnlyFrag(Varyings input) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half alpha = SAMPLE_TEXTURE2D(_CRRealLeaves, sampler_CRRealLeaves, input.atlasUV).a;
                ClipLeafAlpha(alpha);
                return (half)input.positionCS.z;
            }
            ENDHLSL
        }

        // =====================================================================
        //  DEPTH NORMALS — required for Best-tier SSAO (with alpha cutout)
        // =====================================================================
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                float4 uv0        : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3  normalWS   : TEXCOORD0;
                float2 atlasUV    : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = ApplyFoliageWindWS(TransformObjectToWorld(input.positionOS.xyz), input.color.a);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
                output.atlasUV = ComputeLeafAtlasUV(input.uv0);
                return output;
            }

            half4 DepthNormalsFrag(Varyings input) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half alpha = SAMPLE_TEXTURE2D(_CRRealLeaves, sampler_CRRealLeaves, input.atlasUV).a;
                ClipLeafAlpha(alpha);
                return half4(normalize(input.normalWS), 0.0h);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
