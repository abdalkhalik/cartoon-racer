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
        _RealDetail   ("Real Detail", Range(0.0, 1.0)) = 0.0
        [NoScaleOffset] _SkinTex ("Skin Texture", 2D) = "white" {}
        [NoScaleOffset] _SkinNTex ("Skin Detail", 2D) = "gray" {}
        _Dust         ("Dust", Range(0.0, 1.0)) = 0.0
        _Mud          ("Mud", Range(0.0, 1.0)) = 0.0
        _Wet          ("Wet", Range(0.0, 1.0)) = 0.0
        _Wear         ("Wear", Range(0.0, 1.0)) = 0.0
        _DustColor    ("Dust Color", Color) = (0.74, 0.62, 0.46, 1.0)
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
            half  _RealDetail;
            half  _Dust;
            half  _Mud;
            half  _Wet;
            half  _Wear;
            half4 _DustColor;
        CBUFFER_END

        half4 _CRSkyTopColor;
        half4 _CRSkyHorizonColor;
        half4 _CRGroundColor;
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
            #pragma target 3.5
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
            #include "HeadLights.hlsl"

            TEXTURE2D(_SkinTex);
            SAMPLER(sampler_SkinTex);
            TEXTURE2D(_SkinNTex);
            SAMPLER(sampler_SkinNTex);

            TEXTURE2D_ARRAY(_CRRealColor);
            SAMPLER(sampler_CRRealColor);
            TEXTURE2D_ARRAY(_CRRealDetail);
            SAMPLER(sampler_CRRealDetail);
            TEXTURE2D(_CRRealSky);
            SAMPLER(sampler_CRRealSky);

            float  _CRLayerSlot[64];
            float  CRSlot(float id) { return _CRLayerSlot[(int)clamp(id + 0.5, 0.0, 63.0)]; }

            float  _CRRealSkyYaw;
            float4 _CRSkyGrade; // x = desaturation, y = haze strength, z = haze height

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                float4 extra      : TEXCOORD0;
                float4 surfUV     : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS      : SV_POSITION;
                float3 positionWS      : TEXCOORD0;
                half3  normalWS        : TEXCOORD1;
                half4  color           : TEXCOORD2;
                half4  extra           : TEXCOORD3;
                half4  normalOSFog     : TEXCOORD4;
                float4 surfUV          : TEXCOORD5;
                float4 positionOSSlice : TEXCOORD6; // xyz = positionOS, w = resolved array slice (-1 = none)
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord     : TEXCOORD7;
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

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float ValueNoise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(i + float3(0.0, 0.0, 0.0));
                float n100 = Hash31(i + float3(1.0, 0.0, 0.0));
                float n010 = Hash31(i + float3(0.0, 1.0, 0.0));
                float n110 = Hash31(i + float3(1.0, 1.0, 0.0));
                float n001 = Hash31(i + float3(0.0, 0.0, 1.0));
                float n101 = Hash31(i + float3(1.0, 0.0, 1.0));
                float n011 = Hash31(i + float3(0.0, 1.0, 1.0));
                float n111 = Hash31(i + float3(1.0, 1.0, 1.0));

                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);

                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);
                return lerp(nxy0, nxy1, f.z);
            }

            void EvalGrimeNoise(float3 posOS, out half n6, out half n23)
            {
                n6  = (half)ValueNoise3D(posOS * 6.0);
                n23 = (half)ValueNoise3D(posOS * 23.0 + float3(11.3, 5.7, 19.1));
            }

            // Photo-sky & warm-street environment for real clear coat, chrome, helmet and glass.
            // skyLod: ~3.5 for paint & helmet (soft cloud shapes), ~3.0 for glass, ~1.5 for chrome.
            half3 SampleRealEnv(half3 reflectWS, half perceptualRoughness, half indirectOcc, half skyLod)
            {
                float3 d = SafeNormalize((float3)reflectWS);
                float az = (abs(d.x) + abs(d.z) > 1e-5) ? atan2(d.x, d.z) : 0.0;
                float u = frac(az * 0.159154943 + _CRRealSkyYaw);
                float v = saturate(asin(clamp(d.y, 0.0, 1.0)) * 0.636619772);
                half3 skyCol = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, float2(u, v), (float)skyLod).rgb;

                half skySum = skyCol.r + skyCol.g + skyCol.b;
                if (skySum < 0.001h)
                {
                    skyCol = GlossyEnvironmentReflection(reflectWS, perceptualRoughness, 1.0h);
                }
                else
                {
                    // Soften clouds for high LOD even when _CRRealSky has no mipmaps:
                    // combine a tight 5-tap average at skyLod with the hardware-filtered reflection probe.
                    if (skyLod >= 2.2h)
                    {
                        float du = (float)skyLod * 0.0042;
                        float dv = (float)skyLod * 0.0135;
                        half3 s1 = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, float2(frac(u + du), saturate(v + dv)), (float)skyLod).rgb;
                        half3 s2 = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, float2(frac(u - du), saturate(v + dv)), (float)skyLod).rgb;
                        half3 s3 = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, float2(frac(u + du), saturate(v - dv)), (float)skyLod).rgb;
                        half3 s4 = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, float2(frac(u - du), saturate(v - dv)), (float)skyLod).rgb;
                        skyCol = skyCol * 0.28h + (s1 + s2 + s3 + s4) * 0.18h;

                        half probeRough = saturate(max(perceptualRoughness, skyLod * 0.105h));
                        half3 blurredEnv = GlossyEnvironmentReflection(reflectWS, probeRough, 1.0h);
                        skyCol = lerp(skyCol, blurredEnv, saturate((skyLod - 1.5h) * 0.30h));
                    }
                    else if (perceptualRoughness > 0.12h)
                    {
                        half3 blurredEnv = GlossyEnvironmentReflection(reflectWS, perceptualRoughness, 1.0h);
                        skyCol = lerp(skyCol, blurredEnv, saturate((perceptualRoughness - 0.12h) * 2.0h));
                    }

                    // Apply world sky grading (_CRSkyGrade: x = desat, y = haze strength, z = haze height).
                    half desatBase = saturate((half)_CRSkyGrade.x);
                    half skyLuma = dot(skyCol, half3(0.299h, 0.587h, 0.114h));
                    half blueExcess = saturate((skyCol.b - max(skyCol.r, skyCol.g)) * 2.5h);
                    half desat = saturate(desatBase * lerp(0.80h, 1.12h, blueExcess));
                    skyCol = lerp(skyCol, half3(skyLuma, skyLuma, skyLuma), desat);

                    half3 fogCol = (_CRSkyHorizonColor.a > 0.5h) ? _CRSkyHorizonColor.rgb : (half3)unity_FogColor.rgb;
                    half hazeStrength = saturate((half)_CRSkyGrade.y);
                    float seamH = max(_CRSkyGrade.z, 0.0556);
                    half lowHaze = 1.0h - (half)smoothstep(0.0, seamH, v);
                    half seamBlend = 1.0h - (half)smoothstep(0.0, 0.0556, v);
                    float invV = 1.0 - saturate(v);
                    float invV2 = invV * invV;
                    half highTail = (half)(invV2 * invV2 * 0.14) * hazeStrength;
                    half lowCombined = max(seamBlend, lowHaze * hazeStrength);
                    half hazeAmt = saturate(lowCombined + highTail * (1.0h - lowCombined));
                    skyCol = lerp(skyCol, fogCol, hazeAmt);
                }

                // Smooth horizon line between afternoon sky above and dark warm Baghdad street below.
                half horizonSoft = max(0.04h, max(perceptualRoughness * 0.45h, skyLod * 0.035h));
                half skyMask = smoothstep(-horizonSoft, horizonSoft, (half)d.y);
                half groundGrad = saturate(-(half)d.y * 1.6h);
                half3 warmGround = lerp(half3(0.14h, 0.095h, 0.058h), half3(0.042h, 0.028h, 0.016h), groundGrad);

                half3 envCol = lerp(warmGround, skyCol, skyMask);
                return min(envCol * indirectOcc, half3(2.5h, 2.5h, 2.5h));
            }

            // Turns bright toy car paint into deep automotive enamel in linear space; leaves neutral/cream untouched.
            half3 RealEnamelPaint(half3 paintLinear)
            {
                half pLuma = dot(paintLinear, half3(0.2126h, 0.7152h, 0.0722h));
                half pMax = max(paintLinear.r, max(paintLinear.g, paintLinear.b));
                half pMin = min(paintLinear.r, min(paintLinear.g, paintLinear.b));
                half chromaMask = smoothstep(0.10h, 0.28h, pMax - pMin);

                half3 pSat = saturate(max(paintLinear * 0.20h, lerp(half3(pLuma, pLuma, pLuma), paintLinear, 1.32h)));
                half brightMask = smoothstep(0.08h, 0.85h, pMax);
                half pastelDamp = lerp(1.0h, 0.46h, smoothstep(0.055h, 0.125h, pMin))
                                * lerp(1.0h, 0.86h, smoothstep(0.42h, 0.68h, pLuma));
                half darken = lerp(0.90h, 0.48h * pastelDamp, brightMask);

                return lerp(paintLinear, pSat * darken, chromaMask);
            }

            float3 ApplyDetailNormalCotangent(
                float3 normalWS,
                float3 dp1,
                float3 dp2,
                float2 duv1,
                float2 duv2,
                float2 nxy,
                float  strength)
            {
                float3 dp2perp = cross(dp2, normalWS);
                float3 dp1perp = cross(normalWS, dp1);
                float handed = dot(dp2perp, dp1) < 0.0 ? -1.0 : 1.0;

                float3 T = (dp2perp * duv1.x + dp1perp * duv2.x) * handed;
                float3 B = (dp2perp * duv1.y + dp1perp * duv2.y) * handed;

                float tLen = dot(T, T);
                float bLen = dot(B, B);
                if (tLen < 1e-10 || bLen < 1e-10)
                    return normalWS;

                T *= rsqrt(tLen);
                B *= rsqrt(bLen);

                float2 snxy = nxy * strength;
                float snz = sqrt(saturate(1.0 - dot(snxy, snxy)));
                return SafeNormalize(T * snxy.x + B * snxy.y + normalWS * snz);
            }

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

            half3 EvalRealCraftedLight(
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
                half  skinLike,
                half  clothMask,
                half  fresnel4,
                half  clearCoatWeight,
                half3 coatNormalWS,
                half  coatRough,
                half  coatRough2)
            {
                half rawNdotL = dot(normalWS, lightDir);
                half ndotl = saturate(rawNdotL);

                // No cartoon wrap (0); skin-like pixels use soft RGB terminator wrap (R 0.38, G 0.18, B 0.10).
                half3 diffTerm = half3(ndotl, ndotl, ndotl);
                if (skinLike > 0.001h)
                {
                    half3 skinWrap = half3(0.38h, 0.18h, 0.10h);
                    half3 skinDiff = saturate((rawNdotL + skinWrap) / (1.0h + skinWrap));
                    diffTerm = lerp(diffTerm, skinDiff, skinLike * (1.0h - metallic));
                }

                half3 halfDir = SafeNormalize(lightDir + viewDirWS);
                half ndoth = saturate(dot(normalWS, halfDir));
                half ldoth = saturate(dot(lightDir, halfDir));

                float d = (float)ndoth * (float)ndoth * ((float)roughness2 - 1.0) + 1.00001;
                float ldoth2 = max(0.1, (float)ldoth * (float)ldoth);
                float ggxF = (float)roughness2 / max(d * d * ldoth2 * ((float)roughness * 4.0 + 2.0), 1e-5);
                half ggxSpec = (half)min(ggxF, 64.0);

                // Matte cotton/nomex cloth cuts dielectric GGX specular to 0.15x to avoid broad latex glare.
                half specScale = lerp(1.0h, 0.15h, clothMask);
                half3 directSpec = min(lightCol * (f0 * (ggxSpec * ndotl * specScale)), half3(6.0h, 6.0h, 6.0h));

                half3 extra = half3(0.0h, 0.0h, 0.0h);
                if (skinLike > 0.001h)
                {
                    half skinSheenAmt = fresnel4 * 0.14h * saturate(rawNdotL + 0.35h) * skinLike;
                    extra += lightCol * lerp(albedo, half3(1.0h, 0.94h, 0.88h), 0.55h) * skinSheenAmt;
                }

                if (clothMask > 0.001h)
                {
                    // Very soft woven sheen only at grazing angles (<= 0.05 of light colour, tinted by cloth colour).
                    half clothSheenAmt = fresnel4 * 0.05h * ndotl * clothMask;
                    half3 clothTint = lerp(albedo, half3(1.0h, 1.0h, 1.0h), 0.25h);
                    extra += lightCol * clothTint * clothSheenAmt;
                }

                if (clearCoatWeight > 0.01h)
                {
                    half coatNdotL = saturate(dot(coatNormalWS, lightDir));
                    half3 coatHalf = SafeNormalize(lightDir + viewDirWS);
                    half coatNdotH = saturate(dot(coatNormalWS, coatHalf));
                    half coatLdotH = saturate(dot(lightDir, coatHalf));

                    float cd = (float)coatNdotH * (float)coatNdotH * ((float)coatRough2 - 1.0) + 1.00001;
                    float clh2 = max(0.1, (float)coatLdotH * (float)coatLdotH);
                    float coatGgx = (float)coatRough2 / max(cd * cd * clh2 * ((float)coatRough * 4.0 + 2.0), 1e-5);

                    half omL = 1.0h - coatLdotH;
                    half omL2 = omL * omL;
                    half coatF = 0.05h + 0.95h * (omL2 * omL2 * omL);
                    half3 coatSpec = min(lightCol * (coatF * (half)min(coatGgx, 320.0) * coatNdotL * clearCoatWeight),
                                         half3(6.0h, 6.0h, 6.0h));
                    extra += coatSpec;
                }

                return lightCol * (diffuseColor * diffTerm) + directSpec + extra;
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                float photoId = input.surfUV.z;
                float photoSlice = (photoId > 0.5 && photoId < 63.5) ? CRSlot(photoId) : -1.0;

                output.positionCS      = posInputs.positionCS;
                output.positionWS      = posInputs.positionWS;
                output.normalWS        = half3(normInputs.normalWS);
                output.color           = input.color;
                output.extra           = half4(input.extra);
                output.normalOSFog     = half4(half3(input.normalOS), (half)ComputeFogFactor(posInputs.positionCS.z));
                output.surfUV          = input.surfUV;
                output.positionOSSlice = float4(input.positionOS.xyz, photoSlice);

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

                half vertSmoothness = saturate(input.color.a);
                half smoothness = vertSmoothness;
                half metallic   = saturate(input.extra.x);
                half paintMask  = saturate(input.extra.y);
                half vertAO     = saturate(input.extra.z);
                half glow       = saturate(input.extra.w);
                half fogFactor  = input.normalOSFog.w;

                half3 albedo = vertAlbedo * lerp(half3(1.0h, 1.0h, 1.0h), _PaintColor.rgb, paintMask);
                half3 normalWS = SafeNormalize(input.normalWS);
                half3 viewDirWS = half3(GetWorldSpaceNormalizeViewDir(input.positionWS));
                half ndotv = saturate(dot(normalWS, viewDirWS));
                half oneMinusNdotV = 1.0h - ndotv;
                half fresnel2 = oneMinusNdotV * oneMinusNdotV;
                half fresnel4 = fresnel2 * fresnel2;

            #if defined(_CR_LIGHT)
                UNITY_BRANCH if (_RealDetail > 0.5h)
                {
                    half photoId = (half)input.surfUV.z;
                    float photoSlice = input.positionOSSlice.w;
                    if (photoId > 254.5h)
                    {
                        half3 skinCol = SAMPLE_TEXTURE2D(_SkinTex, sampler_SkinTex, input.surfUV.xy).rgb;
                        albedo = skinCol * albedo;
                    }
                    else if (photoId > 0.5h && photoId < 63.5h && photoSlice >= -0.5)
                    {
                        half photoStr = saturate((half)input.surfUV.w);
                        if (photoStr > 0.001h)
                        {
                            float layerIdx = max(0.0, floor(photoSlice + 0.5));
                            half3 photoCol = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, input.surfUV.xy, layerIdx).rgb;
                            albedo = lerp(albedo, saturate(albedo * (photoCol * (1.0h / 0.36h))), photoStr);
                        }
                    }
                }

                Light mainLight = GetMainLight();
                half3 ambientSH = SampleSH(normalWS);

            #if defined(_CRAFTED_GLASS)
                half3 glassBase = albedo * _GlassTint.rgb;
                half3 skyTint = (_CRSkyHorizonColor.a > 0.5h) ? _CRSkyHorizonColor.rgb : half3(0.68h, 0.78h, 0.88h);
                half3 glassColor = glassBase * (ambientSH * 0.50h + mainLight.color * 0.30h)
                                 + skyTint * (0.28h + 0.45h * fresnel2)
                                 + albedo * (glow * _GlowStrength);
                glassColor = MixFog(glassColor, fogFactor);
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
                color = MixFog(color, fogFactor);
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

                UNITY_BRANCH if (_RealDetail > 0.5h)
                {
                #if defined(_CRAFTED_GLASS)
                    half3 ambientSH = SampleSH(normalWS);
                    half3 glassBase = albedo * _GlassTint.rgb;
                    half3 reflectWS = reflect(-viewDirWS, normalWS);

                    // Soft sky tint with heavily blurred probe (zero hard cloud shapes, zero white streaks).
                    half skyT = saturate(reflectWS.y * 1.4h + 0.15h);
                    half3 skyHoriz = (_CRSkyHorizonColor.a > 0.5h) ? _CRSkyHorizonColor.rgb : half3(0.76h, 0.82h, 0.86h);
                    half3 skyTop = (_CRSkyTopColor.a > 0.5h) ? _CRSkyTopColor.rgb : half3(0.42h, 0.64h, 0.88h);
                    half3 smoothSky = lerp(skyHoriz, skyTop, skyT);
                    half3 softProbe = GlossyEnvironmentReflection(reflectWS, 0.55h, 1.0h);
                    half3 glassSkyTint = lerp(smoothSky, softProbe, 0.45h);
                    half skyTintLuma = dot(glassSkyTint, half3(0.2126h, 0.7152h, 0.0722h));
                    glassSkyTint = lerp(half3(skyTintLuma, skyTintLuma, skyTintLuma), glassSkyTint, 0.55h) * 0.85h;

                    // Fresnel curve: alpha 0.08 facing viewer up to 0.30 at grazing angles so glass reads clearly while keeping driver visible.
                    half fresnel3 = fresnel2 * oneMinusNdotV;
                    half baseGlassAlpha = lerp(0.08h, 0.30h, fresnel3);

                    // Thin dust film near the lower windscreen edge (~0.12 at start dust, fading cleanly up).
                    float3 glassPosOS = input.positionOSSlice.xyz;
                    half glassDust = 0.0h;
                    if (_Dust > 0.005h)
                    {
                        half gd0, gd1;
                        EvalGrimeNoise(glassPosOS, gd0, gd1);
                        half gdNoise = lerp(0.75h, 1.15h, gd0 * 0.65h + gd1 * 0.35h);
                        half lowerEdge = saturate(smoothstep(0.98h, 0.72h, (half)glassPosOS.y) * 0.90h
                                                + smoothstep(0.92h, 0.58h, vertAO) * 0.45h);
                        half dustBase = lerp(0.11h, 0.24h, saturate((_Dust - 0.22h) / 0.78h)) * saturate(_Dust * 4.5h);
                        glassDust = saturate(dustBase * gdNoise * lowerEdge);
                    }

                    // One broad soft diagonal reflection band across the pane (at most ~0.10 extra, no white streaks).
                    half diagPhase = (half)glassPosOS.x * 0.95h + (half)glassPosOS.y * 0.65h + reflectWS.y * 0.45h;
                    half dBand = (diagPhase - 0.78h) * 3.8h;
                    half diagBand = exp(-dBand * dBand) * (1.0h - glassDust * 2.5h);
                    diagBand = saturate(diagBand);

                    half3 glassHeadLocal = CRHeadAndLocalLightsCrafted(input.positionWS, normalWS);
                    half3 glassBaseLit = glassBase * (ambientSH * 0.45h + mainLight.color * 0.22h + glassHeadLocal * 0.25h);
                    half3 glassColor = lerp(glassBaseLit, glassSkyTint, lerp(0.68h, 0.92h, fresnel3));
                    glassColor = lerp(glassColor, skyHoriz * 0.92h, diagBand * 0.35h);

                    if (glassDust > 0.001h)
                    {
                        half gNdotL = saturate(dot(normalWS, mainLight.direction));
                        half3 dustLit = (_DustColor.rgb * 0.72h) * (mainLight.color * (gNdotL * mainLight.distanceAttenuation * mainLight.shadowAttenuation) + ambientSH);
                        glassColor = lerp(glassColor, dustLit, saturate(glassDust * 4.0h));
                    }
                    glassColor += albedo * (glow * _GlowStrength);

                    half glassAlpha = saturate(baseGlassAlpha + diagBand * 0.09h + glassDust);
                    glassColor = MixFog(glassColor, fogFactor);
                    return half4(glassColor, glassAlpha);
                #else
                    // Deepen toy paint into real enamel on painted vertices only (leaves white discs, cream & unpainted untouched).
                    half3 realPaint = RealEnamelPaint(_PaintColor.rgb);
                    albedo = vertAlbedo * lerp(half3(1.0h, 1.0h, 1.0h), realPaint, paintMask);

                    float2 photoUV = input.surfUV.xy;
                    float3 dp1 = ddx(input.positionWS);
                    float3 dp2 = ddy(input.positionWS);
                    float2 duv1 = ddx(photoUV);
                    float2 duv2 = ddy(photoUV);

                    half photoId = (half)input.surfUV.z;
                    half photoStr = saturate((half)input.surfUV.w);
                    bool isOwnPhoto = (photoId > 254.5h);
                    bool isWater = (photoId > 199.5h && photoId < 200.5h); // puddles: RealHazardMeshes.WaterMirror
                    half skinLike = 0.0h;
                    half ownNormalSlope = 0.0h;

                    if (isOwnPhoto)
                    {
                        half3 ownCol = SAMPLE_TEXTURE2D(_SkinTex, sampler_SkinTex, photoUV).rgb;
                        half3 ownDet = SAMPLE_TEXTURE2D(_SkinNTex, sampler_SkinNTex, photoUV).rgb;
                        ownNormalSlope = length(ownDet.rg - half2(0.5h, 0.5h));

                        // Painted vertices (paintMask > 0.5) carry panel gaps, louvres, rivets & chips — not skin.
                        if (paintMask <= 0.5h)
                        {
                            // Fade skin wrap & sheen by how skin-like the linear picture colour is (before tint):
                            // suit red ~(0.52, 0.018, 0.014) -> ~0, skin ~(0.45, 0.25, 0.15) -> ~1.
                            half rbRatio = (ownCol.r - ownCol.b) / max(ownCol.r, 0.001h);
                            skinLike = smoothstep(0.02h, 0.10h, ownCol.r - ownCol.g)
                                     * smoothstep(0.02h, 0.06h, ownCol.b)
                                     * (1.0h - smoothstep(0.76h, 0.88h, rbRatio));
                        }

                        albedo = ownCol * albedo;
                        smoothness = ownDet.b;
                        normalWS = half3(ApplyDetailNormalCotangent(
                            float3(normalWS), dp1, dp2, duv1, duv2, float2(ownDet.rg) * 2.0 - 1.0, 1.0));
                    }
                    else if (photoId > 0.5h && photoId < 63.5h && photoStr > 0.001h && input.positionOSSlice.w >= -0.5)
                    {
                        float layerIdx = max(0.0, floor(input.positionOSSlice.w + 0.5));
                        half3 photoCol = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, photoUV, layerIdx).rgb;
                        half3 photoDet = SAMPLE_TEXTURE2D_ARRAY(_CRRealDetail, sampler_CRRealDetail, photoUV, layerIdx).rgb;

                        albedo = lerp(albedo, saturate(albedo * (photoCol * (1.0h / 0.36h))), photoStr);
                        smoothness = lerp(smoothness, photoDet.b, 0.6h * photoStr);
                        normalWS = half3(ApplyDetailNormalCotangent(
                            float3(normalWS), dp1, dp2, duv1, duv2, float2(photoDet.rg) * 2.0 - 1.0, (float)photoStr));
                    }

                    half3 normalOS = SafeNormalize(input.normalOSFog.xyz);
                    float3 posOS = input.positionOSSlice.xyz;
                    float camDist = length(_WorldSpaceCameraPos.xyz - input.positionWS);

                    // Classify car paint (including v2 photo id 255 painted panels; fades smoothly below 0.5 smoothness in gaps),
                    // tyres (v1 dark-vertex & v2 own-photo tyres, excluding warm brown hair/leather and glossy dials),
                    // and matte cloth (isOwnPhoto, not skin/tyre, smoothness < 0.34 fading smoothly to normal by 0.42).
                    half vertLuma = dot(vertAlbedo, half3(0.2126h, 0.7152h, 0.0722h));
                    half albedoLuma = dot(albedo, half3(0.2126h, 0.7152h, 0.0722h));
                    half albedoMax = max(albedo.r, max(albedo.g, albedo.b));
                    half albedoMin = min(albedo.r, min(albedo.g, albedo.b));
                    half isNeutralDark = step(albedoLuma, 0.085h) * step(albedoMax - albedoMin, albedoMax * 0.35h + 0.004h);
                    half isTyre = isNeutralDark * step(smoothness, 0.40h) * step(paintMask, 0.5h) * step(metallic, 0.3h);

                    half clothMask = (isOwnPhoto ? 1.0h : 0.0h)
                                   * (1.0h - skinLike)
                                   * (1.0h - isTyre)
                                   * (1.0h - smoothstep(0.34h, 0.42h, smoothness));
                    half effPaintMask = paintMask * (1.0h - clothMask);

                    half coatSmoothMask = isOwnPhoto
                        ? smoothstep(0.35h, 0.52h, smoothness)
                        : step(0.6h, smoothness);
                    half carPaintMask = step(0.5h, effPaintMask) * coatSmoothMask * (1.0h - skinLike);

                    // Shared grime octaves (6/m and 23/m) computed at most once per fragment for dust, mud and chip clusters.
                    half nGrime6 = 0.5h;
                    half nGrime23 = 0.5h;
                    if (_Dust > 0.005h || (_Mud > 0.005h && posOS.y < 0.80) || (camDist < 6.0 && _Wear > 0.005h && effPaintMask > 0.5h && normalOS.z > 0.25h))
                    {
                        EvalGrimeNoise(posOS, nGrime6, nGrime23);
                    }

                    // ---- Wear: 2..8 mm stone chips clustered on low front-facing nose/wing edges (170/m, fade out by 6 m) ----
                    half wearMask = 0.0h;
                    UNITY_BRANCH if (camDist < 6.0 && _Wear > 0.005h && effPaintMask > 0.5h && normalOS.z > 0.25h && posOS.y < 0.82)
                    {
                        half frontFace = smoothstep(0.25h, 0.55h, normalOS.z) * (1.0h - smoothstep(0.50h, 0.82h, normalOS.y));
                        half lowWear = 1.0h - smoothstep(0.45h, 0.82h, (half)posOS.y);
                        half clusterMask = smoothstep(0.35h, 0.72h, nGrime6);
                        half wearZone = frontFace * lowWear * clusterMask * smoothstep(0.65h, 0.92h, vertAO);

                        if (wearZone > 0.02h)
                        {
                            float3 cp = posOS * 170.0;
                            float3 cell = floor(cp);
                            float3 local = frac(cp);

                            float h0 = Hash31(cell);
                            // Calibrated to ~15 visible chips per wing at start wear (0.25), heavier road rash toward 1.0.
                            float chipProb = lerp(0.036, 0.18, saturate(((float)_Wear - 0.25) / 0.75)) * saturate((float)_Wear * 4.0) * (float)wearZone;

                            if (h0 > 1.0 - chipProb)
                            {
                                float h1 = Hash31(cell + float3(17.3, 31.7, 11.9));
                                float h2 = Hash31(cell + float3(43.1, 7.3, 29.5));
                                float h3 = Hash31(cell + float3(9.7, 53.1, 19.3));
                                float hRad = frac(h1 * 7.13 + h2 * 3.71);
                                float rad = lerp(0.22, 0.45, hRad);
                                float3 center = rad + float3(h1, h2, h3) * (1.0 - 2.0 * rad);
                                float dist = length(local - center);

                                half wearDistFade = (half)(1.0 - smoothstep(3.8, 6.0, camDist));
                                half primerMask = (half)(1.0 - smoothstep(rad * 0.60, rad, dist)) * wearDistFade;
                                half hasMetal = step(1.0 - chipProb * 0.22, h0);
                                half metalMask = (half)(1.0 - smoothstep(rad * 0.22, rad * 0.48, dist)) * hasMetal * wearDistFade;
                                wearMask = primerMask;

                                // Dark red-brown primer (linear 0.09, 0.035, 0.03) with tiny bare steel core on a few chips.
                                albedo     = lerp(albedo, half3(0.09h, 0.035h, 0.03h), primerMask);
                                smoothness = lerp(smoothness, 0.20h, primerMask);
                                metallic   = lerp(metallic, 0.0h, primerMask);

                                albedo     = lerp(albedo, half3(0.45h, 0.44h, 0.42h), metalMask);
                                smoothness = lerp(smoothness, 0.65h, metalMask);
                                metallic   = lerp(metallic, 0.90h, metalMask);
                            }
                        }
                    }

                    // ---- Tyres vs body dust ----
                    half dustMask = 0.0h;
                    if (isTyre > 0.5h)
                    {
                        // Real dark charcoal-grey rubber (never crushed black): faint grey-tan film on raised
                        // sidewall rings/letters, dusty tread edges (~35%), dark grey tread center; full tan above dust 0.8.
                        half absNx = abs(normalOS.x);
                        half treadCenter = 1.0h - smoothstep(0.20h, 0.50h, absNx);
                        half treadEdge = smoothstep(0.22h, 0.52h, absNx) * (1.0h - smoothstep(0.60h, 0.88h, absNx));
                        half sideWall = smoothstep(0.68h, 0.92h, absNx);

                        half rubberTone = isOwnPhoto ? clamp(albedoLuma / 0.035h, 0.68h, 1.75h) : 1.0h;
                        half3 warmRubber = lerp(half3(0.082h, 0.079h, 0.075h), half3(0.066h, 0.064h, 0.061h), treadCenter) * rubberTone;
                        albedo = warmRubber;
                        smoothness = lerp(0.18h, 0.38h, treadCenter);

                        if (_Dust > 0.005h)
                        {
                            half sideRelief = 0.0h;
                            if (isOwnPhoto)
                            {
                                // Use the tyre texture's real raised rings & lettering normal relief (and bright letters).
                                sideRelief = saturate(smoothstep(0.025h, 0.14h, ownNormalSlope)
                                                    + smoothstep(0.042h, 0.075h, albedoLuma) * 0.55h);
                            }
                            else
                            {
                                float wheelR = length(posOS.yz);
                                float wheelAng = (abs(posOS.y) + abs(posOS.z) > 1e-4) ? atan2(posOS.y, posOS.z) : 0.0;
                                half ringBand = smoothstep(0.76h, 0.95h, (half)abs(sin(wheelR * 68.0)));
                                half letterBand = smoothstep(0.60h, 0.90h, (half)sin(wheelR * 28.0 + 0.8))
                                                * smoothstep(0.30h, 0.75h, (half)(sin(wheelAng * 24.0) * 0.5 + 0.5))
                                                * smoothstep(0.35h, 0.80h, (half)(sin(wheelAng * 4.0) * 0.5 + 0.5));
                                sideRelief = saturate(max(ringBand * 0.70h, letterBand * 0.80h)
                                                    + smoothstep(0.022h, 0.052h, vertLuma) * 0.65h
                                                    + smoothstep(0.08h, 0.45h, 1.0h - vertAO) * 0.55h);
                            }

                            half dustNoise = lerp(0.80h, 1.15h, nGrime6 * 0.65h + nGrime23 * 0.35h);
                            half sideDust = sideWall * sideRelief * saturate(_Dust * 2.0h + 0.25h) * saturate(_Dust * 6.0h) * 0.30h;
                            half edgeDust = treadEdge * lerp(0.34h, 0.48h, _Dust) * smoothstep(0.02h, 0.15h, _Dust);
                            half fullTan = smoothstep(0.78h, 0.98h, _Dust);

                            half lightFilm = saturate((sideDust + edgeDust) * dustNoise);
                            half3 greyTan = half3(0.24h, 0.215h, 0.185h);
                            albedo = lerp(albedo, greyTan, lightFilm);
                            smoothness = lerp(smoothness, 0.12h, lightFilm);

                            if (fullTan > 0.005h)
                            {
                                half tanCover = saturate(fullTan * 0.82h * dustNoise);
                                albedo = lerp(albedo, _DustColor.rgb * 0.68h, tanCover);
                                smoothness = lerp(smoothness, 0.10h, tanCover);
                            }
                            dustMask = max(lightFilm, fullTan * 0.82h);
                        }
                    }
                    else if (_Dust > 0.005h)
                    {
                        // Smooth wide gradients (all smoothsteps >= 0.35 width); invisible on wing/hood tops at start (0.22).
                        half dustNoise = lerp(0.72h, 1.18h, nGrime6 * 0.65h + nGrime23 * 0.35h);
                        half dustAboveStart = smoothstep(0.24h, 1.0h, _Dust);
                        half flatTop = smoothstep(0.30h, 0.90h, normalOS.y);
                        half lowTop = lerp(0.42h, 1.15h, dustAboveStart);
                        half lowBand = 1.0h - smoothstep(0.05h, lowTop, (half)posOS.y);
                        half wheelKickY = 1.0h - smoothstep(0.18h, 0.60h, (half)posOS.y);
                        half behindWheels = saturate(smoothstep(0.35h, 0.80h, abs((half)posOS.x)) * smoothstep(1.35h, 0.65h, (half)posOS.z)
                                                   + smoothstep(-0.85h, -1.45h, (half)posOS.z));
                        half seamZone = smoothstep(0.10h, 0.70h, 1.0h - vertAO) * 0.75h;
                        half localZone = saturate(lowBand * 0.85h + wheelKickY * behindWheels * (1.0h - flatTop * 0.85h) * 0.55h + seamZone) * _Dust;

                        half topCover = flatTop * dustAboveStart * 0.62h;
                        half heavyBody = dustAboveStart * 0.42h;

                        half combinedZone = 1.0h - (1.0h - saturate(localZone)) * (1.0h - saturate(topCover + heavyBody * (1.0h - flatTop * 0.5h)));
                        dustMask = saturate(combinedZone * dustNoise) * (1.0h - skinLike * 0.85h);

                        // Attenuate underlying paint faster than adding tan silt so red transitions to warm earthy tan, never pink.
                        half paintKeep = (1.0h - dustMask) * (1.0h - dustMask * 0.45h);
                        half3 dustCol = _DustColor.rgb * 0.72h;
                        albedo     = albedo * paintKeep + dustCol * dustMask;
                        smoothness = lerp(smoothness, 0.12h, dustMask);
                        metallic   = lerp(metallic, 0.0h, dustMask);
                    }

                    // ---- Mud: splash streaks behind wheels and along sills (y < 0.75, reusing shared noise) ----
                    half mudMask = 0.0h;
                    if (_Mud > 0.005h && posOS.y < 0.80)
                    {
                        half mudH = saturate((half)((0.75 - posOS.y) * 2.8571429));
                        half streakWave = (half)(0.5 + 0.5 * sin(posOS.z * 14.0 - posOS.y * 4.5 + (float)nGrime6 * 5.2)
                                                           * cos(posOS.x * 16.0 + (float)nGrime6 * 3.8));
                        half mudStreak = nGrime6 * 0.40h + streakWave * 0.35h + nGrime23 * 0.25h;

                        half sillOrRear = saturate(smoothstep(0.38h, 0.78h, abs((half)posOS.x))
                                                 + smoothstep(-0.85h, -1.35h, (half)posOS.z)
                                                 + isTyre * 0.8h);
                        half mudZone = mudH * lerp(0.35h, 1.0h, sillOrRear);
                        mudMask = smoothstep(0.42h - _Mud * 0.28h, 0.82h - _Mud * 0.28h, mudStreak) * mudZone * saturate(_Mud * 1.35h);

                        half3 mudCol = _DustColor.rgb * 0.36h;
                        half mudSmooth = lerp(0.08h, 0.35h, saturate(_Wet));
                        albedo     = lerp(albedo, mudCol, mudMask);
                        smoothness = lerp(smoothness, mudSmooth, mudMask);
                        metallic   = lerp(metallic, 0.0h, mudMask);
                    }

                    // Preserve dry smoothness so suit/leather/rubber/skin never get sky mirror even if wet.
                    half drySmoothness = smoothness;

                    // ---- Wet: darkened albedo, slickness up to 0.9, 60/m cell drops on upward faces ----
                    if (_Wet > 0.005h)
                    {
                        half wet = saturate(_Wet);
                        albedo *= lerp(1.0h, 0.7h, wet);
                        smoothness = lerp(smoothness, max(smoothness, 0.9h), wet);

                        half upWet = smoothstep(0.45h, 0.75h, normalOS.y);
                        float dropFade = 1.0 - smoothstep(4.0, 14.0, camDist);
                        if (upWet > 0.01h && dropFade > 0.01h)
                        {
                            float2 gp = posOS.xz * 60.0;
                            float2 cell = floor(gp);
                            float2 local = frac(gp);
                            float2 rnd = Hash22(cell);
                            float2 center = 0.22 + rnd * 0.56;
                            float2 delta = local - center;
                            float dist = length(delta);
                            float rad = lerp(0.08, 0.20, Hash21(cell + float2(7.3, 19.1)));
                            float dropAlive = step(1.0 - (float)wet * 0.85, Hash21(cell + float2(31.7, 13.3)));
                            float inside = (1.0 - smoothstep(rad * 0.55, rad, dist)) * dropAlive;
                            if (inside > 0.001)
                            {
                                float3 dropAxisWS = SafeNormalize(mul((float3x3)GetObjectToWorldMatrix(), float3(delta.x, 0.0, delta.y)));
                                float slopeMag = (dist / max(rad, 0.01)) * inside * (float)upWet * dropFade * 0.38;
                                normalWS = SafeNormalize(normalWS + half3(dropAxisWS) * (half)slopeMag);
                                smoothness = lerp(smoothness, 0.96h, (half)(inside * (float)upWet * dropFade));
                            }
                        }
                    }

                    // Recompute view/Fresnel terms after normal detail & droplets.
                    ndotv = saturate(dot(normalWS, viewDirWS));
                    oneMinusNdotV = 1.0h - ndotv;
                    fresnel2 = oneMinusNdotV * oneMinusNdotV;
                    fresnel4 = fresnel2 * fresnel2;
                    half fresnel5 = fresnel4 * oneMinusNdotV;

                    // ---- Car paint: soft Fresnel clear coat (0.04 + 0.96*(1-NdotV)^5 capped 0.55, LOD 3.5) ----
                    half clearCoatWeight = carPaintMask
                                         * (1.0h - clothMask)
                                         * saturate(1.0h - dustMask * 1.35h)
                                         * saturate(1.0h - mudMask * 1.35h)
                                         * saturate(1.0h - wearMask);
                    // Detail normal (panel gaps, louvres, rivets) is already in normalWS, so it bends coatNormalWS too.
                    half3 coatNormalWS = normalWS;
                    half coatFresnel = 0.0h;
                    half coatRough = 0.025h;
                    half coatRough2 = 0.000625h;
                    half coatEnvRough = 0.14h;

                    if (clearCoatWeight > 0.01h)
                    {
                        float peelFade = 1.0 - smoothstep(6.0, 22.0, camDist);
                        if (peelFade > 0.01)
                        {
                            float3 peelPos = posOS * 95.0;
                            float p0 = ValueNoise3D(peelPos) - 0.5;
                            float p1 = ValueNoise3D(peelPos + float3(1.7, 2.3, 3.1)) - 0.5;
                            half3 peelVec = half3((half)p0, (half)p1, (half)((p0 - p1) * 0.5));
                            coatNormalWS = SafeNormalize(normalWS + peelVec * (half)(0.008 * peelFade * (float)clearCoatWeight));
                        }

                        half coatNdotV = saturate(dot(coatNormalWS, viewDirWS));
                        half coatOmv = 1.0h - coatNdotV;
                        half coatOmv2 = coatOmv * coatOmv;
                        coatFresnel = min(0.04h + 0.96h * (coatOmv2 * coatOmv2 * coatOmv), 0.55h);

                        half coatPerceptual = 0.075h;
                        half coatRoughRaw = max(coatPerceptual * coatPerceptual, 0.012h);
                        coatRough2 = saturate(coatRoughRaw * coatRoughRaw + min(normalVariance, 0.008h));
                        coatRough = sqrt(coatRough2);
                        coatEnvRough = max(0.14h, sqrt(coatRough) * 0.55h);
                    }

                    half3 ambientSH = SampleSH(normalWS);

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

                    half isChrome = smoothstep(0.88h, 0.94h, metallic);

                    half perceptualRoughness = lerp(1.0h - smoothness, 0.35h, clearCoatWeight);
                    half roughness = max(perceptualRoughness * perceptualRoughness, 0.04h);
                    half roughness2 = saturate(roughness * roughness + min(normalVariance, 0.12h));
                    roughness = sqrt(roughness2);
                    half envRoughness = max(perceptualRoughness, sqrt(roughness));
                    envRoughness = lerp(envRoughness, min(envRoughness, 0.09h), isChrome);

                    half3 f0 = lerp(half3(0.04h, 0.04h, 0.04h), albedo, metallic);
                    f0 = lerp(f0, half3(0.86h, 0.86h, 0.86h), isChrome);
                    // Clear coat reduces the paint below it by coatFresnel only.
                    half coatDiffAtten = 1.0h - coatFresnel * clearCoatWeight;
                    half3 diffuseColor = albedo * ((1.0h - metallic) * coatDiffAtten);

                    half mainAtten = mainLight.distanceAttenuation * mainLight.shadowAttenuation * directOcc;
                    half3 directLighting = EvalRealCraftedLight(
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
                        skinLike,
                        clothMask,
                        fresnel4,
                        clearCoatWeight,
                        coatNormalWS,
                        coatRough,
                        coatRough2);

                #if defined(_ADDITIONAL_LIGHTS)
                    {
                        InputData inputData = (InputData)0;
                        inputData.positionWS = input.positionWS;
                        inputData.normalizedScreenSpaceUV = screenUV;
                        uint pixelLightCount = GetAdditionalLightsCount();
                        LIGHT_LOOP_BEGIN(pixelLightCount)
                            Light addLight = GetAdditionalLight(lightIndex, input.positionWS);
                            half addAtten = addLight.distanceAttenuation * addLight.shadowAttenuation * directOcc;
                            directLighting += EvalRealCraftedLight(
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
                                skinLike,
                                clothMask,
                                fresnel4,
                                clearCoatWeight,
                                coatNormalWS,
                                coatRough,
                                coatRough2);
                        LIGHT_LOOP_END
                    }
                #endif

                    // Neutralize overly cold blue ambient chroma on enamel paint so shaded red stays deep pure red (#5e0c10), never wine purple.
                    half3 realHeadLocal = CRHeadAndLocalLightsCrafted(input.positionWS, normalWS);
                    directLighting += (diffuseColor + albedo * (metallic * 0.35h)) * (realHeadLocal * directOcc);

                    // Film-crew reflector fill (real detail path only): lift sky fill + sunlit world ground bounce
                    // so the shadow side of vehicles, wheel arches, tyres and drivers reads ~35-45% of the sunny side.
                    half sunFacing = saturate(dot(normalWS, mainLight.direction)) * mainLight.shadowAttenuation;
                    half shadeMask = 1.0h - saturate(sunFacing * 1.35h);
                    half sunStrength = dot(mainLight.color, half3(0.2126h, 0.7152h, 0.0722h));
                    half dayGate = saturate(sunStrength * 0.48h);

                    // Prevent wheel arches and tyre recesses from crushing to pure black while keeping contact depth.
                    half archOcc = lerp(indirectOcc, max(indirectOcc, lerp(0.38h, 0.52h, isTyre)), 0.55h);

                    half ambientLuma = dot(ambientSH, half3(0.2126h, 0.7152h, 0.0722h));
                    half3 diffAmbient = lerp(ambientSH, half3(ambientLuma, ambientLuma, ambientLuma), carPaintMask * 0.65h);

                    half skyHem = saturate(normalWS.y * 0.50h + 0.55h);
                    half3 skyColRaw = (_CRSkyHorizonColor.a > 0.5h && _CRSkyTopColor.a > 0.5h)
                        ? lerp(_CRSkyHorizonColor.rgb, _CRSkyTopColor.rgb, 0.35h)
                        : ambientSH;
                    half skyColLuma = dot(skyColRaw, half3(0.2126h, 0.7152h, 0.0722h));
                    half3 skyFillCol = lerp(skyColRaw, half3(skyColLuma, skyColLuma, skyColLuma), carPaintMask * 0.65h);

                    half groundHem = saturate(0.66h - normalWS.y * 0.58h);
                    half3 worldGround = (_CRGroundColor.a > 0.5h)
                        ? clamp(_CRGroundColor.rgb, half3(0.08h, 0.08h, 0.08h), half3(0.55h, 0.52h, 0.48h))
                        : half3(0.32h, 0.29h, 0.24h);
                    half groundLuma = dot(worldGround, half3(0.2126h, 0.7152h, 0.0722h));
                    half3 groundCol = lerp(worldGround, half3(groundLuma, groundLuma, groundLuma), carPaintMask * 0.55h);

                    half shadeGain = lerp(0.38h, 1.0h, shadeMask);
                    half3 reflectorSky = skyFillCol * ((0.22h + 0.20h * skyHem) * (0.28h + 0.72h * dayGate) * shadeGain);
                    half3 reflectorGround = groundCol * mainLight.color * (0.46h * groundHem * shadeGain);

                    half3 indirectDiffuse = diffuseColor * (diffAmbient * lerp(1.08h, 1.42h, shadeMask) + reflectorSky + reflectorGround) * archOcc;

                    // Extra face & suit readability when turned away from the sun (front views); lit side unchanged.
                    if (isOwnPhoto && paintMask <= 0.5h && isTyre < 0.5h)
                    {
                        half suitMask = 1.0h - skinLike;
                        half shadeBoost = lerp(1.0h, 1.15h, suitMask * shadeMask)
                                        * lerp(1.0h, 1.28h, skinLike * shadeMask);
                        half skinShadowOcc = lerp(archOcc, max(archOcc, 0.74h), skinLike * shadeMask * 0.60h);
                        indirectDiffuse = diffuseColor
                            * (ambientSH * lerp(1.10h, 1.45h, shadeMask) + reflectorSky + reflectorGround)
                            * (skinShadowOcc * shadeBoost);

                        if (skinLike > 0.001h)
                        {
                            half downBounce = saturate(0.68h - normalWS.y * 0.55h);
                            half3 warmFaceBounce = lerp(groundCol, half3(0.46h, 0.36h, 0.27h), 0.55h) * mainLight.color;
                            indirectDiffuse += diffuseColor * warmFaceBounce * (downBounce * 0.26h * shadeMask * skinLike * skinShadowOcc);
                            indirectDiffuse += albedo * skyFillCol * (fresnel4 * 0.12h * skinShadowOcc * skinLike);
                        }
                    }

                    // Weak sky rim light separates shaded vehicle flanks, tyres and rider silhouettes from the road.
                    half skyRimMask = fresnel4 * saturate(normalWS.y * 0.45h + 0.65h) * lerp(1.0h, 0.65h, isTyre);
                    half skyRimStr = lerp(0.06h, 0.15h, shadeMask) * (0.30h + 0.70h * dayGate);
                    half3 skyRimTint = lerp(half3(0.42h, 0.42h, 0.42h), albedo + half3(0.24h, 0.24h, 0.24h), 0.50h);
                    half3 skyRim = skyColRaw * skyRimTint * (skyRimMask * skyRimStr * archOcc);

                    half3 indirectSpec = half3(0.0h, 0.0h, 0.0h);

                    // Base-coat indirect specular: chrome/metal uses LOD 1.5; glossy non-metal shells (helmet) use soft paint mirror at half strength;
                    // suit, leather, rubber and skin have no sky mirror at all.
                    half baseSpecMask = 1.0h - clearCoatWeight;
                    bool isClothOrLeather = (photoId > 10.5h && photoId < 12.5h);
                    half glossDielectricMask = smoothstep(0.56h, 0.68h, drySmoothness)
                                             * (1.0h - skinLike)
                                             * (1.0h - clothMask)
                                             * (1.0h - isTyre)
                                             * (isClothOrLeather ? 0.0h : 1.0h)
                                             * (1.0h - saturate(metallic * 3.0h));

                    if (isWater)
                    {
                        // Still water: the sky in full from the side, the mud below when looking straight down.
                        half3 poolDir = reflect(-viewDirWS, normalWS);
                        poolDir.y = abs(poolDir.y);
                        half poolFlat = 1.0h - saturate(dot(normalWS, viewDirWS));
                        half poolFresnel = 0.05h + 0.90h * poolFlat * poolFlat * poolFlat * (0.35h + 0.65h * poolFlat);
                        directLighting *= 1.0h - poolFresnel;
                        indirectDiffuse *= 1.0h - poolFresnel;
                        half3 poolEnv = SampleRealEnv(poolDir, 0.06h, lerp(1.0h, indirectOcc, 0.5h), 1.0h);
                        // At night the sky is nearly black: the lit windows and signs around are what a puddle shows.
                        if (_CRHeadPos.w > 0.01)
                            poolEnv = max(poolEnv, GlossyEnvironmentReflection(poolDir, 0.10h, 1.0h) * (half)saturate(_CRHeadPos.w));
                        indirectSpec += min(poolEnv * poolFresnel, half3(4.0h, 4.0h, 4.0h));
                    }
                    else if (baseSpecMask > 0.01h && metallic > 0.05h)
                    {
                        half3 reflectWS = reflect(-viewDirWS, normalWS);
                        half3 envSample = SampleRealEnv(reflectWS, envRoughness, indirectOcc, 1.5h);

                        // Chrome: neutral sky mirror on top, darker warm-brown street mirror on bottom, never flat white.
                        if (isChrome > 0.01h)
                        {
                            half chromeLower = smoothstep(0.06h, -0.18h, reflectWS.y);
                            half3 chromeTint = lerp(half3(0.82h, 0.82h, 0.82h), half3(0.55h, 0.42h, 0.30h), chromeLower);
                            envSample *= lerp(half3(1.0h, 1.0h, 1.0h), chromeTint, isChrome);
                        }

                        half aaSmoothness = 1.0h - envRoughness;
                        half3 envFresnel = lerp(f0, max(half3(aaSmoothness, aaSmoothness, aaSmoothness), f0), fresnel5);
                        half metalGate = saturate(metallic * 3.0h);
                        indirectSpec += min(envFresnel * (envSample * (baseSpecMask * metalGate)), half3(4.0h, 4.0h, 4.0h));
                    }
                    else if (baseSpecMask > 0.01h && glossDielectricMask > 0.01h)
                    {
                        // Helmet / glossy painted shells: same blurred LOD 3.5 half-sat mirror as paint, half as strong.
                        half3 reflectWS = reflect(-viewDirWS, normalWS);
                        half3 glossEnv = SampleRealEnv(reflectWS, max(envRoughness, 0.14h), indirectOcc, 3.5h);
                        half glossLuma = dot(glossEnv, half3(0.2126h, 0.7152h, 0.0722h));
                        glossEnv = lerp(half3(glossLuma, glossLuma, glossLuma), glossEnv, 0.5h) * 0.75h;
                        half glossFresnel = min(0.04h + 0.96h * fresnel5, 0.55h);
                        indirectSpec += min(glossEnv * (glossFresnel * 0.5h * glossDielectricMask * baseSpecMask), half3(4.0h, 4.0h, 4.0h));
                    }

                    // Soft blurred clear-coat mirror (LOD 3.5, half saturation, 0.75 brightness, Fresnel 0.04..0.55).
                    if (clearCoatWeight > 0.01h)
                    {
                        half3 coatReflectWS = reflect(-viewDirWS, coatNormalWS);
                        half3 coatEnv = SampleRealEnv(coatReflectWS, coatEnvRough, indirectOcc, 3.5h);
                        half coatLuma = dot(coatEnv, half3(0.2126h, 0.7152h, 0.0722h));
                        coatEnv = lerp(half3(coatLuma, coatLuma, coatLuma), coatEnv, 0.5h) * 0.75h;
                        indirectSpec += min(coatEnv * (coatFresnel * clearCoatWeight), half3(4.0h, 4.0h, 4.0h));
                    }

                    half3 emission = albedo * (glow * _GlowStrength);
                    half3 color = directLighting + indirectDiffuse + indirectSpec + skyRim + emission;
                    color = MixFog(color, fogFactor);
                    return half4(color, 1.0h);
                #endif
                }
                else
                {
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
                    glassColor = MixFog(glassColor, fogFactor);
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

                    half3 stdHeadLocal = CRHeadAndLocalLightsCrafted(input.positionWS, normalWS);
                    directLighting += (diffuseColor + albedo * (metallic * 0.35h)) * (stdHeadLocal * directOcc);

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
                    color = MixFog(color, fogFactor);
                    return half4(color, 1.0h);
                #endif
                }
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
