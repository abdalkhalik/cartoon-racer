Shader "CartoonRacer/Crafted"
{
    Properties
    {
        _PaintColor   ("Paint Color", Color) = (1, 1, 1, 1)
        _GlassTint    ("Glass Tint", Color) = (0.10, 0.16, 0.24, 0.52)
        _RimColor     ("Rim Color", Color) = (0.88, 0.94, 1.0, 1.0)
        _RimStrength  ("Rim Strength", Range(0.0, 1.0)) = 0.22
        _GlowStrength ("Glow Strength", Range(0.0, 6.0)) = 2.5
        [Toggle(_CRAFTED_GLASS)] _IsGlass ("Glass Mode", Float) = 0
        [HideInInspector] _SrcBlend ("Src Blend", Float) = 1
        [HideInInspector] _DstBlend ("Dst Blend", Float) = 0
        [HideInInspector] _ZWrite   ("ZWrite", Float) = 1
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

        CBUFFER_START(UnityPerMaterial)
            half4 _PaintColor;
            half4 _GlassTint;
            half4 _RimColor;
            half  _RimStrength;
            half  _GlowStrength;
        CBUFFER_END

        half4 _CRSkyTopColor;
        half4 _CRSkyHorizonColor;
        ENDHLSL

        // =====================================================================
        //  FORWARD LIT — vertex-coloured crafted characters & vehicles
        //  COLOR.rgb  = sRGB albedo, COLOR.a = linear smoothness (0..1)
        //  TEXCOORD0  = (metallic, paintMask, ambientOcclusion, glow) in 0..1
        // =====================================================================
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile_local_fragment _ _CRAFTED_GLASS
            #pragma multi_compile_fragment _ _CR_LIGHT
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ FOG_LINEAR

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                float4 extra      : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                half3  normalWS    : TEXCOORD1;
                half4  color       : TEXCOORD2;
                half4  extra       : TEXCOORD3;
                half   fogFactor   : TEXCOORD4;
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD5;
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            half3 EvalCraftedLight(
                half3 lightDir,
                half3 lightCol,
                half3 normalWS,
                half3 viewDirWS,
                half3 diffuseColor,
                half3 albedo,
                half3 f0,
                half  roughness,
                half  roughness2,
                half  metallic,
                half  fabricMask,
                half  oneMinusNdotV)
            {
                half rawNdotL = dot(normalWS, lightDir);
                half ndotl = saturate(rawNdotL);
                // Gentle wrap on non-metals keeps stylized forms readable without crushing dark sides.
                half wrapDiff = saturate((rawNdotL + 0.14h) / 1.14h);
                half diffTerm = lerp(ndotl, wrapDiff, (1.0h - metallic) * 0.42h);

                half3 halfDir = SafeNormalize(lightDir + viewDirWS);
                half ndoth = saturate(dot(normalWS, halfDir));
                half ldoth = saturate(dot(lightDir, halfDir));

                // Mobile-cheap GGX specular (URP normalization, half-precision safe) with
                // a bloom-safe ceiling so sub-pixel chrome edges never spark white specks.
                half d = ndoth * ndoth * (roughness2 - 1.0h) + 1.00001h;
                half ldoth2 = max(0.1h, ldoth * ldoth);
                half ggxSpec = roughness2 / (d * d * ldoth2 * (roughness * 4.0h + 2.0h));
                ggxSpec = min(ggxSpec, 1.8h);

                // Soft fabric sheen (smoothness < 0.35, metallic == 0) replaces sharp specular.
                half graz = oneMinusNdotV * oneMinusNdotV;
                half sheenFactor = graz * (0.28h + 0.32h * (1.0h - ndoth));
                half3 sheenCol = lerp(albedo, half3(1.0h, 1.0h, 1.0h), 0.55h) * (sheenFactor * 0.45h);

                half3 specTerm = lerp(f0 * ggxSpec, sheenCol, fabricMask);
                half3 directSpec = min(lightCol * (specTerm * ndotl), half3(0.65h, 0.65h, 0.65h));
                return lightCol * (diffuseColor * diffTerm) + directSpec;
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS   = half3(normInputs.normalWS);
                output.color      = input.color;
                output.extra      = half4(input.extra);
                output.fogFactor  = (half)ComputeFogFactor(posInputs.positionCS.z);

            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                output.shadowCoord = GetShadowCoord(posInputs);
            #endif

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Convert sRGB vertex albedo to Linear when rendering in Linear space.
                // input.color.a is linear smoothness (0..1) and is kept linear.
            #if !defined(UNITY_COLORSPACE_GAMMA)
                half3 vc = saturate(input.color.rgb);
                half3 vertAlbedo = vc * (vc * (vc * 0.305306011h + 0.682171111h) + 0.0125222878h);
            #else
                half3 vertAlbedo = saturate(input.color.rgb);
            #endif

                half smoothness = saturate(input.color.a);
                half metallic   = saturate(input.extra.x);
                half paintMask  = saturate(input.extra.y);
                half vertAO     = saturate(input.extra.z);
                half glow       = saturate(input.extra.w);

                half3 albedo = vertAlbedo * lerp(half3(1.0h, 1.0h, 1.0h), _PaintColor.rgb, paintMask);
                half3 normalWS = SafeNormalize(input.normalWS);
                half3 viewDirWS = half3(GetWorldSpaceNormalizeViewDir(input.positionWS));
                half ndotv = saturate(dot(normalWS, viewDirWS));
                half oneMinusNdotV = 1.0h - ndotv;
                half fresnel2 = oneMinusNdotV * oneMinusNdotV;
                half fresnel4 = fresnel2 * fresnel2;

            #if defined(_CR_LIGHT)
                Light mainLight = GetMainLight();
                half3 ambientSH = SampleSH(normalWS);

            #if defined(_CRAFTED_GLASS)
                half3 glassBase = albedo * _GlassTint.rgb;
                half3 skyTint = (_CRSkyHorizonColor.a > 0.5h) ? _CRSkyHorizonColor.rgb : half3(0.68h, 0.78h, 0.88h);
                half3 glassColor = glassBase * (ambientSH * 0.50h + mainLight.color * 0.30h)
                                 + skyTint * (0.28h + 0.45h * fresnel2)
                                 + albedo * (glow * _GlowStrength);
                glassColor = MixFog(glassColor, input.fogFactor);
                return half4(glassColor, saturate(lerp(_GlassTint.a, 0.90h, fresnel2)));
            #else
                half rawNdotL = dot(normalWS, mainLight.direction);
                half ndotl = saturate(rawNdotL);
                half wrapDiff = saturate((rawNdotL + 0.16h) / 1.16h);
                half diffTerm = lerp(ndotl, wrapDiff, (1.0h - metallic) * 0.48h);
                half directOcc = lerp(1.0h, vertAO, 0.35h);

                half3 diffuseColor = albedo * (1.0h - metallic * 0.82h);
                half3 halfDir = SafeNormalize(mainLight.direction + viewDirWS);
                half ndoth = saturate(dot(normalWS, halfDir));
                half specPower = lerp(8.0h, 48.0h, smoothness);
                half specVal = pow(max(ndoth, 1e-4h), specPower) * (smoothness * 0.55h + metallic * 0.35h);
                half3 specCol = lerp(half3(0.45h, 0.45h, 0.45h), albedo, metallic);
                half3 directSpec = min(mainLight.color * specCol * (specVal * ndotl), half3(0.55h, 0.55h, 0.55h));

                // Analytical calm silver sky-to-ground gradient for chrome/gloss without cubemap sampling.
                half3 indirectSpec = half3(0.0h, 0.0h, 0.0h);
                if (metallic > 0.08h || smoothness > 0.45h)
                {
                    half skyT = saturate(normalWS.y * 0.5h + 0.5h);
                    half3 skyCol = (_CRSkyHorizonColor.a > 0.5h) ? _CRSkyHorizonColor.rgb : half3(0.76h, 0.80h, 0.85h);
                    half skyGrey = dot(skyCol, half3(0.299h, 0.587h, 0.114h));
                    half3 calmSky = lerp(skyCol, half3(skyGrey, skyGrey, skyGrey), 0.50h);
                    half3 groundSilver = ambientSH * 0.58h;
                    half3 envGrad = lerp(groundSilver, calmSky, skyT);
                    half envAmt = saturate(metallic * 0.72h + smoothness * fresnel2 * 0.35h);
                    indirectSpec = min(lerp(half3(0.08h, 0.08h, 0.08h), albedo, metallic) * envGrad * (envAmt * vertAO * 1.25h),
                                       half3(0.75h, 0.75h, 0.75h));
                }

                half3 color = diffuseColor * (mainLight.color * (diffTerm * directOcc) + ambientSH * vertAO)
                            + directSpec
                            + indirectSpec
                            + albedo * (glow * _GlowStrength);
                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            #endif
            #else
                // Geometric specular anti-aliasing: widen roughness from screen-space normal curvature
                // so thin spokes, rims and chrome tubes stay calm at chase-camera distance.
                float3 nF = float3(normalWS);
                float3 dndu = ddx(nF);
                float3 dndv = ddy(nF);
                half normalVariance = (half)(0.25 * (dot(dndu, dndu) + dot(dndv, dndv)));
                half kernelRoughness2 = min(normalVariance, 0.18h);

            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord = input.shadowCoord;
            #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
            #else
                float4 shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
            #endif

                Light mainLight = GetMainLight(shadowCoord);
                half3 ambientSH = SampleSH(normalWS);

            #if defined(_CRAFTED_GLASS)
                half3 glassBase = albedo * _GlassTint.rgb;
                half3 reflectWS = reflect(-viewDirWS, normalWS);
                half glassPerceptual = max(1.0h - max(smoothness, 0.88h), 0.04h);
                half glassRough = glassPerceptual * glassPerceptual;
                half glassRough2 = saturate(glassRough * glassRough + kernelRoughness2);
                half glassEnvRoughness = max(glassPerceptual, sqrt(sqrt(glassRough2)));
                half3 envReflRaw = GlossyEnvironmentReflection(reflectWS, glassEnvRoughness, 1.0h);
                half envReflGrey = dot(envReflRaw, half3(0.299h, 0.587h, 0.114h));
                half3 envRefl = min(lerp(envReflRaw, half3(envReflGrey, envReflGrey, envReflGrey), 0.45h), half3(0.95h, 0.95h, 0.95h));

                half glassFresnel = saturate(0.14h + 0.86h * fresnel4);

                half3 glassHalfDir = SafeNormalize(mainLight.direction + viewDirWS);
                half glassNdotH = saturate(dot(normalWS, glassHalfDir));
                half glint = pow(glassNdotH, 96.0h) * 1.1h
                           * mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                half3 glassGlint = min(mainLight.color * glint, half3(0.75h, 0.75h, 0.75h));

                half3 glassColor = glassBase * (ambientSH * 0.45h + mainLight.color * 0.25h)
                                 + envRefl * (0.65h + 0.95h * glassFresnel)
                                 + glassGlint
                                 + albedo * (glow * _GlowStrength);

                half glassAlpha = saturate(lerp(_GlassTint.a, 0.94h, glassFresnel) + min(glint, 0.75h) * 0.35h);
                glassColor = MixFog(glassColor, input.fogFactor);
                return half4(glassColor, glassAlpha);
            #else
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS.xy);
                half indirectAO = 1.0h;
                half directAO = 1.0h;
            #if defined(_SCREEN_SPACE_OCCLUSION)
                AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(screenUV);
                indirectAO = aoFactor.indirectAmbientOcclusion;
                directAO = aoFactor.directAmbientOcclusion;
            #endif

                half indirectOcc = vertAO * indirectAO;
                half directOcc = lerp(1.0h, vertAO, 0.35h) * directAO;

                half perceptualRoughness = 1.0h - smoothness;
                half roughness = max(perceptualRoughness * perceptualRoughness, 0.04h);
                half roughness2 = saturate(roughness * roughness + kernelRoughness2);
                roughness = sqrt(roughness2);
                half envRoughness = max(perceptualRoughness, sqrt(roughness));
                half3 f0 = lerp(half3(0.04h, 0.04h, 0.04h), albedo, metallic);
                half3 diffuseColor = albedo * (1.0h - metallic);

                // Smoothly enter fabric sheen mode when smoothness < 0.35 and metallic ~ 0.
                half fabricMask = saturate((0.35h - smoothness) * 12.0h) * saturate(1.0h - metallic * 20.0h);

                half mainAtten = mainLight.distanceAttenuation * mainLight.shadowAttenuation * directOcc;
                half3 directLighting = EvalCraftedLight(
                    mainLight.direction,
                    mainLight.color * mainAtten,
                    normalWS,
                    viewDirWS,
                    diffuseColor,
                    albedo,
                    f0,
                    roughness,
                    roughness2,
                    metallic,
                    fabricMask,
                    oneMinusNdotV);

            #if defined(_ADDITIONAL_LIGHTS)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = screenUV;
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, input.positionWS);
                        half addAtten = addLight.distanceAttenuation * addLight.shadowAttenuation * directOcc;
                        directLighting += EvalCraftedLight(
                            addLight.direction,
                            addLight.color * addAtten,
                            normalWS,
                            viewDirWS,
                            diffuseColor,
                            albedo,
                            f0,
                            roughness,
                            roughness2,
                            metallic,
                            fabricMask,
                            oneMinusNdotV);
                    LIGHT_LOOP_END
                }
            #endif

                half3 indirectDiffuse = diffuseColor * ambientSH * indirectOcc;

                // Calm silver reflection for metals & glossy paint: geometric AA widens the lookup mip,
                // sky colour is mixed 45% towards its own grey, and chrome blends gently into a soft
                // sky-to-ground gradient with a bloom-safe cap.
                half3 indirectSpec = half3(0.0h, 0.0h, 0.0h);
                if (smoothness > 0.28h || metallic > 0.05h)
                {
                    half3 reflectWS = reflect(-viewDirWS, normalWS);
                    half finalEnvRoughness = max(envRoughness, metallic * 0.26h);
                    half3 envSample = GlossyEnvironmentReflection(reflectWS, finalEnvRoughness, indirectOcc);

                    half envGrey = dot(envSample, half3(0.299h, 0.587h, 0.114h));
                    half3 calmEnv = lerp(envSample, half3(envGrey, envGrey, envGrey), 0.45h);

                    half gradT = smoothstep(-0.65h, 0.65h, reflectWS.y);
                    half shGrey = dot(ambientSH, half3(0.299h, 0.587h, 0.114h));
                    half3 groundSilver = lerp(ambientSH, half3(shGrey, shGrey, shGrey), 0.60h) * 0.68h;
                    half skyBase = max(envGrey, 0.72h);
                    half3 skySilver = lerp(calmEnv, half3(skyBase, skyBase * 1.01h, skyBase * 1.04h), 0.35h);
                    half3 chromeGrad = lerp(groundSilver, skySilver, gradT);

                    calmEnv = lerp(calmEnv, chromeGrad, metallic * 0.48h);
                    calmEnv = min(calmEnv, half3(0.88h, 0.88h, 0.88h));

                    half aaSmoothness = 1.0h - finalEnvRoughness;
                    half3 envFresnel = lerp(f0, max(half3(aaSmoothness, aaSmoothness, aaSmoothness), f0), fresnel4);
                    half envWeight = saturate(max(metallic, aaSmoothness * aaSmoothness));
                    indirectSpec = min(envFresnel * (calmEnv * envWeight), half3(0.85h, 0.85h, 0.85h));
                }

                // Small sky-biased Fresnel rim keeps character silhouettes crisp at chase distance.
                half rimMask = fresnel4 * saturate(normalWS.y * 0.5h + 0.65h);
                half3 rimTint = _RimColor.rgb * (mainLight.color * 0.55h + ambientSH * 0.45h);
                half3 rim = rimTint * (rimMask * _RimStrength * indirectOcc);

                half3 emission = albedo * (glow * _GlowStrength);

                half3 color = directLighting + indirectDiffuse + indirectSpec + rim + emission;
                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            #endif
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
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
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
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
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
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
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
