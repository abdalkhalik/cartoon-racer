Shader "CartoonRacer/GroundReal"
{
    Properties
    {
        _GroundMode     ("Ground Mode (0=Road, 1=Terrain)", Float) = 0.0
        _LayerNear      ("Terrain Near Layer ID", Float) = 0.0
        _LayerMain      ("Terrain Main Layer ID", Float) = 0.0
        _LayerSteep     ("Terrain Steep Layer ID", Float) = 0.0
        _LayerPatch     ("Terrain Patch Layer ID", Float) = 0.0
        _TileNear       ("Near / Road A Tile Metres", Float) = 2.4
        _TileMain       ("Main / Road B Tile Metres", Float) = 2.4
        _TileSteep      ("Steep Tile Metres", Float) = 3.0
        _TilePatch      ("Patch Tile Metres", Float) = 2.4
        _TintNear       ("Near / Road A Tint", Color) = (0.55, 0.55, 0.55, 1)
        _TintMain       ("Main / Road B Tint", Color) = (0.55, 0.55, 0.55, 1)
        _TintSteep      ("Steep Layer Tint", Color) = (0.50, 0.46, 0.40, 1)
        _TintPatch      ("Patch Layer Tint", Color) = (0.55, 0.55, 0.55, 1)
        _DustColor      ("Road Dust / Verge Film Tint", Color) = (0.48, 0.41, 0.31, 1)
        _TintKeep       ("Vertex Colour Tint Keep", Range(0.0, 1.0)) = 0.35
        _NormalStrength ("Normal Strength", Range(0.0, 2.0)) = 1.0
        _MacroStrength  ("Macro Variation Strength", Range(0.0, 2.0)) = 1.0
        _WetResponse    ("Wetness Response", Range(0.0, 1.0)) = 1.0
        _SnowResponse   ("Snow Cover Response", Range(0.0, 1.0)) = 1.0
        _BaseWet        ("Base Surface Wetness", Range(0.0, 1.0)) = 0.0
        _CityNight      ("City Night Reflection", Range(0.0, 1.0)) = 0.0
        _SunGloss       ("Sun Shine", Range(0.0, 1.0)) = 1.0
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
            half  _GroundMode;
            float _LayerNear;
            float _LayerMain;
            float _LayerSteep;
            float _LayerPatch;
            float _TileNear;
            float _TileMain;
            float _TileSteep;
            float _TilePatch;
            half4 _TintNear;
            half4 _TintMain;
            half4 _TintSteep;
            half4 _TintPatch;
            half4 _DustColor;
            half  _TintKeep;
            half  _NormalStrength;
            half  _MacroStrength;
            half  _WetResponse;
            half  _SnowResponse;
            half  _BaseWet;
            half  _CityNight;
            half  _SunGloss;
        CBUFFER_END

        // Global weather, sky, slot map and puddle uniforms (outside UnityPerMaterial for SRP Batcher).
        float _CRWet;
        float _CRPuddle;
        float _CRRain;
        float _CRSnowCover;
        half4 _CRSkyTopColor;
        half4 _CRSkyHorizonColor;
        float _CRLayerSlot[64];

        float CRSlot(float id)
        {
            return _CRLayerSlot[(int)clamp(id + 0.5, 0.0, 63.0)];
        }
        ENDHLSL

        // =====================================================================
        //  UNIVERSAL FORWARD — real photographic roads & terrain for all worlds
        //  Balanced: <= 7 texture samples. Best (_CR_RICH): <= 10 samples.
        // =====================================================================
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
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

            TEXTURE2D_ARRAY(_CRRealColor);
            SAMPLER(sampler_CRRealColor);
            TEXTURE2D_ARRAY(_CRRealDetail);
            SAMPLER(sampler_CRRealDetail);
            TEXTURE2D(_CRRealSky);
            SAMPLER(sampler_CRRealSky);

            float  _CRRealSkyYaw;
            float4 _CRPuddles[8];
            float4 _CRPuddleHit[8];
            float  _CRPuddleCount;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                float4 uv0        : TEXCOORD0;
                float4 uv1        : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                half3  normalWS    : TEXCOORD1;
                half4  color       : TEXCOORD2;
                float4 uv0         : TEXCOORD3;
                float4 uv1         : TEXCOORD4;
                float4 slots       : TEXCOORD5; // vertex-resolved _CRLayerSlot slice indices
                half   fogFactor   : TEXCOORD6;
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD7;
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
                float ringDelta = dist - phase * 0.46;

                float envelope = exp(-ringDelta * ringDelta * 140.0) * smoothstep(0.0, 0.10, phase) * (1.0 - phase);
                float wave = cos(ringDelta * 48.0) * envelope;
                float2 dir = dVec / max(dist, 0.001);
                return dir * wave;
            }

            // Pinpoint crystalline micro-sparkle (<= 4 cm) on sunlit snow; zero texture lookups.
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

            // Cotangent frame from precomputed world-position and UV derivatives (API & handedness invariant).
            float3 ApplyCotangentNormal(float3 N, float3 dp1, float3 dp2, float2 duv1, float2 duv2, float3 mapN)
            {
                float det = duv1.x * duv2.y - duv1.y * duv2.x;
                if (abs(det) < 1e-10)
                    return N;

                float invSign = (det > 0.0) ? 1.0 : -1.0;
                float3 T = (dp1 * duv2.y - dp2 * duv1.y) * invSign;
                float3 B = (dp2 * duv1.x - dp1 * duv2.x) * invSign;

                T = T - N * dot(N, T);
                B = B - N * dot(N, B);

                float tLen = dot(T, T);
                float bLen = dot(B, B);
                if (tLen < 1e-10 || bLen < 1e-10)
                    return N;

                T *= rsqrt(tLen);
                B *= rsqrt(bLen);
                return normalize(T * mapN.x + B * mapN.y + N * mapN.z);
            }

            // Analytic tangent perturbation for terrain XZ top or dominant horizontal side axis (zero ddx/ddy seams).
            half3 ApplyAxisNormal(float3 N, float3 rawT, float3 rawB, float2 rawXY, float normScale)
            {
                float3 T = rawT - N * dot(N, rawT);
                float3 B = rawB - N * dot(N, rawB);
                T *= rsqrt(max(dot(T, T), 1e-6));
                B *= rsqrt(max(dot(B, B), 1e-6));
                float nZ = sqrt(saturate(1.0 - dot(rawXY, rawXY)));
                return half3(normalize(T * (rawXY.x * normScale) + B * (rawXY.y * normScale) + N * max(nZ, 0.08)));
            }

            half3 GetFogHazeColor()
            {
                return (_CRSkyHorizonColor.a > 0.5h) ? _CRSkyHorizonColor.rgb : (half3)unity_FogColor.rgb;
            }

            half3 GradeSkyForHorizon(half3 skyCol, float v)
            {
                half3 fogCol = GetFogHazeColor();
                half lowHaze = 1.0h - (half)smoothstep(0.0, 0.16666667, v);
                float invV = 1.0 - saturate(v);
                float invV2 = invV * invV;
                half highTail = (half)(invV2 * invV2 * 0.12);
                half hazeAmt = saturate(lowHaze + highTail * (1.0h - lowHaze));
                return lerp(skyCol, fogCol, hazeAmt);
            }

            half3 SampleRealSky(float3 dir)
            {
                float3 d = normalize(dir);
                float u = frac(atan2(d.x, d.z) * 0.159154943 + _CRRealSkyYaw);
                float v = saturate(asin(clamp(d.y, 0.0, 1.0)) * 0.636619772);
                half3 skyCol = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, float2(u, v), 0.0).rgb;
                return GradeSkyForHorizon(skyCol, v);
            }

            half3 SampleRealSkyPuddle(float3 dir)
            {
                float3 d = normalize(dir);
                float u = atan2(d.x, d.z) * 0.159154943 + _CRRealSkyYaw;
                float v = saturate(asin(clamp(d.y, 0.0, 1.0)) * 0.636619772);

            #if defined(_CR_RICH)
                float2 uvA = float2(frac(u + 0.005), saturate(v + 0.012));
                float2 uvB = float2(frac(u - 0.005), saturate(v - 0.012));
                half3 tapA = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, uvA, 0.0).rgb;
                half3 tapB = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, uvB, 0.0).rgb;
                half3 mirror = GradeSkyForHorizon((tapA + tapB) * 0.5h, v);
            #else
                half3 mirror = GradeSkyForHorizon(
                    SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, float2(frac(u), v), 1.0).rgb, v);
            #endif

                half3 horizonFill = GetFogHazeColor() * 0.72h;
                half elevBlend = (half)smoothstep(0.05, 0.18, v);
                return lerp(horizonFill, mirror * 0.85h, elevBlend);
            }

            // Global layer ID helpers matching REAL.md section 9.
            half IsIceLayer(int id)     { return (id == 49) ? 1.0h : 0.0h; }
            half IsSnowLayer(int id)    { return (id == 31 || id == 32) ? 1.0h : 0.0h; }
            half IsMudLayer(int id)     { return (id == 18) ? 1.0h : 0.0h; }
            half IsAsphaltLayer(int id) { return (id == 36 || id == 37 || id == 38 || id == 39) ? 1.0h : 0.0h; }
            half IsSoftRoadLayer(int id){ return (id == 19 || id == 20 || id == 22 || id == 23 || id == 52) ? 1.0h : 0.0h; }

            // Samples one terrain layer (color + detail, optional 1/7-scale macro breakup) with axis-projected UVs.
            void SampleTerrainLayer(
                int layerIndex,
                float slot,
                float3 posWS,
                float3 baseN,
                float distColorFade,
                float normScale,
                bool sampleMacro,
                half3 vertCol,
                out half3 outAlbedo,
                out half3 outNormal,
                out half outSmooth,
                out half outHeight,
                out int outGlobalId)
            {
                float tile = _TileMain;
                half3 layerTint = _TintMain.rgb;
                outGlobalId = (int)floor(_LayerMain + 0.5);
                bool isSteep = (layerIndex == 2);

                if (layerIndex == 0)
                {
                    tile = _TileNear;
                    layerTint = _TintNear.rgb;
                    outGlobalId = (int)floor(_LayerNear + 0.5);
                }
                else if (layerIndex == 2)
                {
                    tile = _TileSteep;
                    layerTint = _TintSteep.rgb;
                    outGlobalId = (int)floor(_LayerSteep + 0.5);
                }
                else if (layerIndex == 3)
                {
                    tile = _TilePatch;
                    layerTint = _TintPatch.rgb;
                    outGlobalId = (int)floor(_LayerPatch + 0.5);
                }

                half3 effTint = lerp(layerTint, vertCol, _TintKeep);
                outAlbedo = effTint;
                outNormal = half3(baseN);
                outSmooth = 0.18h;
                outHeight = 0.5h;

                if (slot < -0.5)
                    return;

                float invTile = 1.0 / max(tile, 0.1);
                float2 uv;
                float3 rawT;
                float3 rawB;

                if (isSteep)
                {
                    // Pick main horizontal axis per pixel (no full triplanar on mobile).
                    if (abs(baseN.x) > abs(baseN.z))
                    {
                        uv = posWS.zy * invTile;
                        rawT = float3(0.0, 0.0, 1.0);
                        rawB = float3(0.0, 1.0, 0.0);
                    }
                    else
                    {
                        uv = posWS.xy * invTile;
                        rawT = float3(1.0, 0.0, 0.0);
                        rawB = float3(0.0, 1.0, 0.0);
                    }
                }
                else
                {
                    uv = posWS.xz * invTile;
                    rawT = float3(1.0, 0.0, 0.0);
                    rawB = float3(0.0, 0.0, 1.0);
                }

                float s = max(0.0, floor(slot + 0.5));
                half3 photo = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, uv, s).rgb;

                if (sampleMacro)
                {
                    // Second sample at ~1/7 scale mixed into brightness to break up tiling.
                    half3 photoMacro = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, uv * 0.14285714, s).rgb;
                    half macroLuma = dot(photoMacro, half3(0.299h, 0.587h, 0.114h));
                    half brightMul = clamp(macroLuma * 2.7777778h, 0.72h, 1.32h);
                    photo = lerp(photo, photoMacro, 0.22h) * lerp(1.0h, brightMul, 0.38h);
                }

                half luma = dot(photo, half3(0.299h, 0.587h, 0.114h));
                outHeight = saturate((luma - 0.14h) * 2.2h);
                photo = lerp(photo, half3(0.36h, 0.36h, 0.36h), (half)distColorFade);
                outAlbedo = saturate(effTint * (photo * 2.7777778h));

                half3 detail = SAMPLE_TEXTURE2D_ARRAY(_CRRealDetail, sampler_CRRealDetail, uv, s).rgb;
                float2 rawXY = (float2)detail.rg * 2.0 - 1.0;
                outNormal = ApplyAxisNormal(baseN, rawT, rawB, rawXY, normScale);
                outSmooth = min(detail.b, 0.80h);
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
                output.uv0        = input.uv0;
                output.uv1        = input.uv1;
                output.fogFactor  = (half)ComputeFogFactor(posInputs.positionCS.z);

                // Resolve global layer ids to active Texture2DArray slices strictly in the vertex shader.
                if (_GroundMode < 0.5h)
                {
                    output.slots = float4(
                        input.uv0.z > 0.5 ? CRSlot(input.uv0.z) : -1.0,
                        input.uv1.x > 0.5 ? CRSlot(input.uv1.x) : -1.0,
                        -1.0,
                        -1.0);
                }
                else
                {
                    output.slots = float4(
                        _LayerNear  > 0.5 ? CRSlot(_LayerNear)  : -1.0,
                        _LayerMain  > 0.5 ? CRSlot(_LayerMain)  : -1.0,
                        _LayerSteep > 0.5 ? CRSlot(_LayerSteep) : -1.0,
                        _LayerPatch > 0.5 ? CRSlot(_LayerPatch) : -1.0);
                }

            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                output.shadowCoord = GetShadowCoord(posInputs);
            #endif

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Convert sRGB vertex colours to linear when rendering in Linear colour space.
            #if !defined(UNITY_COLORSPACE_GAMMA)
                half3 vc = saturate(input.color.rgb);
                half3 vertCol = vc * (vc * (vc * 0.305306011h + 0.682171111h) + 0.0125222878h);
            #else
                half3 vertCol = input.color.rgb;
            #endif

                half3 baseNormalWS = SafeNormalize(input.normalWS);
                bool terrainMode = (_GroundMode > 0.5h);

            #if defined(_CR_LIGHT)
                half3 lightAlbedo = terrainMode
                    ? lerp(_TintMain.rgb, vertCol, _TintKeep)
                    : (_TintNear.rgb * vertCol);
                Light lightSun = GetMainLight();
                half lightDiff = saturate(dot(baseNormalWS, lightSun.direction));
                half3 lightColor = lightAlbedo * (lightSun.color * lightDiff + SampleSH(baseNormalWS));
                lightColor = MixFog(lightColor, input.fogFactor);
                return half4(lightColor, 1.0h);
            #else
                float3 camDelta = _WorldSpaceCameraPos.xyz - input.positionWS;
                float camDist = length(camDelta);
                half3 viewDirWS = half3(GetWorldSpaceNormalizeViewDir(input.positionWS));

                // Distance contrast & normal fade matching SceneryReal (extended softly for far hills).
                float distColorFade = smoothstep(18.0, 36.0, camDist) * 0.20;
                if (terrainMode)
                    distColorFade += smoothstep(55.0, 140.0, camDist) * 0.12;
                float distNormFade = lerp(1.0, 0.55, smoothstep(12.0, 45.0, camDist));
                if (terrainMode)
                    distNormFade *= lerp(1.0, 0.45, smoothstep(55.0, 145.0, camDist));
                float normScale = (float)_NormalStrength * distNormFade;
            #if defined(_CR_RICH)
                normScale *= 1.20;
            #endif

                // Large multi-scale procedural noise for anti-tiling & natural variation.
                float2 wpXZ = input.positionWS.xz;
                float nLarge = ValueNoise2D(wpXZ * 0.024 + float2(7.3, 19.1));
                float nMacro = ValueNoise2D(wpXZ * 0.095 + float2(31.7, 11.3));
                float nMid   = ValueNoise2D(wpXZ * 0.48  + float2(19.3, 37.1));

                // Precompute road derivatives in uniform control flow for ApplyCotangentNormal.
                float3 dp1 = ddx(input.positionWS);
                float3 dp2 = ddy(input.positionWS);
                float2 duvA1 = ddx(input.uv0.xy);
                float2 duvA2 = ddy(input.uv0.xy);

                half3 albedo = _TintMain.rgb;
                half3 normalWS = baseNormalWS;
                half smoothness = 0.20h;
                half occ = 0.0h;
                half surfaceHeight = 0.5h;

                half iceMask = 0.0h;
                half snowSurfMask = 0.0h;
                half mudMask = 0.0h;
                half asphaltMask = 0.0h;
                half softRoadMask = 0.0h;
                half wheelTrack = 0.0h;
                half terrainPuddleMask = 0.0h;
                half terrainWetBoost = 0.0h;
                half terrainWetSuppress = 0.0h;
                half woodlandSunPatch = 0.0h;
                half3 terrainEmission = half3(0.0h, 0.0h, 0.0h);

                if (!terrainMode)
                {
                    // =================================================================
                    //  ROAD MODE (_GroundMode == 0)
                    //  UV0 = (u/tileA, v/tileA, layerA, dust)
                    //  UV1 = (layerB, shareB, wheelTrack, edge)
                    // =================================================================
                    float2 uvA = input.uv0.xy;
                    float tileRatio = _TileNear / max(_TileMain, 0.1);
                    float2 uvB = uvA * tileRatio;

                    int idA = (int)floor(input.uv0.z + 0.5);
                    int idB = (int)floor(input.uv1.x + 0.5);
                    float slotA = input.slots.x;
                    float slotB = input.slots.y;

                    half dust = saturate((half)input.uv0.w);
                    half shareB = saturate((half)input.uv1.y);
                    wheelTrack = saturate((half)input.uv1.z);
                    half edgeAmt = saturate((half)input.uv1.w);

                    half3 tintA = _TintNear.rgb * vertCol;
                    half3 tintB = _TintMain.rgb * vertCol;

                    half3 albA = tintA;
                    half3 normA = baseNormalWS;
                    half smA = 0.22h;
                    half hA = 0.5h;

                    UNITY_BRANCH
                    if (slotA > -0.5)
                    {
                        float sA = max(0.0, floor(slotA + 0.5));
                        half3 pA = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, uvA, sA).rgb;
                        // 1/7-scale macro sample breaks up tiling along long straights.
                        half3 pAMacro = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, uvA * 0.14285714, sA).rgb;
                        half macroLumaA = dot(pAMacro, half3(0.299h, 0.587h, 0.114h));
                        half bMulA = clamp(macroLumaA * 2.7777778h, 0.74h, 1.30h);
                        pA = lerp(pA, pAMacro, 0.20h) * lerp(1.0h, bMulA, 0.34h);

                        half lumaA = dot(pA, half3(0.299h, 0.587h, 0.114h));
                        hA = saturate((lumaA - 0.14h) * 2.2h);
                        pA = lerp(pA, half3(0.36h, 0.36h, 0.36h), (half)distColorFade);
                        albA = saturate(tintA * (pA * 2.7777778h));

                        half3 dA = SAMPLE_TEXTURE2D_ARRAY(_CRRealDetail, sampler_CRRealDetail, uvA, sA).rgb;
                        float2 xyA = (float2)dA.rg * 2.0 - 1.0;
                        float zA = sqrt(saturate(1.0 - dot(xyA, xyA)));
                        normA = half3(ApplyCotangentNormal((float3)baseNormalWS, dp1, dp2, duvA1, duvA2,
                            float3(xyA * normScale, max(zA, 0.08))));
                        smA = min(dA.b, 0.80h);
                    }

                    // Uneven verge creep breakup so B creeps organically into cracks and joints.
                    half shareBNoisy = saturate(shareB + (half)((nMid - 0.5) * 0.24 + (nMacro - 0.5) * 0.16) * smoothstep(0.0h, 0.18h, shareB));
                    half mixB = 0.0h;

                    albedo = albA;
                    normalWS = normA;
                    smoothness = smA;
                    surfaceHeight = hA;

                    UNITY_BRANCH
                    if (slotB > -0.5 && shareBNoisy > 0.01h)
                    {
                        float sB = max(0.0, floor(slotB + 0.5));
                        half3 pB = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, uvB, sB).rgb;
                    #if defined(_CR_RICH)
                        half3 pBMacro = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, uvB * 0.14285714, sB).rgb;
                        pB = lerp(pB, pBMacro, 0.22h);
                    #endif
                        half lumaB = dot(pB, half3(0.299h, 0.587h, 0.114h));
                        half hB = saturate((lumaB - 0.14h) * 2.2h);
                        pB = lerp(pB, half3(0.36h, 0.36h, 0.36h), (half)distColorFade);
                        half3 albB = saturate(tintB * (pB * 2.7777778h));

                        half3 dB = SAMPLE_TEXTURE2D_ARRAY(_CRRealDetail, sampler_CRRealDetail, uvB, sB).rgb;
                        float2 xyB = (float2)dB.rg * 2.0 - 1.0;
                        float zB = sqrt(saturate(1.0 - dot(xyB, xyB)));
                        half3 normB = half3(ApplyCotangentNormal((float3)baseNormalWS, dp1, dp2, duvA1 * tileRatio, duvA2 * tileRatio,
                            float3(xyB * normScale, max(zB, 0.08))));
                        half smB = min(dB.b, 0.80h);

                        // Height-based mix: lower crevices of A fill with B first.
                        float biasA = (float)hA + (1.0 - (float)shareBNoisy) * 1.15;
                        float biasB = (float)hB + (float)shareBNoisy * 1.15;
                        mixB = (half)smoothstep(-0.18, 0.18, biasB - biasA) * smoothstep(0.0h, 0.05h, shareBNoisy);

                        albedo = lerp(albA, albB, mixB);
                        normalWS = SafeNormalize(lerp(normA, normB, mixB));
                        smoothness = lerp(smA, smB, mixB);
                        surfaceHeight = lerp(hA, hB, mixB);
                    }

                    iceMask      = lerp(IsIceLayer(idA),      IsIceLayer(idB),      mixB);
                    snowSurfMask = lerp(IsSnowLayer(idA),     IsSnowLayer(idB),     mixB);
                    mudMask      = lerp(IsMudLayer(idA),      IsMudLayer(idB),      mixB);
                    asphaltMask  = lerp(IsAsphaltLayer(idA),  IsAsphaltLayer(idB),  mixB);
                    softRoadMask = lerp(IsSoftRoadLayer(idA), IsSoftRoadLayer(idB), mixB);

                    // Asphalt: worn polished wheel lines, resurfacing patches, tar-sealed cracks.
                    if (asphaltMask > 0.02h)
                    {
                        float fineFade = 1.0 - smoothstep(18.0, 62.0, camDist);
                        // Broad worn resurfacing patches.
                        float patchField = smoothstep(0.50, 0.78, nMacro * 0.7 + nLarge * 0.3);
                        albedo *= lerp(1.0h, 0.86h, (half)(patchField * 0.75 * (float)asphaltMask));
                        smoothness += (half)(patchField * 0.05) * asphaltMask;

                        // Tar-sealed cracks along noise contours.
                        float crackBand = 1.0 - smoothstep(0.0, 0.032, abs(nMid - 0.50));
                        float crackGate = smoothstep(0.46, 0.68, nMacro);
                        half crack = (half)(crackBand * crackGate * fineFade) * asphaltMask;
                        albedo *= lerp(1.0h, 0.48h, crack * 0.82h);
                        smoothness = lerp(smoothness, max(smoothness, 0.58h), crack * 0.75h);

                        // Worn, darker, slightly polished tyre lines.
                        half wornLine = wheelTrack * asphaltMask;
                        albedo *= lerp(1.0h, 0.83h, wornLine);
                        smoothness = min(smoothness + 0.15h * wornLine, 0.76h);
                    }

                    // Soft dirt / sand / gravel / biscuit: pressed wheel ruts, looser middle & sides.
                    if (softRoadMask > 0.02h)
                    {
                        half pressed = wheelTrack * softRoadMask;
                        albedo *= lerp(1.0h, 0.78h, pressed);
                        smoothness = min(smoothness + 0.09h * pressed, 0.42h);
                        normalWS = SafeNormalize(lerp(normalWS, baseNormalWS, pressed * 0.30h));
                    }

                    // Mud: wet and shiny in the pressed wheel tracks.
                    if (mudMask > 0.02h)
                    {
                        half mudTrack = saturate(wheelTrack * 1.15h + (half)(smoothstep(0.55, 0.82, nMacro) * 0.35)) * mudMask;
                        albedo *= lerp(1.0h, 0.54h, mudTrack);
                        smoothness = lerp(smoothness, max(smoothness, 0.84h), mudTrack);
                        normalWS = SafeNormalize(lerp(normalWS, baseNormalWS, mudTrack * 0.55h));
                    }

                    // Snow on road: packed blue-tinted tracks.
                    if (snowSurfMask > 0.02h)
                    {
                        half packedSnow = wheelTrack * snowSurfMask;
                        albedo = lerp(albedo, albedo * half3(0.84h, 0.91h, 1.00h), packedSnow * 0.52h);
                        smoothness = lerp(smoothness, max(smoothness, 0.46h), packedSnow);
                    }

                    // Edge dust / verge veil settling into low surface crevices first.
                    if (dust > 0.01h)
                    {
                        half dustSoft = saturate(dust * 0.92h + (half)((nMid - 0.5) * 0.18) * smoothstep(0.0h, 0.20h, dust));
                        half jointMask = (1.0h - surfaceHeight) * smoothstep(0.0h, 0.55h, dustSoft);
                        half filmMask = smoothstep(0.22h, 0.96h, dustSoft - surfaceHeight * 0.25h);
                        half dustVeil = min(saturate(max(jointMask * 0.65h, filmMask * 0.72h)), 0.72h);
                        albedo = lerp(albedo, _DustColor.rgb, dustVeil);
                        smoothness *= lerp(1.0h, 0.55h, dustVeil);
                    }

                    // Subtle edge darkening right along the kerb line.
                    occ = edgeAmt * 0.10h;

                    // Pine Hollow (DirtRoad/Leaves) & Croc Creek (Mud/Leaves): sparse warm sun patches
                    // breaking through the tree canopy onto the woodland road.
                    if (idB == 17 && (idA == 19 || idA == 18))
                    {
                        float pA = ValueNoise2D(wpXZ * 0.030 + float2(13.7, 5.1));
                        float pB = ValueNoise2D(wpXZ * 0.082 - float2(7.2, 21.4));
                        float dapple = smoothstep(0.58, 0.84, pA * 0.66 + pB * 0.34);
                        float leafGap = 0.65 + 0.35 * smoothstep(0.32, 0.74, nMid);
                        woodlandSunPatch = (half)(dapple * leafGap);
                    }
                }
                else
                {
                    // =================================================================
                    //  TERRAIN MODE (_GroundMode == 1)
                    //  UV0 = (nearRoad 0..1, patch 0..1, 0, shade 0..1)
                    // =================================================================
                    occ = saturate((half)input.uv0.w);

                    float slope = 1.0 - saturate((float)baseNormalWS.y);
                    float wSteep = (input.slots.z > -0.5)
                        ? smoothstep(0.14, 0.40, slope + (nMacro - 0.5) * 0.12)
                        : 0.0;
                    float wNear = (input.slots.x > -0.5)
                        ? saturate(input.uv0.x + (nMid - 0.5) * 0.16 * smoothstep(0.0, 0.25, input.uv0.x))
                        : 0.0;
                    float wPatch = (input.slots.w > -0.5)
                        ? saturate(input.uv0.y + (nMacro - 0.5) * 0.14 * smoothstep(0.0, 0.20, input.uv0.y))
                        : 0.0;

                    float flatPatch = wPatch;
                    float flatNear  = wNear * (1.0 - flatPatch * 0.55);
                    float flatMain  = max(0.0, 1.0 - flatNear - flatPatch);

                    float w0 = flatNear  * (1.0 - wSteep);
                    float w1 = flatMain  * (1.0 - wSteep);
                    float w2 = wSteep;
                    float w3 = flatPatch * (1.0 - wSteep * 0.85);
                    float wSum = max(w0 + w1 + w2 + w3, 1e-4);
                    w0 /= wSum; w1 /= wSum; w2 /= wSum; w3 /= wSum;

                    // Pick top 2 contributors (and optional 3rd on _CR_RICH) to keep sample count <= 7 Balanced / <= 10 Best.
                    float weights[4] = { w0, w1, w2, w3 };
                    float slotsArr[4] = { input.slots.x, input.slots.y, input.slots.z, input.slots.w };

                    int iPri = 0; float wPri = weights[0]; float sPri = slotsArr[0];
                    int iSec = -1; float wSec = -1.0; float sSec = -1.0;
                #if defined(_CR_RICH)
                    int iTer = -1; float wTer = -1.0; float sTer = -1.0;
                #endif

                    // Find primary (max weight) and secondary (next highest) with compile-time constant indexing only.
                    [unroll]
                    for (int k = 1; k < 4; k++)
                    {
                        if (weights[k] > wPri)
                        {
                        #if defined(_CR_RICH)
                            wTer = wSec; iTer = iSec; sTer = sSec;
                        #endif
                            wSec = wPri; iSec = iPri; sSec = sPri;
                            wPri = weights[k]; iPri = k; sPri = slotsArr[k];
                        }
                        else if (weights[k] > wSec)
                        {
                        #if defined(_CR_RICH)
                            wTer = wSec; iTer = iSec; sTer = sSec;
                        #endif
                            wSec = weights[k]; iSec = k; sSec = slotsArr[k];
                        }
                    #if defined(_CR_RICH)
                        else if (weights[k] > wTer)
                        {
                            wTer = weights[k]; iTer = k; sTer = slotsArr[k];
                        }
                    #endif
                    }

                    half3 alb0, nrm0; half sm0, h0; int gid0;
                    SampleTerrainLayer(iPri, sPri, input.positionWS, (float3)baseNormalWS,
                        distColorFade, normScale, true, vertCol,
                        alb0, nrm0, sm0, h0, gid0);

                    albedo = alb0;
                    normalWS = nrm0;
                    smoothness = sm0;
                    surfaceHeight = h0;

                    iceMask      = IsIceLayer(gid0);
                    snowSurfMask = IsSnowLayer(gid0);
                    mudMask      = IsMudLayer(gid0);
                    asphaltMask  = IsAsphaltLayer(gid0);

                    // Blend secondary layer using height-based mixing from photo brightness.
                    float pairSum = max(wPri + max(wSec, 0.0), 1e-4);
                    float secNorm = saturate(wSec / pairSum);

                    UNITY_BRANCH
                    if (secNorm > 0.025 && iSec >= 0 && iSec != iPri)
                    {
                        half3 alb1, nrm1; half sm1, h1; int gid1;
                        bool macroSec = false;
                    #if defined(_CR_RICH)
                        macroSec = true;
                    #endif
                        SampleTerrainLayer(iSec, sSec, input.positionWS, (float3)baseNormalWS,
                            distColorFade, normScale, macroSec, vertCol,
                            alb1, nrm1, sm1, h1, gid1);

                        float b0 = (float)h0 + (1.0 - secNorm) * 1.15;
                        float b1 = (float)h1 + secNorm * 1.15;
                        half mix1 = (half)smoothstep(-0.20, 0.20, b1 - b0) * (half)smoothstep(0.025, 0.09, secNorm);

                        albedo = lerp(albedo, alb1, mix1);
                        normalWS = SafeNormalize(lerp(normalWS, nrm1, mix1));
                        smoothness = lerp(smoothness, sm1, mix1);
                        surfaceHeight = lerp(surfaceHeight, h1, mix1);

                        iceMask      = lerp(iceMask,      IsIceLayer(gid1),     mix1);
                        snowSurfMask = lerp(snowSurfMask, IsSnowLayer(gid1),    mix1);
                        mudMask      = lerp(mudMask,      IsMudLayer(gid1),     mix1);
                        asphaltMask  = lerp(asphaltMask,  IsAsphaltLayer(gid1), mix1);
                    }

                #if defined(_CR_RICH)
                    UNITY_BRANCH
                    if (wTer > 0.08 && iTer >= 0 && iTer != iPri && iTer != iSec)
                    {
                        half3 alb2, nrm2; half sm2, h2; int gid2;
                        SampleTerrainLayer(iTer, sTer, input.positionWS, (float3)baseNormalWS,
                            distColorFade, normScale, false, vertCol,
                            alb2, nrm2, sm2, h2, gid2);

                        float bCur = (float)surfaceHeight + (1.0 - wTer) * 1.10;
                        float b2   = (float)h2 + wTer * 1.10;
                        half mix2 = (half)smoothstep(-0.18, 0.18, b2 - bCur) * (half)smoothstep(0.08, 0.20, wTer);

                        albedo = lerp(albedo, alb2, mix2);
                        normalWS = SafeNormalize(lerp(normalWS, nrm2, mix2));
                        smoothness = lerp(smoothness, sm2, mix2);
                        surfaceHeight = lerp(surfaceHeight, h2, mix2);

                        iceMask      = lerp(iceMask,      IsIceLayer(gid2),     mix2);
                        snowSurfMask = lerp(snowSurfMask, IsSnowLayer(gid2),    mix2);
                        mudMask      = lerp(mudMask,      IsMudLayer(gid2),     mix2);
                        asphaltMask  = lerp(asphaltMask,  IsAsphaltLayer(gid2), mix2);
                    }
                #endif

                    // Mud on terrain: damp glossy sheen in low/wet noise pockets.
                    if (mudMask > 0.02h)
                    {
                        half mudGloss = (half)smoothstep(0.42, 0.78, nMacro) * mudMask;
                        albedo *= lerp(1.0h, 0.68h, mudGloss);
                        smoothness = lerp(smoothness, max(smoothness, 0.72h), mudGloss);
                    }

                    // =================================================================
                    //  PER-WORLD PROCEDURAL TERRAIN DETAIL (zero extra texture taps)
                    //  Unique (_LayerNear, _LayerMain) signatures from RealRoad.cs:
                    //    RobotFactory (37, 39), NeonCity (6, 39), Mine (21, 20), Volcano (30, 21)
                    // =================================================================
                    int idNear = (int)floor(_LayerNear + 0.5);
                    int idMain = (int)floor(_LayerMain + 0.5);

                    if (idNear == 37 && idMain == 39)
                    {
                        // RobotFactory & Steel Yard: 5 m concrete slabs & expansion joints,
                        // large industrial oil/rust stains, roadside wet patches & puddles, weeds in joints.
                        float flatUp = smoothstep(0.72, 0.94, (float)baseNormalWS.y);
                        float2 slabP = wpXZ * 0.20; // 5 m concrete pads
                        float2 slabId = floor(slabP);
                        float2 slabLoc = frac(slabP);
                        float dEdgeX = min(slabLoc.x, 1.0 - slabLoc.x) * 5.0;
                        float dEdgeZ = min(slabLoc.y, 1.0 - slabLoc.y) * 5.0;
                        float edgeDistM = min(dEdgeX, dEdgeZ);

                        float slabRnd = Hash21(slabId + float2(3.7, 11.3));
                        float slabWarm = Hash21(slabId + float2(19.1, 7.9));
                        half slabTone = (half)(0.84 + 0.28 * slabRnd);
                        half3 slabTint = lerp(half3(0.95h, 0.97h, 1.02h), half3(1.04h, 1.01h, 0.95h), (half)slabWarm);
                        albedo = saturate(albedo * slabTint * slabTone);

                        // Large stains across yard and far terrain (oil/soot blotches + rusty runoff).
                        float stainField = ValueNoise2D(wpXZ * 0.042 + float2(41.2, 13.7)) * 0.58 + nLarge * 0.42;
                        float oilStain = smoothstep(0.50, 0.80, stainField);
                        float rustField = ValueNoise2D(wpXZ * 0.068 + float2(7.4, 53.1)) * 0.65 + nMacro * 0.35;
                        float rustStain = smoothstep(0.58, 0.84, rustField) * (1.0 - oilStain * 0.5);
                        albedo *= lerp(half3(1.0h, 1.0h, 1.0h), half3(0.50h, 0.49h, 0.47h), (half)(oilStain * 0.78));
                        albedo *= lerp(half3(1.0h, 1.0h, 1.0h), half3(0.84h, 0.62h, 0.44h), (half)(rustStain * 0.55));
                        smoothness = lerp(smoothness, max(smoothness, 0.50h), (half)(oilStain * 0.65 * flatUp));

                        // Crisp 5 m concrete slab expansion joints + subtle bevel normal tilt.
                        float jointFade = (1.0 - smoothstep(45.0, 145.0, camDist)) * flatUp;
                        float jointW = lerp(0.085, 0.19, smoothstep(14.0, 95.0, camDist));
                        float jointMask = (1.0 - smoothstep(0.015, jointW, edgeDistM)) * jointFade;
                        albedo *= lerp(1.0h, 0.36h, (half)jointMask);
                        occ = max(occ, (half)(jointMask * 0.38));

                        float bevelMask = (1.0 - smoothstep(0.02, jointW * 1.9, edgeDistM)) * (1.0 - jointMask * 0.5) * jointFade;
                        float2 jointGrad = (dEdgeX < dEdgeZ)
                            ? float2((slabLoc.x < 0.5 ? -1.0 : 1.0), 0.0)
                            : float2(0.0, (slabLoc.y < 0.5 ? -1.0 : 1.0));
                        normalWS = SafeNormalize(normalWS + half3((half)(jointGrad.x * bevelMask * 0.24), 0.0h, (half)(jointGrad.y * bevelMask * 0.24)));

                        // Dusty muted olive weeds sprouting unevenly inside the concrete slab joints.
                        float weedNoise = ValueNoise2D(wpXZ * 0.58 + float2(5.1, 14.3)) * 0.60
                                        + ValueNoise2D(wpXZ * 2.10 + float2(21.4, 3.7)) * 0.40;
                        float weedFade = (1.0 - smoothstep(28.0, 92.0, camDist)) * flatUp;
                        float weedMask = (1.0 - smoothstep(0.025, 0.26, edgeDistM)) * smoothstep(0.50, 0.78, weedNoise) * weedFade;
                        half3 weedCol = lerp(half3(0.11h, 0.16h, 0.055h), half3(0.19h, 0.19h, 0.08h), (half)nMid);
                        albedo = lerp(albedo, weedCol, (half)(weedMask * 0.85));
                        smoothness = lerp(smoothness, 0.08h, (half)weedMask);

                        // Wet dark concrete patches & standing puddles beside the road and in flat yard pockets.
                        float besideRoad = saturate(input.uv0.x * 1.40 + 0.22);
                        float wetNoise = ValueNoise2D(wpXZ * 0.13 + float2(11.3, 29.7)) * 0.64 + nMid * 0.36;
                        half dampPatch = (half)(smoothstep(0.46, 0.68, wetNoise + input.uv0.x * 0.12) * flatUp * besideRoad);
                        albedo *= lerp(1.0h, 0.56h, dampPatch);
                        smoothness = lerp(smoothness, max(smoothness, 0.74h), dampPatch);
                        terrainWetBoost = max(terrainWetBoost, dampPatch * 0.85h);

                        half yardPuddle = (half)(smoothstep(0.65, 0.77, wetNoise + input.uv0.x * 0.16) * flatUp * (1.0 - weedMask));
                        if (yardPuddle > 0.01h)
                        {
                            albedo *= lerp(1.0h, 0.38h, yardPuddle);
                            smoothness = lerp(smoothness, 0.94h, yardPuddle);
                            normalWS = SafeNormalize(lerp(normalWS, baseNormalWS, yardPuddle * 0.88h));
                            terrainPuddleMask = max(terrainPuddleMask, yardPuddle);
                        }
                    }
                    else if (idNear == 6 && idMain == 39)
                    {
                        // NeonCity: replace flat lilac pavement with dark wet urban paving slabs,
                        // kerb stones along the roadside edge, and glossy dark mirror wet patches.
                        float flatUp = smoothstep(0.70, 0.94, (float)baseNormalWS.y);

                        // Pull lilac/purple cast down into dark rain-soaked charcoal-granite pavement.
                        half cityLuma = dot(albedo, half3(0.299h, 0.587h, 0.114h));
                        half3 slateStone = half3(cityLuma * 0.94h, cityLuma * 0.96h, cityLuma * 1.02h) * 0.54h;
                        albedo = lerp(albedo, slateStone, 0.86h);

                        // Staggered 1.2 m urban paving flagstones with per-slab tone & crisp dark mortar joints.
                        float2 paveP = wpXZ * 0.8333333;
                        paveP.x += frac(floor(paveP.y) * 0.5);
                        float2 pCell = floor(paveP);
                        float2 pLoc = frac(paveP);
                        float pEdgeX = min(pLoc.x, 1.0 - pLoc.x) * 1.2;
                        float pEdgeZ = min(pLoc.y, 1.0 - pLoc.y) * 1.2;
                        float pEdgeM = min(pEdgeX, pEdgeZ);

                        float slabFade = (1.0 - smoothstep(26.0, 96.0, camDist)) * flatUp;
                        float pRnd = Hash21(pCell + float2(9.1, 21.7));
                        albedo *= (half)lerp(1.0, 0.78 + 0.38 * pRnd, slabFade * 0.90);

                        float pJointW = lerp(0.034, 0.085, smoothstep(10.0, 62.0, camDist));
                        float pJoint = (1.0 - smoothstep(0.008, pJointW, pEdgeM)) * slabFade;
                        albedo *= lerp(1.0h, 0.30h, (half)pJoint);
                        occ = max(occ, (half)(pJoint * 0.34));

                        float pBevel = (1.0 - smoothstep(0.01, pJointW * 2.0, pEdgeM)) * slabFade;
                        float2 pGrad = (pEdgeX < pEdgeZ)
                            ? float2((pLoc.x < 0.5 ? -1.0 : 1.0), 0.0)
                            : float2(0.0, (pLoc.y < 0.5 ? -1.0 : 1.0));
                        normalWS = SafeNormalize(normalWS + half3((half)(pGrad.x * pBevel * 0.24), 0.0h, (half)(pGrad.y * pBevel * 0.24)));

                        // Segmented granite kerb-stone coping border right beside the road (input.uv0.x near 1).
                        float kerbZone = smoothstep(0.76, 0.84, input.uv0.x) * (1.0 - smoothstep(0.95, 0.995, input.uv0.x)) * flatUp;
                        if (kerbZone > 0.01)
                        {
                            float kSeq = (wpXZ.x + wpXZ.y) * 1.11; // ~0.9 m granite kerb blocks
                            float kBlockRnd = Hash21(float2(floor(kSeq), 17.3));
                            float kLoc = frac(kSeq);
                            float kGap = 1.0 - smoothstep(0.012, 0.055, min(kLoc, 1.0 - kLoc));
                            float kShadow = 1.0 - smoothstep(0.0, 0.045, abs(input.uv0.x - 0.81));
                            half3 kerbCol = half3(0.18h, 0.19h, 0.21h) * (half)(0.84 + 0.30 * kBlockRnd);
                            albedo = lerp(albedo, kerbCol, (half)(kerbZone * 0.82));
                            albedo *= lerp(1.0h, 0.34h, (half)(max(kGap * kerbZone, kShadow * flatUp) * slabFade));
                            smoothness = lerp(smoothness, 0.36h, (half)(kerbZone * 0.5));
                        }

                        // Wet glossy pavement patches & puddles: dark charcoal where unlit, mirror only in wet pools.
                        float cityWetN = ValueNoise2D(wpXZ * 0.19 + float2(7.7, 19.3)) * 0.62 + nMid * 0.38;
                        half wetPatch = (half)(smoothstep(0.46, 0.70, cityWetN) * flatUp);
                        albedo *= lerp(1.0h, 0.50h, wetPatch);
                        smoothness = lerp(min(smoothness, 0.42h), 0.86h, wetPatch);
                        terrainWetBoost = max(terrainWetBoost, wetPatch * 0.85h);
                        terrainWetSuppress = (1.0h - wetPatch) * 0.65h;

                        half cityPuddle = (half)(smoothstep(0.64, 0.78, cityWetN) * flatUp * (1.0 - kerbZone * 0.75));
                        if (cityPuddle > 0.01h)
                        {
                            albedo *= lerp(1.0h, 0.34h, cityPuddle);
                            smoothness = lerp(smoothness, 0.95h, cityPuddle);
                            normalWS = SafeNormalize(lerp(normalWS, baseNormalWS, cityPuddle * 0.90h));
                            terrainPuddleMask = max(terrainPuddleMask, cityPuddle);
                        }
                    }
                    else if (idNear == 21 && idMain == 20)
                    {
                        // Mine: replace smooth blue snow-hill look with rugged dark brown-grey
                        // broken cavern rock and coarse gravel.
                        half poolMask = saturate((vertCol.g - vertCol.r) * 3.5h);
                        half mLuma = dot(albedo, half3(0.299h, 0.587h, 0.114h));
                        half3 brownGrey = half3(mLuma * 1.08h, mLuma * 0.95h, mLuma * 0.78h) * 0.86h;
                        half3 ochreSeam = half3(mLuma * 1.24h, mLuma * 0.88h, mLuma * 0.62h) * 0.82h;
                        half seamMask = (half)smoothstep(0.56, 0.82, nLarge);
                        half3 mineRock = lerp(brownGrey, ochreSeam, seamMask * 0.42h);
                        albedo = lerp(mineRock, albedo, poolMask * 0.55h);

                        // Angular fractured rock facets + crushed gravel near the road.
                        float3 rockP = input.positionWS;
                        float fA = abs(ValueNoise2D(rockP.xz * 0.38 + float2(rockP.y * 0.48, 3.1)) * 2.0 - 1.0);
                        float fB = abs(ValueNoise2D(rockP.xz * 1.12 - float2(7.3, rockP.y * 0.62)) * 2.0 - 1.0);
                        float facet = saturate(fA * 0.58 + fB * 0.42);
                        float gritFade = 1.0 - smoothstep(14.0, 56.0, camDist);
                        float gravel = ValueNoise2D(wpXZ * 3.6 + float2(13.1, 29.4));

                        float crevice = 1.0 - smoothstep(0.05, 0.34, min(fA, fB));
                        albedo *= (half)(0.64 + 0.52 * facet);
                        albedo *= (half)lerp(1.0, 0.78 + 0.42 * gravel, gritFade * (0.40 + 0.60 * input.uv0.x));
                        albedo *= lerp(1.0h, 0.55h, (half)(crevice * 0.70));
                        occ = max(occ, (half)(crevice * 0.32));

                        // Perturb normals sharply so rolling cavern hills break into jagged stone faces.
                        float nxRock = (ValueNoise2D(rockP.xz * 0.72 + float2(19.7, rockP.y * 0.5)) - 0.5);
                        float nzRock = (ValueNoise2D(rockP.xz * 0.72 + float2(-11.3, rockP.y * 0.5 + 8.4)) - 0.5);
                        float rockBumpScale = lerp(0.58, 0.24, smoothstep(20.0, 85.0, camDist));
                        normalWS = SafeNormalize(normalWS + half3((half)(nxRock * rockBumpScale), 0.0h, (half)(nzRock * rockBumpScale)));

                        // Keep broken dry rock & gravel matte so hills never glint like wet blue snow;
                        // allow faint dampness only inside deep low stone crevices.
                        smoothness = min(smoothness, lerp(0.18h, 0.34h, (half)crevice));
                        terrainWetSuppress = (1.0h - (half)(crevice * 0.65)) * (1.0h - poolMask);
                    }
                    else if (idNear == 30 && idMain == 21)
                    {
                        // Volcano: cooled ropy lava crust with folds, matte volcanic ash in hollows,
                        // and thin glowing molten cracks strictly in the lowest places (never on the road).
                        half lavaRockMask = 1.0h - smoothstep(0.15h, 0.55h, (half)input.uv0.y);
                        if (lavaRockMask > 0.01h)
                        {
                            float foldFade = 1.0 - smoothstep(32.0, 125.0, camDist);
                            // Broken plates of cooled crust: two noises give the lumps, their middle lines the seams.
                            float2 crustP = wpXZ * 0.42 + float2(nMacro * 3.4, nLarge * 4.1);
                            float crustA = ValueNoise2D(crustP);
                            float crustB = ValueNoise2D(crustP * 2.7 + float2(13.1, 4.7));
                            float seam = max(1.0 - smoothstep(0.010, 0.060, abs(crustA - 0.5)),
                                             (1.0 - smoothstep(0.008, 0.050, abs(crustB - 0.5))) * 0.65) * foldFade;
                            float foldRidge = saturate(crustA * 0.55 + crustB * 0.60);

                            half3 crustCol = albedo * (half)(lerp(0.52, 0.86, foldRidge) * (1.0 - 0.58 * seam));
                            albedo = lerp(albedo, crustCol, lavaRockMask * 0.92h);
                            smoothness = lerp(smoothness, lerp(0.10h, 0.28h, (half)(foldRidge * foldFade)), lavaRockMask);

                            float2 crustTilt = float2(crustA - 0.5, crustB - 0.5) * (0.42 * foldFade * (float)lavaRockMask);
                            normalWS = SafeNormalize(normalWS + half3((half)crustTilt.x, 0.0h, (half)crustTilt.y));

                            // Matte dusty volcanic ash settling into low fold creases & flat hollows.
                            float flatHollow = smoothstep(0.66, 0.94, (float)baseNormalWS.y);
                            float ashAmt = saturate(((1.0 - foldRidge) * 0.68 * smoothstep(0.32, 0.72, 1.0 - nMacro)
                                                   + smoothstep(0.56, 0.84, 1.0 - nLarge) * 0.58) * flatHollow);
                            half3 ashCol = half3(0.24h, 0.22h, 0.21h) * (half)(0.88 + 0.22 * nMid);
                            albedo = lerp(albedo, ashCol, (half)ashAmt * lavaRockMask * 0.78h);
                            smoothness = lerp(smoothness, 0.07h, (half)ashAmt * lavaRockMask);

                            // Thin glowing cracks: emission ONLY in lowest places (carved lava basins &
                            // low off-road floor hollows), strictly excluded from road shoulder & ridges.
                            half lavaBasinHeat = saturate((vertCol.r - max(vertCol.g, vertCol.b)) * 4.5h);
                            float offRoadSafe = 1.0 - smoothstep(0.20, 0.55, input.uv0.x * (1.0 - (float)lavaBasinHeat));
                            float lowBasin = smoothstep(0.86, 0.98, (float)baseNormalWS.y)
                                           * smoothstep(0.64, 0.86, 1.0 - nLarge) * offRoadSafe;
                            float lowestGate = saturate(max((float)lavaBasinHeat * 1.15, lowBasin * 0.90))
                                             * (float)lavaRockMask * offRoadSafe;

                            if (lowestGate > 0.01)
                            {
                                float2 cWarp = wpXZ * 0.34 + float2(nMacro * 2.1 - 1.05, nMid * 0.82 - 0.41);
                                float cA = abs(ValueNoise2D(cWarp) - 0.5);
                                float cB = abs(ValueNoise2D(cWarp * 1.73 + float2(19.4, 7.2)) - 0.5);
                                float cW = lerp(0.018, 0.044, smoothstep(16.0, 82.0, camDist));
                                float crackThin = max(1.0 - smoothstep(0.004, cW, cA),
                                                     (1.0 - smoothstep(0.004, cW * 0.75, cB)) * 0.70);
                                float crackCluster = smoothstep(0.34, 0.76, nMid * 0.5 + ValueNoise2D(wpXZ * 0.19 + float2(3.7, 29.1)) * 0.5);
                                float crackDistFade = 1.0 - smoothstep(52.0, 145.0, camDist);
                                float glowMask = crackThin * crackCluster * lowestGate * crackDistFade;

                                if (glowMask > 0.005)
                                {
                                    float pulse = 0.88 + 0.12 * sin(_Time.y * 1.65 + nMacro * 6.283);
                                    half3 moltenCol = lerp(half3(2.35h, 0.30h, 0.02h), half3(4.10h, 1.30h, 0.15h), (half)smoothstep(0.45, 0.92, glowMask));
                                    terrainEmission = moltenCol * (half)(glowMask * pulse);
                                    albedo += half3(0.14h, 0.03h, 0.004h) * (half)(glowMask * 0.5);
                                }
                            }
                        }
                    }
                    else if (idNear == 53 && idMain == 51)
                    {
                        // Candy land levels: pale pink & white icing sugar with soft swirls,
                        // mint icing patches and dark chocolate shavings (never beige desert sand).
                        // Keep dark chocolate riverbanks and steep chocolate cliff faces intact.
                        half vLuma = dot(vertCol, half3(0.299h, 0.587h, 0.114h));
                        half chocoBankMask = 1.0h - smoothstep(0.06h, 0.19h, vLuma);
                        half icingArea = (half)smoothstep(0.64, 0.88, (float)baseNormalWS.y) * (1.0h - chocoBankMask);

                        if (icingArea > 0.01h)
                        {
                            // Preserve tactile sugar-grain micro detail from the sampled photo.
                            half grainLuma = dot(albedo, half3(0.299h, 0.587h, 0.114h));
                            half sugarGrain = clamp(grainLuma * 2.15h, 0.84h, 1.18h);

                            // Soft domain-warped icing sugar swirls (white frosting + pale strawberry pink).
                            float2 swP = wpXZ * 0.075;
                            float swA = ValueNoise2D(swP + float2(3.1, 7.7));
                            float swB = ValueNoise2D(swP * 1.80 + float2(swA * 2.3, -swA * 2.0));
                            float swPhase = (swP.x * 1.35 + swP.y * 1.10) * 3.1 + swB * 5.2;
                            float swWave = sin(swPhase) * 0.5 + 0.5;
                            float swSlope = cos(swPhase);

                            half3 icingWhite = half3(0.79h, 0.76h, 0.75h);
                            half3 icingPink  = half3(0.76h, 0.46h, 0.56h);
                            half3 icingMint  = half3(0.45h, 0.72h, 0.59h);

                            half pinkSwirl = (half)smoothstep(0.20, 0.80, swWave * 0.64 + nLarge * 0.36);
                            half3 icingCol = lerp(icingWhite, icingPink, pinkSwirl);

                            // Soft mint icing patches nestled across the frosting hills.
                            float mintField = ValueNoise2D(wpXZ * 0.028 + float2(29.4, 17.8)) * 0.68 + nMacro * 0.32;
                            half mintMask = (half)smoothstep(0.58, 0.77, mintField);
                            icingCol = lerp(icingCol, icingMint, mintMask * 0.80h);

                            // Gentle piping-swirl normal contour & satin glazed icing sheen.
                            float swirlFade = 1.0 - smoothstep(26.0, 95.0, camDist);
                            normalWS = SafeNormalize(normalWS + half3((half)(swSlope * 0.14 * swirlFade), 0.0h, (half)(-swSlope * 0.10 * swirlFade)) * icingArea);
                            albedo = lerp(albedo, saturate(icingCol * sugarGrain), icingArea * 0.92h);
                            smoothness = lerp(smoothness, lerp(0.32h, 0.50h, pinkSwirl), icingArea);

                            // Scattered curled dark chocolate shavings dusted over the icing.
                            float shavFade = (1.0 - smoothstep(14.0, 56.0, camDist)) * (float)icingArea;
                            if (shavFade > 0.01)
                            {
                                float2 sg = wpXZ * 2.35;
                                float2 sId = floor(sg);
                                float2 sLoc = frac(sg) - 0.5;
                                float2 sRnd = Hash22(sId + float2(11.7, 43.1));
                                float sExist = step(0.72, Hash21(sId + float2(3.9, 17.3)));
                                float sCluster = smoothstep(0.32, 0.74, nMacro * 0.65 + nMid * 0.35);

                                if (sExist > 0.5 && sCluster > 0.05)
                                {
                                    float2 sOff = sLoc - (sRnd - 0.5) * 0.42;
                                    float ang = sRnd.x * 6.28318;
                                    float ca = cos(ang);
                                    float sa = sin(ang);
                                    float rx = sOff.x * ca - sOff.y * sa;
                                    float ry = sOff.x * sa + sOff.y * ca;
                                    // Elongated thin curled flake shape (never round balls/dots).
                                    float curl = ry - rx * rx * 1.4;
                                    float flakeDist = length(float2(rx * 2.4, curl * 7.2));
                                    half shavMask = (half)((1.0 - smoothstep(0.32, 0.55, flakeDist)) * sCluster * shavFade);
                                    half3 cocoaCol = lerp(half3(0.085h, 0.038h, 0.018h), half3(0.145h, 0.070h, 0.035h), (half)sRnd.y);
                                    albedo = lerp(albedo, cocoaCol, shavMask * 0.92h);
                                    smoothness = lerp(smoothness, 0.58h, shavMask);
                                }
                            }
                        }
                    }
                }

                // =====================================================================
                //  SPECIAL MATERIAL RESPONSES: ICE DEPTH, SNOW SPARKLE, LARGE NOISE
                // =====================================================================
                if (iceMask > 0.01h)
                {
                    // Smooth glacial ice with parallax-shifted dark blue interior depth & fine scratches.
                    float2 depthUV = wpXZ - (float2)viewDirWS.xz * 0.38;
                    float depthN = ValueNoise2D(depthUV * 0.16 + float2(4.2, 18.7));
                    half depthFactor = (half)saturate(depthN * 0.65 + nMacro * 0.35);
                    half3 deepIce = half3(0.11h, 0.29h, 0.50h);
                    albedo = lerp(albedo, lerp(deepIce, albedo * half3(0.76h, 0.92h, 1.06h), 0.42h), iceMask * (0.45h + 0.40h * depthFactor));

                    float fineFadeIce = 1.0 - smoothstep(14.0, 52.0, camDist);
                    float scratchWave = sin(dot(wpXZ, float2(1.35, 0.40)) * 2.1 + nMid * 6.0);
                    half scratch = (half)((1.0 - smoothstep(0.0, 0.08, abs(scratchWave))) * smoothstep(0.35, 0.80, nMacro) * fineFadeIce) * iceMask;
                    albedo = lerp(albedo, half3(0.84h, 0.93h, 0.99h), scratch * 0.46h);

                    smoothness = lerp(smoothness, max(smoothness, 0.88h), iceMask * (1.0h - scratch * 0.65h));
                    normalWS = SafeNormalize(lerp(normalWS, baseNormalWS, iceMask * 0.55h));
                }

                // Large-scale world noise breaks up any remaining periodicity across wide flats & hills.
                if (_MacroStrength > 0.001h)
                {
                    float mBright = ((nLarge * 0.55 + nMacro * 0.45) * 2.0 - 1.0) * 0.11 * (float)_MacroStrength;
                    float mTemp = (nLarge - nMid) * 0.045 * (float)_MacroStrength;
                    half3 macroTint = half3(
                        (half)(1.0 + mBright + mTemp),
                        (half)(1.0 + mBright + mTemp * 0.2),
                        (half)(1.0 + mBright - mTemp));
                    albedo = saturate(albedo * macroTint);
                }

                // =====================================================================
                //  ROAD PUDDLES FROM _CRPuddles[8] (exact match with SceneryReal)
                // =====================================================================
                half roadPuddleMask = 0.0h;
                half roadWetRing = 0.0h;
                float2 splashWaveGrad = float2(0.0, 0.0);

                if (!terrainMode)
                {
                    int pCount = min((int)(_CRPuddleCount + 0.5), 8);
                    if (pCount > 0)
                    {
                        float nEdgeA = ValueNoise2D(wpXZ * 0.48 + float2(4.7, 9.2)) - 0.5;
                        float nEdgeB = ValueNoise2D(wpXZ * 1.65 + float2(17.1, 23.4)) - 0.5;
                        float edgeNoise = nEdgeA * 1.15 + nEdgeB * 0.45;
                        float heightBias = ((float)surfaceHeight - 0.28) * 1.15;

                        for (int i = 0; i < pCount; i++)
                        {
                            float4 pd = _CRPuddles[i];
                            float r = pd.w;
                            float2 dVec = wpXZ - pd.xz;
                            float distSq = dot(dVec, dVec);
                            float outerR = r + 1.45;
                            if (distSq > outerR * outerR || abs(input.positionWS.y - pd.y) > 2.5)
                                continue;

                            float dist = sqrt(distSq);
                            float noisyR = max(0.25, r + edgeNoise * min(r * 0.52, 1.15));

                            float waterEdge = noisyR - dist - heightBias;
                            half pMask = (half)smoothstep(-0.26, 0.34, waterEdge);
                            roadPuddleMask = max(roadPuddleMask, pMask);

                            float ringEdge = (noisyR + 0.65) - dist - heightBias * 0.45;
                            half wRing = (half)smoothstep(-0.22, 0.48, ringEdge);
                            roadWetRing = max(roadWetRing, wRing);

                            float4 hit = _CRPuddleHit[i];
                            if (hit.y > 0.005 && hit.x >= 0.0 && hit.x < 1.6 && pMask > 0.01h)
                            {
                                float age = hit.x;
                                float fade = 1.0 - age * 0.625;
                                fade = fade * fade * hit.y;
                                float ringR = 0.25 + age * 2.6;
                                float delta = dist - ringR;
                                float env = exp(-delta * delta * 5.5) * fade;
                                float wave = cos(delta * 16.0) * env;
                                float2 dir = dVec / max(dist, 0.02);
                                splashWaveGrad += dir * (wave * 0.14);
                            }
                        }
                    }

                    half wetRingOnly = roadWetRing * (1.0h - roadPuddleMask);
                    if (wetRingOnly > 0.005h)
                    {
                        albedo *= lerp(1.0h, 0.56h, wetRingOnly);
                        smoothness = lerp(smoothness, max(smoothness, 0.64h), wetRingOnly);
                    }

                    if (roadPuddleMask > 0.005h)
                    {
                        albedo *= lerp(1.0h, 0.35h, roadPuddleMask);
                        float t = _Time.y;
                        float w1 = sin(wpXZ.x * 3.1 + wpXZ.y * 2.1 + t * 0.95);
                        float w2 = cos(wpXZ.x * 2.5 - wpXZ.y * 3.5 - t * 0.78);
                        float2 rippleXZ = float2(w1 * 0.0022 + w2 * 0.0018, w2 * 0.0022 - w1 * 0.0018) + splashWaveGrad;
                        half3 waterNormal = SafeNormalize(baseNormalWS + half3((half)rippleXZ.x, 0.0h, (half)rippleXZ.y));
                        normalWS = SafeNormalize(lerp(normalWS, waterNormal, roadPuddleMask));
                        smoothness = lerp(smoothness, 0.95h, roadPuddleMask);
                    }
                }

                // =====================================================================
                //  WEATHER GLOBALS (_CRWet, _CRPuddle, _CRRain, _CRSnowCover)
                // =====================================================================
                half wetAmt = saturate(max((half)_CRWet * _WetResponse, _BaseWet)) * (1.0h - terrainWetSuppress * 0.85h);
                half weatherPuddleAmt = saturate((half)_CRPuddle) * _WetResponse;
                half rainAmt = saturate((half)_CRRain) * _WetResponse;
                half snowAmt = saturate((half)_CRSnowCover) * _SnowResponse;
                half snowMask = 0.0h;
                half totalPuddleMask = max(roadPuddleMask, terrainPuddleMask);

                if (wetAmt > 0.001h)
                {
                    half rainExposure = saturate(baseNormalWS.y * 0.55h + 0.55h);
                    half dryFactor = 1.0h - max(roadPuddleMask, roadWetRing);
                    // Damp blotches vary slightly so wet city asphalt looks authentically patchy.
                    half wetVar = lerp(1.0h, (half)(0.72 + 0.28 * nMacro), _CityNight);
                    half effWet = wetAmt * rainExposure * dryFactor * wetVar;
                    albedo *= lerp(1.0h, 0.62h, effWet);
                    smoothness = lerp(smoothness, max(smoothness, lerp(0.80h, 0.88h, _CityNight)), effWet);
                    normalWS = SafeNormalize(lerp(normalWS, baseNormalWS, effWet * 0.30h));

                    if (!terrainMode && weatherPuddleAmt > 0.005h)
                    {
                        float upFlat = smoothstep(0.66, 0.92, (float)baseNormalWS.y);
                        float threshold = lerp(0.84, 0.42, (float)weatherPuddleAmt);
                        half rainPuddle = (half)(smoothstep(threshold - 0.06, threshold + 0.05, 1.0 - nMacro) * upFlat);
                        if (rainPuddle > totalPuddleMask)
                        {
                            half addPuddle = rainPuddle - totalPuddleMask;
                            albedo *= lerp(1.0h, 0.55h, addPuddle);
                            smoothness = lerp(smoothness, 0.95h, addPuddle);
                            normalWS = SafeNormalize(lerp(normalWS, baseNormalWS, addPuddle));
                            totalPuddleMask = rainPuddle;
                        }
                    }

                    if (rainAmt > 0.01h && totalPuddleMask > 0.01h)
                    {
                        float nearFade = 1.0 - smoothstep(22.0, 68.0, camDist);
                        if (nearFade > 0.01)
                        {
                            float2 rip = RainRippleCell(wpXZ, 1.35, 0.95, 3.1);
                            float ripWeight = (float)(totalPuddleMask * rainAmt) * nearFade * 0.14;
                            normalWS = SafeNormalize(normalWS + half3((half)(rip.x * ripWeight), 0.0h, (half)(rip.y * ripWeight)));
                        }
                    }
                }

                if (snowAmt > 0.001h)
                {
                    float sn = ValueNoise2D(wpXZ * 0.14 + float2(7.1, 13.7));
                    half topMask = smoothstep(0.45h, 0.84h, baseNormalWS.y + (half)((sn - 0.5) * 0.24));
                    half trackClear = terrainMode ? 1.0h : (1.0h - wheelTrack * 0.35h);
                    snowMask = saturate(topMask * snowAmt * 1.15h * trackClear);
                    albedo = lerp(albedo, half3(0.86h, 0.91h, 0.97h), snowMask);
                    smoothness = lerp(smoothness, 0.28h, snowMask);
                    totalPuddleMask *= (1.0h - snowMask);
                    iceMask *= (1.0h - snowMask);
                }

                // =====================================================================
                //  LIGHTING, SHADOWS, SSAO, REFLECTIONS & FOG (matching SceneryReal)
                // =====================================================================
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
                half ndotv = saturate(dot(normalWS, viewDirWS));

                half rawNdotL = dot(normalWS, mainLight.direction);
                half ndotl = saturate(rawNdotL);
                half atten = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                half directOcc = (1.0h - occ * 0.25h) * directAO;
                half ambientOcc = (1.0h - occ) * indirectAO;

                // GGX sun specular from smoothness.
                half perceptualRoughness = 1.0h - saturate(smoothness);
                half roughness = max(perceptualRoughness * perceptualRoughness, 0.035h);
                half roughness2 = roughness * roughness;
                half3 halfDir = SafeNormalize(mainLight.direction + viewDirWS);
                half ndoth = saturate(dot(normalWS, halfDir));
                half ldoth = saturate(dot(mainLight.direction, halfDir));
                half d = ndoth * ndoth * (roughness2 - 1.0h) + 1.00001h;
                half ldoth2 = max(0.1h, ldoth * ldoth);
                half ggxSpec = min(roughness2 / (d * d * ldoth2 * (roughness * 4.0h + 2.0h)), 16.0h);
                half f0 = lerp(0.04h, 0.02h, totalPuddleMask);

                half3 directDiff = albedo * mainLight.color * (ndotl * atten * directOcc);
                if (woodlandSunPatch > 0.01h)
                {
                    // Warm golden canopy sun pools dappled along Pine Hollow & Croc Creek roads.
                    half canopyLift = lerp(0.45h, 1.0h, atten);
                    directDiff += albedo * mainLight.color * half3(1.18h, 1.04h, 0.76h)
                                * (woodlandSunPatch * 0.72h * canopyLift * directOcc);
                }
                half sunGloss = lerp(_SunGloss, 1.0h, totalPuddleMask);
                half3 directSpec = mainLight.color * (f0 * ggxSpec * ndotl * atten * directOcc * sunGloss);

                // Match SceneryReal's ambient + subtle bounce on steep terrain faces.
                half vertMask = saturate(1.0h - normalWS.y);
                half3 ambient = albedo * SampleSH(normalWS) * ambientOcc;
                half3 bounceCol = mainLight.color * half3(0.95h, 0.90h, 0.80h);
                half3 slopeBounce = albedo * bounceCol * (0.09h * vertMask) * ambientOcc;

                half oneMinusNdotV = 1.0h - ndotv;
                half fres2 = oneMinusNdotV * oneMinusNdotV;
                half fres5 = fres2 * fres2 * oneMinusNdotV;
                half waterFres = 0.02h + 0.98h * fres5;
                half waterTransmit = lerp(1.0h, 1.0h - waterFres, totalPuddleMask);

                half activeWet = saturate(max(max(wetAmt, roadWetRing), terrainWetBoost)) * (1.0h - snowMask);
                half headWetMask = saturate(max(activeWet, totalPuddleMask));
                half3 headLocalSpec = half3(0.0h, 0.0h, 0.0h);
                half3 headLocalLight = CRHeadAndLocalLightsGround(
                    input.positionWS, normalWS, viewDirWS, smoothness, headWetMask, headLocalSpec);
                // Wet dark asphalt sends little light back to a camera behind the car: lift it so the lit road reads.
                half3 headLocalDiff = albedo * (headLocalLight * (directOcc * (1.0h + 1.5h * headWetMask)));

                half3 color = (directDiff + headLocalDiff + ambient + slopeBounce) * waterTransmit
                            + directSpec + headLocalSpec * directOcc + terrainEmission;

                // Fine snow sparkle near the sun side (both glacier snow & dynamic snow cover).
                half activeSnow = max(snowSurfMask, snowMask);
                if (activeSnow > 0.05h)
                {
                    float sparkFade = (1.0 - smoothstep(6.0, 26.0, camDist)) * (float)activeSnow;
                    if (sparkFade > 0.01)
                    {
                        float sp = MicroSparkle(wpXZ, (float2)viewDirWS.xz, 5.8, 0.78, 2.7);
                    #if defined(_CR_RICH)
                        sp = saturate(sp + MicroSparkle(wpXZ, (float2)viewDirWS.xz, 7.6, 0.80, 14.3) * 0.8);
                    #endif
                        half3 reflSun = reflect(-viewDirWS, normalWS);
                        half sunSide = 0.30h + 0.70h * pow(max(saturate(dot(reflSun, mainLight.direction)), 1e-4h), 3.0h);
                        half sunLit = saturate(ndotl * 1.25h) * atten * directOcc;
                        color += mainLight.color * ((half)(sp * sparkFade) * sunSide * sunLit * 0.85h);
                    }
                }

                // Sky & reflection-probe mirror for puddles, wet tarmac, mud tracks, ice & rainy city night.
                if (smoothness > 0.35h || activeWet > 0.02h || totalPuddleMask > 0.01h || iceMask > 0.05h)
                {
                    half3 reflectWS = reflect(-viewDirWS, normalWS);

                    half maxSurfRefl = max(smoothness * lerp(0.54h, 0.88h, max(iceMask, _CityNight * 0.65h)), 0.04h);
                    half surfFres = lerp(0.04h, maxSurfRefl, fres5) * saturate((smoothness - 0.18h) * 1.25h);
                    half iceBoost = iceMask * (0.14h + 0.62h * fres5);
                    // Wet city asphalt stays dark where nothing bright is mirrored; suppress flat grazing wash.
                    half cityDistCap = (half)(1.0 - smoothstep(28.0, 115.0, camDist) * 0.68);
                    half cityWetBoost = _CityNight * activeWet * (0.05h + 0.32h * fres5) * cityDistCap;
                    half envFres = lerp(max(surfFres, max(iceBoost, cityWetBoost)), waterFres, totalPuddleMask);

                    half3 envCol;
                    if (_CityNight > 0.05h)
                    {
                        // Night city reflections: dark wet asphalt stays dark where nothing bright is mirrored;
                        // only bright neon/window probe highlights and upper sky breaks reflect crisply.
                        half3 probeCol = GlossyEnvironmentReflection(reflectWS, perceptualRoughness * 0.65h, indirectAO);
                        half probeLuma = dot(probeCol, half3(0.2126h, 0.7152h, 0.0722h));
                        half brightRefl = smoothstep(0.11h, 0.40h, probeLuma);
                        half3 probeFiltered = probeCol * lerp(0.14h, 1.38h, brightRefl);

                        half3 skyCol = (totalPuddleMask > 0.01h)
                            ? SampleRealSkyPuddle(reflectWS)
                            : SampleRealSky(reflectWS);
                        half highSkyMask = smoothstep(0.08h, 0.45h, (half)reflectWS.y);
                        half3 skyDamped = skyCol * lerp(0.06h, 0.24h, highSkyMask);

                        envCol = lerp(skyDamped + probeFiltered * 0.45h,
                                      probeFiltered + skyDamped * (0.28h + 0.55h * totalPuddleMask),
                                      _CityNight);
                    }
                    else if (totalPuddleMask > 0.01h)
                    {
                        envCol = SampleRealSkyPuddle(reflectWS);
                    }
                    else
                    {
                        half3 skyRefl = SampleRealSky(reflectWS);
                        half skyVis = smoothstep(-0.10h, 0.12h, reflectWS.y);
                        half3 horizonFill = GetFogHazeColor() * 0.48h;
                        envCol = lerp(horizonFill, skyRefl, skyVis);
                    }

                    half envOcc = lerp(ambientOcc, indirectAO, max(totalPuddleMask, iceMask));
                    color += envCol * (envFres * envOcc);

                    if (totalPuddleMask > 0.01h || activeWet > 0.02h || iceMask > 0.05h)
                    {
                        half sunReflDot = saturate(dot(reflectWS, mainLight.direction));
                        half glintPow = lerp(36.0h, 180.0h, smoothness);
                        half sunGlint = pow(max(sunReflDot, 1e-4h), glintPow) * atten * directOcc;
                        half wetGlint = max(wetAmt * (1.0h - snowMask), roadWetRing * (1.0h - snowMask) * 0.5h);
                        half glintWeight = totalPuddleMask * 1.25h
                                         + max(wetGlint * 0.28h, iceMask * 0.55h) * (1.0h - totalPuddleMask);
                        color += mainLight.color * (sunGlint * glintWeight);
                    }
                }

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
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing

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
            #pragma target 3.5
            #pragma vertex DepthOnlyVert
            #pragma fragment DepthOnlyFrag
            #pragma multi_compile_instancing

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
                output.positionCS = TransformWorldToHClip(TransformObjectToWorld(input.positionOS.xyz));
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
            #pragma target 3.5
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_instancing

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
                output.positionCS = TransformWorldToHClip(TransformObjectToWorld(input.positionOS.xyz));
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
