Shader "CartoonRacer/TrackSurface"
{
    Properties
    {
        _BaseColor      ("Base Color", Color) = (0.36, 0.37, 0.40, 1)
        _SecondaryColor ("Secondary / Edge Color", Color) = (0.45, 0.44, 0.38, 1)
        _AccentColor    ("Accent / Flower / Glint Color", Color) = (0.98, 0.88, 0.38, 1)
        _SurfaceKind    ("Surface Kind (0=Asph 1=City 2=Dirt 3=Sand 4=Snow 5=Ice 6=Grass 7=Cloud 8=Rock 9=Paint)", Float) = 0
        _HasRoadUV      ("Has Road Cross-UV", Range(0.0, 1.0)) = 1.0
        _UseVertexColor ("Use Vertex Color", Range(0.0, 1.0)) = 0.0
        _Smoothness     ("Base Smoothness", Range(0.0, 1.0)) = 0.24
        _Metallic       ("Base Metallic", Range(0.0, 1.0)) = 0.0
        _DetailScale    ("Detail Scale", Float) = 1.0
        _DetailStrength ("Detail Strength", Range(0.0, 1.5)) = 1.0
        _WearStrength   ("Wear / Track Line Strength", Range(0.0, 1.5)) = 1.0
        _WetResponse    ("Wetness Response", Range(0.0, 1.0)) = 1.0
        _SnowResponse   ("Snow Cover Response", Range(0.0, 1.0)) = 1.0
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
            half4 _BaseColor;
            half4 _SecondaryColor;
            half4 _AccentColor;
            float _SurfaceKind;
            float _HasRoadUV;
            half  _UseVertexColor;
            half  _Smoothness;
            half  _Metallic;
            float _DetailScale;
            half  _DetailStrength;
            half  _WearStrength;
            half  _WetResponse;
            half  _SnowResponse;
        CBUFFER_END

        // Weather & sky globals pushed by Weather.cs and WorldLook.cs (outside UnityPerMaterial for SRP Batcher).
        float _CRWet;
        float _CRPuddle;
        float _CRRain;
        float _CRSnowCover;
        half4 _CRSkyTopColor;
        half4 _CRSkyHorizonColor;
        ENDHLSL

        // =====================================================================
        //  FORWARD LIT — procedural texture-free road & ground surfaces
        //  Base tier uses at most 3 ValueNoise2D lookups per fragment.
        //  Keyword _CR_RICH adds extra crack, grain, ripple and depth octaves.
        // =====================================================================
        Pass
        {
            Name "ForwardLit"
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
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                half3  normalWS    : TEXCOORD1;
                float2 uv          : TEXCOORD2;
                half4  color       : TEXCOORD3;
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

            // Concentric expanding raindrop ripple slope on a single tiled grid cell (no ValueNoise lookup).
            float2 RainRippleCell(float2 wp, float timeScale, float cellScale, float seedOffset)
            {
                float2 gp = wp * cellScale + float2(seedOffset, seedOffset * 1.37);
                float2 cell = floor(gp);
                float2 local = frac(gp) - 0.5;

                float2 rnd = Hash22(cell);
                float2 center = (rnd - 0.5) * 0.44;
                float phase = frac(_Time.y * timeScale + rnd.x * 3.17 + rnd.y * 1.93);

                float2 dVec = local - center;
                float dist = length(dVec);
                float ringRadius = phase * 0.46;
                float ringDelta = dist - ringRadius;

                // Narrow expanding ring that fades smoothly at birth and death.
                float envelope = exp(-ringDelta * ringDelta * 140.0) * smoothstep(0.0, 0.10, phase) * (1.0 - phase);
                float wave = cos(ringDelta * 48.0) * envelope;
                float2 dir = dVec / max(dist, 0.001);
                return dir * wave;
            }

            // Tiny pinpoint crystalline micro-glint (<= 4 cm) on a world-space jittered grid (zero ValueNoise lookups).
            float MicroSparkle(float2 posWS, float2 viewXZ, float cellScale, float threshold, float seedOffset)
            {
                float2 g = posWS * cellScale + float2(seedOffset, seedOffset * 1.37);
                float2 cell = floor(g);
                float2 local = frac(g);
                float2 rnd = Hash22(cell + float2(17.1, 43.9));
                float2 center = 0.25 + rnd * 0.50;
                float dist = length(local - center);
                float dotMask = 1.0 - smoothstep(0.04, 0.12, dist);
                float anglePhase = sin(rnd.x * 29.3 + rnd.y * 17.7 + dot(viewXZ, float2(7.3, -6.1)) * (0.6 + rnd.x));
                float glint = smoothstep(threshold, 0.995, anglePhase * 0.5 + 0.5);
                return dotMask * glint;
            }

            half3 EvalTrackLight(
                half3 lightDir,
                half3 lightCol,
                half3 normalWS,
                half3 viewDirWS,
                half3 diffuseColor,
                half3 f0,
                half  roughness,
                half  roughness2,
                half  wrapAmt)
            {
                half rawNdotL = dot(normalWS, lightDir);
                half ndotl = saturate(rawNdotL);
                half wrapDiff = saturate((rawNdotL + wrapAmt) / (1.0h + wrapAmt));
                half diffTerm = lerp(ndotl, wrapDiff, 0.48h);

                half3 halfDir = SafeNormalize(lightDir + viewDirWS);
                half ndoth = saturate(dot(normalWS, halfDir));
                half ldoth = saturate(dot(lightDir, halfDir));

                half d = ndoth * ndoth * (roughness2 - 1.0h) + 1.00001h;
                half ldoth2 = max(0.1h, ldoth * ldoth);
                half ggxSpec = roughness2 / (d * d * ldoth2 * (roughness * 4.0h + 2.0h));
                ggxSpec = min(ggxSpec, 18.0h);

                return lightCol * (diffuseColor * diffTerm + f0 * (ggxSpec * ndotl));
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
                output.uv         = input.uv;
                output.color      = input.color;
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

                half3 vertCol = half3(1.0h, 1.0h, 1.0h);
                half3 vcRaw = half3(1.0h, 1.0h, 1.0h);
                if (_UseVertexColor > 0.5h)
                {
                    vcRaw = saturate(input.color.rgb);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    vertCol = vcRaw * (vcRaw * (vcRaw * 0.305306011h + 0.682171111h) + 0.0125222878h);
                #else
                    vertCol = vcRaw;
                #endif
                }

                half3 baseAlbedo = _BaseColor.rgb * vertCol;
                half3 secAlbedo  = _SecondaryColor.rgb * vertCol;
                half3 accAlbedo  = _AccentColor.rgb;

                half3 baseNormalWS = SafeNormalize(input.normalWS);

            #if defined(_CR_LIGHT)
                // Texture-free Light surface: vertex/base colours + subtle road lane shading, zero noise/wet reflections.
                half3 lightAlbedo = baseAlbedo;
                if (_HasRoadUV > 0.5 && _UseVertexColor < 0.5h && _SurfaceKind < 8.5)
                {
                    float acrossL = saturate(input.uv.x);
                    float edgeDistL = abs(acrossL - 0.5) * 2.0;
                    float laneBand = exp(-pow(acrossL - 0.30, 2.0) * 32.0) + exp(-pow(acrossL - 0.70, 2.0) * 32.0);
                    lightAlbedo *= lerp(1.0h, 0.89h, (half)(saturate(laneBand) * 0.75 * (float)_WearStrength));
                    lightAlbedo = lerp(lightAlbedo, lerp(baseAlbedo, secAlbedo, 0.55h),
                                       (half)(smoothstep(0.76, 1.0, edgeDistL) * 0.25 * (float)_WearStrength));
                }

                Light lightSun = GetMainLight();
                half lightRawNdotL = dot(baseNormalWS, lightSun.direction);
                half lightWrap = _UseVertexColor > 0.5h ? 0.24h : 0.16h;
                half lightDiff = lerp(saturate(lightRawNdotL),
                                      saturate((lightRawNdotL + lightWrap) / (1.0h + lightWrap)), 0.55h);
                half3 lightColor = lightAlbedo * (lightSun.color * lightDiff + SampleSH(baseNormalWS));
                lightColor = MixFog(lightColor, input.fogFactor);
                return half4(lightColor, 1.0h);
            #else
                half3 viewDirWS = half3(GetWorldSpaceNormalizeViewDir(input.positionWS));

                float3 camDelta = _WorldSpaceCameraPos.xyz - input.positionWS;
                float camDist = length(camDelta);

                // Smooth distance fades prevent high-frequency shimmer at the horizon.
                // Stylized terrain fades crisp ground micro-detail out by ~45 m so far hills stay calm.
                float nearFade   = 1.0 - smoothstep(10.0, 30.0, camDist);
                float groundFade = 1.0 - smoothstep(16.0, 45.0, camDist);
                float groundMid  = 1.0 - smoothstep(30.0, 72.0, camDist);
                float fineFade   = 1.0 - smoothstep(22.0, 74.0, camDist);
                float midFade    = 1.0 - smoothstep(56.0, 175.0, camDist);

                float isTerrain = step(0.5, (float)_UseVertexColor);
                float activeFineFade = lerp(fineFade, groundFade, isTerrain);
                float activeMidFade  = lerp(midFade,  groundMid,  isTerrain);
                float grassMask = saturate(((float)vcRaw.g - max((float)vcRaw.r, (float)vcRaw.b) * 0.90) * 6.5);

                float scale = max(_DetailScale, 0.1);
                float2 wp = input.positionWS.xz * scale;
                int kind = (int)floor(_SurfaceKind + 0.5);

                // ---- Base tier procedural noise: strictly 3 ValueNoise2D lookups total ----
                float nMacro = ValueNoise2D(wp * 0.095);
                float nMid   = ValueNoise2D(wp * 0.48 + float2(17.3, 31.7));
                float2 fineCoord = (kind == 6)
                    ? (float2(wp.x * 5.2 + wp.y * 1.8, wp.y * 1.9 - wp.x * 0.7) + float2(nMid * 1.65, -nMid * 1.15))
                    : ((kind == 2)
                        ? (wp * 10.5 + float2(53.1, 11.9))
                        : (wp * 2.85 + float2(53.1, 11.9)));
                float nFine  = ValueNoise2D(fineCoord);

            #if defined(_CR_RICH)
                // Rich tier adds finer grain, crack ridge, cross-angled grass blades and warped detail octaves.
                float nRichA = ValueNoise2D(wp * 0.21 + float2(nMacro * 1.4, -nMid * 0.9) + float2(9.1, 41.2));
                float2 richFineCoord = (kind == 6)
                    ? (float2(wp.x * 2.2 - wp.y * 4.8, wp.y * 4.6 + wp.x * 1.9) + float2(-nMacro * 1.2, nMid * 1.4))
                    : ((kind == 2)
                        ? (wp * 16.0 + float2(71.4, 23.8))
                        : (wp * 6.40 + float2(71.4, 23.8)));
                float nRichB = ValueNoise2D(richFineCoord);
            #endif

                // Road cross-profile from uv.x (0..1 across width) with seamless world-space fallback.
                float useRoadUV = saturate(_HasRoadUV);
                float across = saturate(input.uv.x);
                float edgeDistUV = abs(across - 0.5) * 2.0;

                float dTrackL = abs(across - 0.30);
                float dTrackR = abs(across - 0.70);
                float dCenter = abs(across - 0.50);
                float tyreBandUV = saturate(exp(-dTrackL * dTrackL * 36.0)
                                          + exp(-dTrackR * dTrackR * 36.0)
                                          + 0.42 * exp(-dCenter * dCenter * 20.0));

                float fallbackTrack = smoothstep(0.30, 0.72, nMacro) * 0.55;
                float fallbackEdge  = smoothstep(0.62, 0.90, 1.0 - nMacro) * 0.45;

                float tyreBand = lerp(fallbackTrack, tyreBandUV, useRoadUV) * (float)_WearStrength;
                float edgeDust = lerp(fallbackEdge, smoothstep(0.72, 1.0, edgeDistUV), useRoadUV) * (float)_WearStrength;

                half3 albedo = baseAlbedo;
                half smoothness = _Smoothness;
                half metallic = _Metallic;
                half wrapAmt = isTerrain > 0.5 ? 0.24h : 0.14h;
                half wetPorosity = 0.85h;
                float2 bumpXZ = float2(0.0, 0.0);
                half extraSpecBoost = 0.0h;

                float detailAmt = (float)_DetailStrength;

                // =====================================================================
                //  PER-KIND PROCEDURAL SURFACE SYNTHESIS
                // =====================================================================
                if (kind == 0 || kind == 1)
                {
                    // 0 = Asphalt, 1 = City Asphalt
                    bool isCity = (kind == 1);

                    // Fine mineral aggregate grain fading cleanly with distance.
                    float grainAmp = (isCity ? 0.14 : 0.16) * detailAmt * activeFineFade;
                    float grain = (nFine - 0.5) * grainAmp;
                #if defined(_CR_RICH)
                    grain += (nRichB - 0.5) * (isCity ? 0.08 : 0.10) * detailAmt * nearFade;
                #endif
                    albedo *= (half)(1.0 + grain);

                    // Broad weathered tarmac variation + soft worn resurfacing patches (no hard cutouts).
                    float patchMask = smoothstep(0.48, 0.80, nMacro) * (0.45 + 0.55 * activeMidFade);
                    half patchDark = isCity ? 0.88h : 0.86h;
                    albedo *= lerp(1.0h, patchDark, (half)(patchMask * (isTerrain > 0.5 ? groundFade : 1.0)));
                    smoothness += (half)(patchMask * 0.06);

                    // Darker rubbered-in racing line where cars drive, slightly polished.
                    float rubber = saturate(tyreBand) * (0.78 + 0.22 * nMid);
                    albedo *= lerp(1.0h, isCity ? 0.78h : 0.81h, (half)rubber);
                    smoothness += (half)(rubber * (isCity ? 0.15 : 0.11));

                    // Sparse tar-sealed cracks (dark, slightly glossy lines).
                    float crackBand = 1.0 - smoothstep(0.0, 0.036, abs(nMid - 0.51));
                    float crackGate = smoothstep(0.48, 0.66, nMacro);
                    float crack = crackBand * crackGate * activeFineFade;
                #if defined(_CR_RICH)
                    float crack2 = (1.0 - smoothstep(0.0, 0.026, abs(nRichA - 0.49)))
                                 * smoothstep(0.35, 0.58, 1.0 - nMacro) * nearFade;
                    crack = saturate(crack + crack2 * 0.85);
                #endif
                    albedo *= lerp(1.0h, 0.54h, (half)(crack * 0.85 * detailAmt));
                    smoothness = lerp(smoothness, max(smoothness, 0.56h), (half)(crack * 0.7));

                    // Light verge dust gathering near road edges.
                    float dust = saturate(edgeDust * (0.55 + 0.45 * nMid));
                    albedo = lerp(albedo, lerp(baseAlbedo, secAlbedo, 0.65h) * 1.06h, (half)(dust * (isCity ? 0.22 : 0.34)));
                    smoothness *= lerp(1.0h, 0.55h, (half)dust);

                    // Subtle road surface micro-tilt so low sun picks up texture without shimmer.
                    bumpXZ = float2(nMid - 0.5, nFine - 0.5) * (0.055 * detailAmt * activeFineFade);
                    wetPorosity = isCity ? 0.90h : 0.85h;
                }
                else if (kind == 2)
                {
                    // 2 = Dirt / Mud / Gravel:
                    // 2-3 darker, slightly damp wheel ruts along the driving line, broad soft earth
                    // tone changes, fine soil grain (<= 12 cm), soft lighter edge dust, and small
                    // rounded pebbles (3-8 cm, max +-6% vs ground, fading out by 25 m).
                    float rutWander = (nMacro - 0.5) * 0.032 + (nMid - 0.5) * 0.012;
                    float acrossR = saturate(across + rutWander);
                    float dRutL = acrossR - 0.27;
                    float dRutR = acrossR - 0.73;
                    float dRutC = acrossR - 0.50;
                    float rutL = exp(-dRutL * dRutL * 155.0);
                    float rutR = exp(-dRutR * dRutR * 155.0);
                    float rutC = 0.62 * exp(-dRutC * dRutC * 240.0);
                    float rutMask = saturate(rutL + rutR + rutC) * (0.80 + 0.20 * nMid) * useRoadUV * (float)_WearStrength;
                    float betweenRuts = saturate(1.0 - rutMask) * smoothstep(0.16, 0.34, acrossR)
                                      * (1.0 - smoothstep(0.66, 0.84, acrossR)) * useRoadUV;

                    albedo *= lerp(1.0h, 0.74h, (half)rutMask);
                    albedo *= lerp(1.0h, 1.04h, (half)(betweenRuts * 0.65));
                    smoothness += (half)(rutMask * 0.16);

                    // Broad soft earth tone variation and slightly damp darker patches.
                    float dampFade = isTerrain > 0.5 ? groundFade : 1.0;
                    float broadTone = ((nMacro - 0.5) * 0.16 + (nMid - 0.5) * 0.09) * dampFade * detailAmt;
                    albedo *= (half)(1.0 + broadTone);

                    float damp = smoothstep(0.44, 0.84, nMacro * 0.72 + nMid * 0.28) * dampFade * detailAmt;
                    albedo *= lerp(1.0h, 0.83h, (half)(damp * 0.65));
                    smoothness += (half)(damp * 0.11);

                    // Fine continuous soil grain (cell ~9.5 cm <= 12 cm; no flakes or blotches).
                    float dirtGrainFade = (1.0 - smoothstep(10.0, 34.0, camDist)) * detailAmt;
                    float soilGrain = (nFine - 0.5) * 0.14 * dirtGrainFade;
                #if defined(_CR_RICH)
                    soilGrain += (nRichB - 0.5) * 0.08 * (1.0 - smoothstep(7.0, 22.0, camDist)) * detailAmt;
                #endif
                    albedo *= (half)(1.0 + soilGrain);

                    // Soft lighter warm dust toward the outer road shoulders.
                    float softEdgeDust = smoothstep(0.54, 1.0, edgeDistUV) * (0.72 + 0.28 * nMid) * useRoadUV * (float)_WearStrength;
                    half3 dustCol = lerp(baseAlbedo * half3(1.20h, 1.18h, 1.12h), secAlbedo * 1.12h, 0.28h);
                    albedo = lerp(albedo, dustCol, (half)(softEdgeDust * 0.44));
                    smoothness *= lerp(1.0h, 0.45h, (half)softEdgeDust);

                    // Small rounded pebbles ONLY: 3 to 8 cm diameter, max +-6% vs local ground, fading out by 25 m.
                    float pebbleFade = (1.0 - smoothstep(10.0, 25.0, camDist)) * detailAmt;
                    if (pebbleFade > 0.005)
                    {
                        float2 pGrid = input.positionWS.xz * 4.54545; // 22 cm cell
                        float2 pCell = floor(pGrid);
                        float2 pLocal = frac(pGrid);
                        float2 pRnd = Hash22(pCell + float2(41.3, 19.7));
                        if (pRnd.x > 0.42)
                        {
                            float rCell = lerp(0.073, 0.177, Hash21(pCell + float2(7.9, 63.1))); // 3.2..7.8 cm diameter
                            float2 pCenter = 0.24 + Hash22(pCell + float2(11.3, 83.7)) * 0.52;
                            float2 pDelta = pLocal - pCenter;
                            float pDist = length(pDelta);
                            float pMask = (1.0 - smoothstep(rCell * 0.55, rCell, pDist)) * pebbleFade;
                            half pShade = (pRnd.y > 0.5) ? 1.06h : 0.94h;
                            albedo = lerp(albedo, albedo * pShade, (half)pMask);
                            bumpXZ += (pDelta / max(pDist, 0.001)) * (pMask * 0.055);
                        }
                    #if defined(_CR_RICH)
                        float pebbleFade2 = (1.0 - smoothstep(7.0, 20.0, camDist)) * detailAmt;
                        if (pebbleFade2 > 0.005)
                        {
                            float2 pGrid2 = input.positionWS.xz * 5.88235 + float2(13.4, 27.9); // 17 cm cell
                            float2 pCell2 = floor(pGrid2);
                            float2 pLocal2 = frac(pGrid2);
                            float2 pRnd2 = Hash22(pCell2 + float2(97.1, 31.3));
                            if (pRnd2.x > 0.52)
                            {
                                float rCell2 = lerp(0.088, 0.176, Hash21(pCell2 + float2(23.1, 5.7))); // 3.0..6.0 cm diameter
                                float2 pCenter2 = 0.24 + Hash22(pCell2 + float2(59.3, 17.1)) * 0.52;
                                float pDist2 = length(pLocal2 - pCenter2);
                                float pMask2 = (1.0 - smoothstep(rCell2 * 0.55, rCell2, pDist2)) * pebbleFade2;
                                half pShade2 = (pRnd2.y > 0.5) ? 1.055h : 0.945h;
                                albedo = lerp(albedo, albedo * pShade2, (half)pMask2);
                            }
                        }
                    #endif
                    }

                    bumpXZ += float2(nFine - 0.5, (nMid - 0.5) * 0.45) * (0.10 * dirtGrainFade);
                    wetPorosity = 0.95h;
                }
                else if (kind == 3)
                {
                    // 3 = Sand (crisp wind ripples that follow the light + packed middle track)
                    // On coastal terrain, green interior dune-grass patches swap ripples for grass clumps.
                    float sandGrass = isTerrain * grassMask;
                    float2 windDir = float2(0.84, 0.54);
                    float ripplePhase = dot(wp, windDir) * 2.65 + nMacro * 3.8 + nMid * 1.25;
                #if defined(_CR_RICH)
                    ripplePhase += (nRichA - 0.5) * 1.15;
                #endif
                    float rippleWave = sin(ripplePhase);
                    float rippleSlope = cos(ripplePhase);

                    // Cars flatten sand ripples slightly along the middle driving lanes.
                    float trackFlatten = saturate(tyreBand * 0.68);
                    float rippleFade = isTerrain > 0.5 ? groundFade : midFade;
                    float rippleAmp = (1.0 - trackFlatten) * (1.0 - sandGrass * 0.85) * rippleFade * detailAmt;

                    // Analytic normal tilt along wind direction makes every ripple catch the sun crisply.
                    bumpXZ = windDir * (rippleSlope * 0.34 * rippleAmp);
                    bumpXZ += float2(nMid - 0.5, nFine - 0.5) * (0.14 * sandGrass * groundFade * detailAmt);

                    // Crisp trough darkening, sunlit crest warmth, and fine quartz grain near camera.
                    albedo *= (half)(1.0 + rippleWave * 0.085 * rippleAmp + (nMacro - 0.5) * 0.10 * activeMidFade);
                    albedo *= lerp(1.0h, 0.89h, (half)(trackFlatten * 0.8));
                    albedo *= (half)(1.0 + (nFine - 0.5) * (0.12 + 0.12 * sandGrass) * activeFineFade * detailAmt);

                #if defined(_CR_RICH)
                    // Pinpoint warm quartz micro-glints near camera on sunlit sand (<= 3.6 cm, zero blotches).
                    float sandGlintFade = (1.0 - smoothstep(8.0, 22.0, camDist)) * (1.0 - sandGrass);
                    float sandGlint = MicroSparkle(input.positionWS.xz, (float2)viewDirWS.xz, 6.5, 0.84, 5.1)
                                    * sandGlintFade * (float)saturate(dot(baseNormalWS, viewDirWS));
                    extraSpecBoost = (half)(sandGlint * 0.24);
                #endif
                    wrapAmt = max(wrapAmt, 0.18h);
                    wetPorosity = 0.92h;
                }
                else if (kind == 4)
                {
                    // 4 = Snow (crisp near sparkle, wind-carved sastrugi texture and packed tracks)
                    float packed = saturate(tyreBand) * (0.78 + 0.22 * nMid);
                    half3 shadowSnow = baseAlbedo * half3(0.86h, 0.92h, 1.00h);
                    float snowPatchFade = isTerrain > 0.5 ? groundFade : 1.0;
                    albedo = lerp(baseAlbedo, shadowSnow, (half)(packed * 0.55 + (1.0 - nMacro) * 0.14 * snowPatchFade));
                    smoothness = lerp(smoothness, 0.42h, (half)packed);

                    // Crisp fine crystalline texture + soft undulating sastrugi drifts near camera.
                    float driftFade = (1.0 - packed * 0.72) * activeFineFade * detailAmt;
                    float sastrugi = sin(dot(wp, float2(0.72, -0.69)) * 2.1 + nMacro * 3.4);
                    albedo *= (half)(1.0 + ((nFine - 0.5) * 0.065 + sastrugi * 0.032) * driftFade);
                    bumpXZ = (float2(nMacro - 0.5, nMid - 0.5) * 0.15 + float2(0.72, -0.69) * (sastrugi * 0.10)) * driftFade;

                    // Pinpoint view-reactive crystalline snow sparkles strictly near camera (<= 4 cm, zero flakes).
                    float snowSparkFade = 1.0 - smoothstep(8.0, 28.0, camDist);
                    float sparkle = MicroSparkle(input.positionWS.xz, (float2)viewDirWS.xz, 5.5, 0.78, 2.3) * snowSparkFade;
                #if defined(_CR_RICH)
                    float sparkle2 = MicroSparkle(input.positionWS.xz, (float2)viewDirWS.xz, 7.2, 0.80, 14.9) * snowSparkFade;
                    sparkle = saturate(sparkle + sparkle2 * 0.85);
                #endif
                    extraSpecBoost = (half)(sparkle * 0.68 * detailAmt);
                    albedo += half3(0.07h, 0.09h, 0.12h) * (half)sparkle;
                    wrapAmt = max(wrapAmt, 0.24h);
                    wetPorosity = 0.35h;
                }
                else if (kind == 5)
                {
                    // 5 = Ice (blue depth, scratches, strong reflection)
                #if defined(_CR_RICH)
                    float2 depthOffset = wp - (float2)viewDirWS.xz * 0.35;
                    float depthNoise = ValueNoise2D(depthOffset * 0.14 + float2(3.7, 19.2));
                    float depthBand = saturate(depthNoise * 0.65 + nMacro * 0.25 + (1.0 - nMid) * 0.10);
                #else
                    float depthBand = saturate(nMacro * 0.70 + (1.0 - nMid) * 0.30);
                #endif
                    half3 deepIce = baseAlbedo * half3(0.68h, 0.88h, 1.06h);
                    albedo = lerp(baseAlbedo, deepIce, (half)(depthBand * 0.55));

                    // Crisp skate & tyre scratches along the surface, fading smoothly with distance.
                    float scratchWave = sin(dot(wp, float2(1.4, 0.35)) * 2.2 + nMid * 6.5);
                    float scratchLine = (1.0 - smoothstep(0.0, 0.09, abs(scratchWave))) * smoothstep(0.35, 0.82, nFine) * fineFade;
                #if defined(_CR_RICH)
                    float scratchCross = (1.0 - smoothstep(0.0, 0.06, abs(nRichA - 0.5))) * smoothstep(0.45, 0.85, nRichB) * nearFade;
                    scratchLine = saturate(scratchLine + scratchCross * 0.9);
                #endif
                    albedo = lerp(albedo, half3(0.90h, 0.96h, 1.00h), (half)(scratchLine * 0.52 * detailAmt));
                    smoothness = lerp(max(smoothness, 0.84h), 0.38h, (half)(scratchLine * 0.75));

                    bumpXZ = float2(nMid - 0.5, nMacro - 0.5) * (0.04 * midFade)
                           + float2(scratchWave, -scratchWave) * (0.05 * scratchLine);
                    wetPorosity = 0.20h;
                    extraSpecBoost = 0.22h;
                }
                else if (kind == 6)
                {
                    // 6 = Grass / Meadow Ground:
                    // Crisp near-camera blade streaks, tufted clumps, light/dark patches, and tiny
                    // meadow flowers/clover dots (fading cleanly out by ~45 m so far shapes stay calm).
                    float turfMask = lerp(1.0, grassMask, isTerrain);
                    float nearTurf = groundFade * detailAmt;

                    if (isTerrain < 0.5)
                    {
                        float mowStripe = sin(dot(wp, float2(0.76, 0.65)) * 0.32 + nMacro * 1.65) * 0.5 + 0.5;
                        float mowMix = saturate(mowStripe * 0.58 + nMacro * 0.42);
                        albedo = lerp(secAlbedo, baseAlbedo, (half)mowMix);
                    }
                    else
                    {
                        // Balanced light/dark grass patches near the camera fading calmly to exact vertCol past 45 m.
                        half3 patchCol = lerp(secAlbedo, baseAlbedo * 1.12h, (half)smoothstep(0.18, 0.82, nMacro));
                        albedo = lerp(baseAlbedo, patchCol, (half)(groundMid * 0.85 * turfMask));
                    }

                    // Distinct rounded grass clumps (bright sunlit tufts vs cooler darker gaps between clumps).
                    float clump = smoothstep(0.24, 0.78, nMid);
                    float clumpShade = (clump - 0.46) * 0.24 * turfMask * nearTurf;

                    // Crisp anisotropic blade-like streaks (from stretched nFine + analytic micro-blade ridge).
                    float bladeStreak = (nFine - 0.5) * 0.30;
                    float microBlade = (abs(frac(wp.x * 3.4 + wp.y * 1.45 + nMid * 1.35) - 0.5) * 2.0 - 0.5) * 0.14 * (0.5 + 0.5 * nFine);
                    float bladeMix = (bladeStreak + microBlade * (1.0 - smoothstep(10.0, 32.0, camDist))) * turfMask * nearTurf;
                #if defined(_CR_RICH)
                    float crossBlade = (nRichB - 0.5) * 0.22 * turfMask * nearTurf;
                    float richClump  = (nRichA - 0.5) * 0.14 * turfMask * nearTurf;
                    bladeMix += crossBlade + richClump;
                #endif

                    // Non-green patches on terrain (country dirt lanes, wheat rows, mud banks, forest loam)
                    // get crisp dry soil/grit grain instead of green grass blades.
                    float soilGrit = ((nFine - 0.5) * 0.18 + (nMid - 0.5) * 0.12) * (1.0 - turfMask) * nearTurf;

                    // Slight warm sunlit tip tint on raised clumps, cooler green shadow in clump hollows.
                    half3 turfTint = half3(1.0h, 1.0h, 1.0h)
                                   + half3(0.08h, 0.10h, -0.04h) * (half)max(clumpShade + bladeMix, 0.0)
                                   + half3(-0.08h, -0.04h, 0.02h) * (half)max(-(clumpShade + bladeMix), 0.0);
                    albedo *= (half)(1.0 + clumpShade + bladeMix + soilGrit);
                    albedo *= turfTint;

                    // Gentle worn earth path if this is a grass racing road.
                    if (useRoadUV > 0.5)
                    {
                        float worn = saturate(tyreBand * 0.72);
                        albedo = lerp(albedo, lerp(secAlbedo, half3(0.42h, 0.36h, 0.24h), 0.45h), (half)(worn * 0.48));
                    }

                    // Small wildflower & clover dots strictly near the camera on meadow themes.
                    float flowerDensity = isTerrain > 0.5 ? saturate((float)_AccentColor.a) : 1.0;
                    float flowerFade = (1.0 - smoothstep(12.0, 38.0, camDist)) * turfMask * flowerDensity
                                     * (1.0 - saturate(_CRSnowCover * 2.0)) * (1.0 - saturate(tyreBand * 0.85));
                    if (flowerFade > 0.01)
                    {
                        float2 fGrid = wp * 2.35;
                        float2 fCell = floor(fGrid);
                        float2 fLocal = frac(fGrid);
                        float2 fRnd = Hash22(fCell + float2(13.7, 29.1));
                        float2 fCenter = 0.24 + fRnd * 0.52;
                        float fDist = length(fLocal - fCenter);

                        if (fRnd.x > 0.89)
                        {
                            // Crisp meadow flower dot (buttercup yellow, daisy white, or soft wildflower lavender)
                            // with a tiny dark stem halo underneath so it reads crisp, never smeared.
                            float fHalo = (1.0 - smoothstep(0.08, 0.21, fDist)) * flowerFade;
                            float fDot  = (1.0 - smoothstep(0.055, 0.135, fDist)) * flowerFade;
                            half3 flowerCol = (fRnd.y > 0.62) ? accAlbedo
                                            : ((fRnd.y > 0.26) ? half3(1.00h, 0.98h, 0.90h) : half3(0.88h, 0.70h, 0.92h));
                            albedo *= lerp(1.0h, 0.74h, (half)(fHalo * 0.65));
                            albedo = lerp(albedo, flowerCol, (half)(fDot * 0.94));
                        }
                        else if (fRnd.x > 0.72)
                        {
                            // Tiny pale-green clover cluster dots scattered across sunlit turf.
                            float cDot = (1.0 - smoothstep(0.06, 0.18, fDist)) * flowerFade;
                            half3 cloverCol = baseAlbedo * half3(1.22h, 1.32h, 1.06h);
                            albedo = lerp(albedo, cloverCol, (half)(cDot * 0.52));
                        }
                    }

                    bumpXZ = float2((nFine - 0.5) * 0.18 + (clump - 0.5) * 0.14, (nMid - 0.5) * 0.16) * nearTurf;
                    wrapAmt = max(wrapAmt, 0.22h);
                    wetPorosity = 0.75h;
                }
                else if (kind == 7)
                {
                    // 7 = Cloud (sky levels — soft sculpted bright white cumulus lane)
                    float billow = nMacro * 0.62 + nMid * 0.38;
                #if defined(_CR_RICH)
                    billow = billow * 0.75 + nRichA * 0.25;
                #endif
                    half3 cloudShadow = baseAlbedo * half3(0.84h, 0.91h, 1.00h);
                    albedo = lerp(cloudShadow, baseAlbedo * 1.04h, (half)smoothstep(0.22, 0.80, billow));
                    if (useRoadUV > 0.5)
                    {
                        albedo = lerp(albedo, albedo * 1.05h, (half)((1.0 - edgeDistUV) * 0.35));
                    }
                    smoothness = 0.06h;
                    wrapAmt = 0.36h;
                    bumpXZ = float2(nMacro - 0.5, nMid - 0.5) * (0.14 * midFade);
                    wetPorosity = 0.0h;
                }
                else if (kind == 8)
                {
                    // 8 = Rock (crisp stone grain, mineral fractures, worn wheel line)
                    // On Volcano terrain, green jungle patches smoothly soften rock cracks into mossy turf.
                    float jungleGrass = isTerrain * grassMask;
                    float rockFade = activeFineFade * detailAmt;

                    if (isTerrain < 0.5)
                    {
                        float strata = smoothstep(0.25, 0.75, nMacro);
                        float block = smoothstep(0.35, 0.65, nMid);
                        albedo = lerp(secAlbedo, baseAlbedo, (half)(strata * 0.65 + block * 0.35));
                    }
                    else
                    {
                        albedo *= (half)(1.0 + (nMacro - 0.5) * 0.14 * groundMid);
                    }

                    albedo *= (half)(1.0 + (nFine - 0.5) * 0.24 * rockFade);

                    // Crisp stone fractures & mineral grain fading out cleanly past 45 m on terrain.
                    float crevice = (1.0 - smoothstep(0.0, 0.055, abs(nMid - 0.48))) * rockFade * (1.0 - jungleGrass);
                #if defined(_CR_RICH)
                    float fissure = (1.0 - smoothstep(0.0, 0.036, abs(nRichA - 0.52))) * nearFade * (1.0 - jungleGrass);
                    crevice = saturate(crevice + fissure * 0.78);
                    albedo *= (half)(1.0 + (nRichB - 0.5) * 0.14 * nearFade * detailAmt);
                #endif
                    albedo *= lerp(1.0h, 0.64h, (half)(crevice * 0.75));
                    albedo *= lerp(1.0h, 0.88h, (half)(saturate(tyreBand) * 0.55));
                    smoothness += (half)(saturate(tyreBand) * 0.09);

                    bumpXZ = float2((nMid - 0.5) * 0.24, (nFine - 0.5) * 0.18) * rockFade;
                    wetPorosity = 0.88h;
                }
                else
                {
                    // 9 = Painted Road Markings & Curbs (crisp paint with slight tarmac peek-through wear & scuffs)
                    float wearAmt = saturate((float)_WearStrength);

                    // Underlying asphalt/concrete micro-grain reading softly through the paint coat.
                    float coatGrain = (nFine - 0.5) * 0.10 * fineFade * detailAmt;
                    albedo *= (half)(1.0 + coatGrain);

                    // Slight abraded wear where underlying road/concrete softly peeks through (no flaky edges).
                    float chipField = nMacro * 0.46 + nMid * 0.34 + nFine * 0.20;
                    float chipMask = smoothstep(0.56, 0.88, chipField) * wearAmt * (0.45 + 0.55 * fineFade);
                #if defined(_CR_RICH)
                    float microChip = smoothstep(0.64, 0.92, nRichB * 0.6 + nMid * 0.4) * nearFade * wearAmt;
                    chipMask = saturate(chipMask + microChip * 0.28);
                #endif
                    albedo = lerp(albedo, secAlbedo, (half)(chipMask * 0.40));

                    // Occasional dark rubber tyre-rub scuffs (strongest on painted curbs).
                    float scuff = smoothstep(0.62, 0.84, nMid) * smoothstep(0.46, 0.72, nMacro) * wearAmt * fineFade;
                    albedo *= lerp(1.0h, 0.72h, (half)(scuff * 0.48));
                    smoothness = lerp(smoothness, max(smoothness, 0.42h), (half)(scuff * 0.5));
                    smoothness *= lerp(1.0h, 0.62h, (half)chipMask);

                    bumpXZ = float2(nMid - 0.5, nFine - 0.5) * (0.045 * fineFade * detailAmt);
                    wetPorosity = 0.78h;
                }

                // Apply dry surface normal perturbation.
                half3 normalWS = SafeNormalize(baseNormalWS + half3((half)bumpXZ.x, 0.0h, (half)bumpXZ.y));

                // =====================================================================
                //  GLOBAL WEATHER: WETNESS, PUDDLES, RAIN RIPPLES & SNOW COVER
                // =====================================================================
                half wetAmt = saturate((half)_CRWet) * _WetResponse;
                half puddleAmt = saturate((half)_CRPuddle) * _WetResponse;
                half rainAmt = saturate((half)_CRRain) * _WetResponse;
                half snowAmt = saturate((half)_CRSnowCover) * _SnowResponse;

                half puddleMask = 0.0h;

                if (wetAmt > 0.001h)
                {
                    // Wet surface darkens and becomes glossy.
                    albedo *= lerp(1.0h, 1.0h - 0.44h * wetPorosity, wetAmt);
                    smoothness = lerp(smoothness, max(smoothness, 0.78h), wetAmt);
                    normalWS = SafeNormalize(lerp(normalWS, baseNormalWS, wetAmt * 0.35h));

                    // Puddles form in noise-shaped lows on upward-facing surfaces.
                    if (puddleAmt > 0.005h)
                    {
                        float upFlat = smoothstep(0.66, 0.92, (float)baseNormalWS.y);
                        float lowHeight = nMacro * 0.76 + nMid * 0.24 - tyreBand * 0.10;
                    #if defined(_CR_RICH)
                        lowHeight = lowHeight * 0.82 + nRichA * 0.18;
                    #endif
                        float threshold = lerp(0.84, 0.42, (float)puddleAmt);
                        puddleMask = (half)(smoothstep(threshold - 0.06, threshold + 0.05, 1.0 - lowHeight) * upFlat);

                        if (puddleMask > 0.01h)
                        {
                            // Standing water darkens underneath, flattens the normal, and turns mirror-smooth.
                            albedo *= lerp(1.0h, 0.56h, puddleMask);
                            smoothness = lerp(smoothness, 0.96h, puddleMask);
                            normalWS = SafeNormalize(lerp(normalWS, baseNormalWS, puddleMask));

                            // Expanding rain ripple rings on puddle surface near camera.
                            if (rainAmt > 0.01h && nearFade > 0.01)
                            {
                                float2 rip = RainRippleCell(input.positionWS.xz, 1.35, 0.95, 3.1);
                            #if defined(_CR_RICH)
                                rip += RainRippleCell(input.positionWS.xz, 1.55, 1.45, 19.7) * 0.75;
                            #endif
                                float ripWeight = (float)(puddleMask * rainAmt) * nearFade * 0.16;
                                normalWS = SafeNormalize(normalWS + half3((half)(rip.x * ripWeight), 0.0h, (half)(rip.y * ripWeight)));
                            }
                        }
                    }
                }

                // Snow cover whitens upward faces and softens puddles beneath it.
                if (snowAmt > 0.001h)
                {
                    float snowUp = smoothstep(0.42, 0.84, (float)baseNormalWS.y + (nMacro - 0.5) * 0.22);
                    float snowBreak = smoothstep(0.18, 0.78, nMacro * 0.65 + nMid * 0.35 + (float)snowAmt * 0.65 - 0.32);
                    float wheelClear = 1.0 - saturate(tyreBand * 0.38);
                    half cover = saturate((half)(snowUp * snowBreak * wheelClear) * snowAmt * 1.25h);

                    half3 snowCol = half3(0.89h, 0.93h, 0.98h);
                    albedo = lerp(albedo, snowCol, cover);
                    smoothness = lerp(smoothness, 0.28h, cover);
                    puddleMask *= (1.0h - cover);
                    normalWS = SafeNormalize(lerp(normalWS, baseNormalWS, cover * 0.5h));

                    if (nearFade > 0.01)
                    {
                        float covSpark = MicroSparkle(input.positionWS.xz, (float2)viewDirWS.xz, 5.5, 0.82, 8.7) * nearFade;
                        extraSpecBoost += (half)(covSpark * (float)cover * 0.35);
                    }
                }

                // =====================================================================
                //  LIGHTING, SHADOWS, REFLECTIONS & FOG
                // =====================================================================
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord = input.shadowCoord;
            #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
            #else
                float4 shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
            #endif

                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS.xy);
                half indirectAO = 1.0h;
                half directAO = 1.0h;
            #if defined(_SCREEN_SPACE_OCCLUSION)
                AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(screenUV);
                indirectAO = aoFactor.indirectAmbientOcclusion;
                directAO = aoFactor.directAmbientOcclusion;
            #endif

                Light mainLight = GetMainLight(shadowCoord);
                half3 ambientSH = SampleSH(normalWS);

                half perceptualRoughness = 1.0h - saturate(smoothness);
                half roughness = max(perceptualRoughness * perceptualRoughness, 0.035h);
                half roughness2 = roughness * roughness;
                half3 f0 = lerp(half3(0.04h, 0.04h, 0.04h), albedo, metallic);
                half3 diffuseColor = albedo * (1.0h - metallic);

                half mainAtten = mainLight.distanceAttenuation * mainLight.shadowAttenuation * directAO;
                half3 directLighting = EvalTrackLight(
                    mainLight.direction,
                    mainLight.color * mainAtten,
                    normalWS,
                    viewDirWS,
                    diffuseColor,
                    f0,
                    roughness,
                    roughness2,
                    wrapAmt);

            #if defined(_ADDITIONAL_LIGHTS)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = screenUV;
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, input.positionWS);
                        half addAtten = addLight.distanceAttenuation * addLight.shadowAttenuation * directAO;
                        directLighting += EvalTrackLight(
                            addLight.direction,
                            addLight.color * addAtten,
                            normalWS,
                            viewDirWS,
                            diffuseColor,
                            f0,
                            roughness,
                            roughness2,
                            wrapAmt);
                    LIGHT_LOOP_END
                }
            #endif

                half3 indirectDiffuse = diffuseColor * ambientSH * indirectAO;

                // Sky / environment mirror reflection for puddles, wet tarmac, ice and metallic decking.
                half3 indirectSpec = half3(0.0h, 0.0h, 0.0h);
                half ndotv = saturate(dot(normalWS, viewDirWS));
                half oneMinusNdotV = 1.0h - ndotv;
                half fresnel2 = oneMinusNdotV * oneMinusNdotV;
                half fresnel4 = fresnel2 * fresnel2;

                if (smoothness > 0.34h || puddleMask > 0.01h || metallic > 0.05h)
                {
                    half3 reflectWS = reflect(-viewDirWS, normalWS);
                    half3 probeRefl = GlossyEnvironmentReflection(reflectWS, perceptualRoughness, indirectAO);

                    // Analytical sky gradient mirror so puddles always mirror the live sky and sun cleanly on mobile.
                    half3 skyMirror = probeRefl;
                    if (_CRSkyHorizonColor.a > 0.5h)
                    {
                        half skyElev = pow(max(saturate(reflectWS.y), 1e-4h), 0.65h);
                        half3 gradSky = lerp(_CRSkyHorizonColor.rgb, _CRSkyTopColor.rgb, skyElev);
                        skyMirror = lerp(probeRefl, gradSky, saturate(puddleMask * 0.72h + wetAmt * 0.35h));
                    }

                    // Crisp sun reflection in puddles and sheet ice.
                    half sunReflDot = saturate(dot(reflectWS, mainLight.direction));
                    half sunGlint = pow(max(sunReflDot, 1e-4h), lerp(32.0h, 128.0h, smoothness))
                                  * mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                    half3 sunMirror = mainLight.color * (sunGlint * (puddleMask * 1.15h + wetAmt * 0.30h + extraSpecBoost));

                    half3 envFresnel = lerp(f0, max(half3(smoothness, smoothness, smoothness), f0), fresnel4);
                    half envWeight = saturate(max(metallic, smoothness * smoothness * 0.85h));
                    half puddleBoost = lerp(1.0h, 1.35h, puddleMask);

                    indirectSpec = skyMirror * envFresnel * (envWeight * puddleBoost) + sunMirror;
                }

                // Soft snow / sand micro-sparkle catching the direct sun.
                if (extraSpecBoost > 0.005h && kind != 5)
                {
                    half sunFacing = saturate(dot(normalWS, mainLight.direction)) * mainAtten;
                    indirectSpec += mainLight.color * (extraSpecBoost * (0.35h + 0.65h * sunFacing));
                }

                half3 color = directLighting + indirectDiffuse + indirectSpec;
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
