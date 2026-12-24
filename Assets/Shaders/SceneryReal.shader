Shader "CartoonRacer/SceneryReal"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 0)
        _RoadMode ("Road Mode", Range(0.0, 1.0)) = 0.0
        _WorldLayer ("World XZ Layer (0 = off)", Float) = 0.0
        _WorldTile ("World XZ Tile Size (m)", Float) = 3.0
        _NormalStrength ("Normal Strength", Range(0.0, 2.0)) = 1.0
        _MacroStrength ("Macro Variation Strength", Range(0.0, 2.0)) = 1.0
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
            half4 _EmissionColor;
            half  _RoadMode;
            float _WorldLayer;
            float _WorldTile;
            half  _NormalStrength;
            half  _MacroStrength;
        CBUFFER_END

        // Global weather parameters shared with SceneryLit and TrackSurface (outside UnityPerMaterial for SRP Batcher).
        float _CRWet;
        float _CRPuddle;
        float _CRRain;
        float _CRSnowCover;
        half4 _CRSkyTopColor;
        half4 _CRSkyHorizonColor;

        // Gentle wind sway driven strictly by vertex alpha (< 0.95 = foliage, >= 0.95 = zero sway).
        // Houses, rocks, walls, clouds, props and tree trunks keep alpha = 1.0 so they never sway.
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
        ENDHLSL

        // =====================================================================
        //  UNIVERSAL FORWARD — photographic afternoon scenery & Baghdad street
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

            // Global real-look textures, slot table, sky grading and puddle uniforms (outside UnityPerMaterial).
            TEXTURE2D_ARRAY(_CRRealColor);
            SAMPLER(sampler_CRRealColor);
            TEXTURE2D_ARRAY(_CRRealDetail);
            SAMPLER(sampler_CRRealDetail);
            TEXTURE2D(_CRRealSky);
            SAMPLER(sampler_CRRealSky);

            float  _CRLayerSlot[64];
            float  CRSlot(float id) { return _CRLayerSlot[(int)clamp(id + 0.5, 0.0, 63.0)]; }

            float  _CRRealSkyYaw;
            float4 _CRSkyGrade; // x = desaturation, y = haze strength, z = haze height (v = deg / 90)
            float4 _CRPuddles[8];
            float4 _CRPuddleHit[8];
            float  _CRPuddleCount;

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
                float4 uv0         : TEXCOORD3;
                half   fogFactor   : TEXCOORD4;
                float2 layerSlice  : TEXCOORD5; // x = surface slice (-1 = none), y = SandyGround slice (-1 = none)
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD6;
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

            half3 GetFogHazeColor()
            {
                return (_CRSkyHorizonColor.a > 0.5h) ? _CRSkyHorizonColor.rgb : (half3)unity_FogColor.rgb;
            }

            half3 ApplySkyGrade(half3 skyCol, float v)
            {
                // World-driven sky desaturation & lower-horizon haze (_CRSkyGrade: x = desat, y = haze strength, z = haze height).
                half desatBase = saturate((half)_CRSkyGrade.x);
                half luma = dot(skyCol, half3(0.299h, 0.587h, 0.114h));
                half blueExcess = saturate((skyCol.b - max(skyCol.r, skyCol.g)) * 2.5h);
                half desat = saturate(desatBase * lerp(0.80h, 1.12h, blueExcess));
                skyCol = lerp(skyCol, half3(luma, luma, luma), desat);

                half3 fogCol = GetFogHazeColor();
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

            half3 SampleRealSky(float3 dir)
            {
                float3 d = normalize(dir);
                float u = frac(atan2(d.x, d.z) * 0.159154943 + _CRRealSkyYaw);
                float v = saturate(asin(clamp(d.y, 0.0, 1.0)) * 0.636619772);
                half3 skyCol = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, float2(u, v), 0.0).rgb;
                return ApplySkyGrade(skyCol, v);
            }

            half3 SampleRealSkyPuddle(float3 dir)
            {
                float3 d = normalize(dir);
                float u = atan2(d.x, d.z) * 0.159154943 + _CRRealSkyYaw;
                float v = saturate(asin(clamp(d.y, 0.0, 1.0)) * 0.636619772);

                // Slightly blurred 2-tap mirror of the photo sky.
                float2 uvA = float2(frac(u + 0.005), saturate(v + 0.012));
                float2 uvB = float2(frac(u - 0.005), saturate(v - 0.012));
                half3 tapA = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, uvA, 0.0).rgb;
                half3 tapB = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, uvB, 0.0).rgb;
                half3 mirror = ApplySkyGrade((tapA + tapB) * 0.5h, v);

                // Lower the blue and damp overall mirror intensity (~0.75) so water never reads as blue paint.
                mirror *= half3(0.78h, 0.75h, 0.67h);

                // Below ~12 degrees of elevation (v = 12/90 = 0.1333), blend to warm house/horizon tone (fog * 0.7).
                half3 houseHorizon = GetFogHazeColor() * half3(0.72h, 0.70h, 0.66h);
                half elevBlend = (half)smoothstep(0.06, 0.20, v);
                return lerp(houseHorizon, mirror, elevBlend);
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

                // Resolve global surface id -> array slice in the vertex shader (flat across each triangle).
                float effId = (input.uv0.z > 0.5) ? input.uv0.z : ((_WorldLayer > 0.5) ? _WorldLayer : 0.0);
                float surfSlice = (effId > 0.5) ? CRSlot(effId) : -1.0;
                float sandSlice = (_RoadMode > 0.5) ? CRSlot(9.0) : -1.0; // global id 9 = SandyGround

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = half3(normInputs.normalWS);
                output.color = input.color;
                output.uv0 = input.uv0;
                output.fogFactor = (half)ComputeFogFactor(posInputs.positionCS.z);
                output.layerSlice = float2(surfSlice, sandSlice);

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
                half3 tint = vertCol * _BaseColor.rgb;
                half3 baseNormalWS = SafeNormalize(input.normalWS);

                half isFoliage = step(input.color.a, 0.949h);
                half isSignFace = step(0.952h, input.color.a) * step(input.color.a, 0.985h);

                // All three corners of a triangle share the same id & resolved array slice (-1 = no photo).
                float2 uv = input.uv0.xy;
                half uvW = saturate((half)input.uv0.w);

                // World XZ projection fallback for vertices carrying no layer (e.g. town ground).
                if (input.uv0.z < 0.5 && _WorldLayer > 0.5)
                {
                    float tile = max(_WorldTile, 0.1);
                    uv = input.positionWS.xz / tile;
                    uvW = 0.0h;
                }

                float surfSlice = input.layerSlice.x;
                bool hasPhoto = surfSlice >= -0.5;
                float slice = hasPhoto ? max(0.0, floor(surfSlice + 0.5)) : 0.0;

                float camDist = length(_WorldSpaceCameraPos.xyz - input.positionWS);
                half distColorFade = (half)smoothstep(18.0, 36.0, camDist) * 0.20h;

            #if defined(_CR_LIGHT)
                half3 albedo = tint;
                half photoLuma = 0.36h;
                UNITY_BRANCH
                if (hasPhoto)
                {
                    half3 photo = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, uv, slice).rgb;
                    photoLuma = dot(photo, half3(0.299h, 0.587h, 0.114h));
                    photo = lerp(photo, half3(0.36h, 0.36h, 0.36h), distColorFade);
                    albedo = saturate(tint * (photo * 2.7777778h));
                }

                if (_RoadMode > 0.5h && uvW > 0.005h)
                {
                    half stoneHeight = saturate((photoLuma - 0.14h) * 2.2h);
                    float fineGrain = ValueNoise2D(input.positionWS.xz * 3.4 + float2(11.3, 27.9));
                    half dustSoft = saturate(uvW * 0.92h + (half)((fineGrain - 0.5) * 0.14) * smoothstep(0.0h, 0.22h, uvW));
                    half jointMask = (1.0h - stoneHeight) * smoothstep(0.0h, 0.55h, dustSoft);
                    half filmMask = smoothstep(0.18h, 0.95h, dustSoft - stoneHeight * 0.28h + (half)((fineGrain - 0.5) * 0.16));
                    half sandMask = min(saturate(max(jointMask * 0.72h, filmMask * 0.85h)) * smoothstep(0.0h, 0.06h, uvW), 0.85h);
                    albedo = lerp(albedo, half3(0.38h, 0.29h, 0.19h), sandMask);
                }

                Light mainLight = GetMainLight();
                half rawNdotL = dot(baseNormalWS, mainLight.direction);
                half diff = isFoliage > 0.5h ? saturate((rawNdotL + 0.45h) / 1.45h) : saturate(rawNdotL);
                half vertMask = saturate(1.0h - baseNormalWS.y) * (1.0h - isFoliage);
                half sunWarmth = saturate((mainLight.color.r - mainLight.color.b) * 2.5h);
                half3 vertLift = lerp(half3(1.12h, 1.12h, 1.14h), half3(1.32h, 1.24h, 1.12h), sunWarmth);
                half3 warmAmbTint = lerp(half3(1.0h, 1.0h, 1.0h), vertLift, vertMask);
                half heightFade = saturate(1.0h - (half)(max(input.positionWS.y, 0.0) * 0.095));
                half3 warmBounce = mainLight.color * lerp(half3(0.95h, 0.95h, 1.00h), half3(1.05h, 0.92h, 0.72h), sunWarmth) * (0.15h * vertMask * heightFade);
                half3 color = albedo * (mainLight.color * diff + SampleSH(baseNormalWS) * warmAmbTint + warmBounce) + _EmissionColor.rgb * vertCol;
                if (isSignFace > 0.5h)
                    color = max(color, albedo * 0.58h);
                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            #else
                // Compute derivatives once in uniform control flow for the cotangent frame.
                float3 dp1 = ddx(input.positionWS);
                float3 dp2 = ddy(input.positionWS);
                float2 duv1 = ddx(uv);
                float2 duv2 = ddy(uv);

                half3 albedo = tint;
                half3 normalWS = baseNormalWS;
                half smoothness = isFoliage > 0.5h ? 0.12h : 0.20h;
                half photoLuma = 0.36h;

                // Skip array sampling completely when slot == -1 (no photo -> vertex colour only).
                UNITY_BRANCH
                if (hasPhoto)
                {
                    half3 photo = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, uv, slice).rgb;
                #if defined(_CR_RICH)
                    half3 photoMacro = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, uv * 0.23, slice).rgb;
                    photo = lerp(photo, photoMacro, 0.35h);
                #endif
                    photoLuma = dot(photo, half3(0.299h, 0.587h, 0.114h));
                    // Pull photo colour 20% toward its own linear mean (0.36) beyond ~25 m to suppress distant noise.
                    photo = lerp(photo, half3(0.36h, 0.36h, 0.36h), distColorFade);
                    albedo = saturate(tint * (photo * 2.7777778h)); // photo mean is 0.36 linear

                    half3 detail = SAMPLE_TEXTURE2D_ARRAY(_CRRealDetail, sampler_CRRealDetail, uv, slice).rgb;
                    float2 rawXY = (float2)detail.rg * 2.0 - 1.0;
                    float nZ = sqrt(saturate(1.0 - dot(rawXY, rawXY)));
                    // Fade detail normal strength down to 55% between 12 and 45 m so mid-distance brick stays calm.
                    float distNormFade = lerp(1.0, 0.55, smoothstep(12.0, 45.0, camDist));
                    float normScale = (float)_NormalStrength * distNormFade;
                #if defined(_CR_RICH)
                    normScale *= 1.25;
                #endif
                    normalWS = half3(ApplyCotangentNormal(
                        (float3)baseNormalWS, dp1, dp2, duv1, duv2,
                        float3(rawXY * normScale, max(nZ, 0.08))));
                    smoothness = min(detail.b, 0.75h);
                }

                // Foliage leaf dapple and subtle micro-breakup.
                half leafTransSample = 0.5h;
                if (isFoliage > 0.5h)
                {
                    float leafFade = 1.0 - smoothstep(26.0, 88.0, camDist);

                    float2 lp = input.positionWS.xz * 2.35 + float2(input.positionWS.y * 1.45, -input.positionWS.y * 1.25);
                    float nLeafA = ValueNoise2D(lp);
                    float nLeafB = ValueNoise2D(lp * 2.55 + float2(17.3, 29.1));
                    float leafDapple = (nLeafA - 0.5) * 0.22 + (nLeafB - 0.5) * 0.16;

                    albedo = saturate(albedo * (half)(1.0 + leafDapple * leafFade));
                    if (!hasPhoto)
                    {
                        half3 leafBump = half3((half)(nLeafA - 0.5), (half)((nLeafB - 0.5) * 0.55), (half)(nLeafB - 0.5));
                        normalWS = SafeNormalize(normalWS + leafBump * (half)(0.24 * leafFade));
                    }
                    leafTransSample = (half)nLeafB;
                }

                bool roadMode = _RoadMode > 0.5h;
                half occ = roadMode ? 0.0h : uvW;
                half stoneHeight = saturate((photoLuma - 0.14h) * 2.2h);

                // Road mode: soft pale dusty tan sand settling in paving joints first, then thin film (max cover 0.85).
                if (roadMode)
                {
                    half dust = uvW;
                    half sandMask = 0.0h;

                    if (dust > 0.005h)
                    {
                        float fineGrain = ValueNoise2D(input.positionWS.xz * 3.4 + float2(11.3, 27.9));
                        float driftSoft = ValueNoise2D(input.positionWS.xz * 0.55 + float2(3.1, 15.7));
                        half dustRamp = smoothstep(0.0h, 0.22h, dust);
                        half dustSoft = saturate(dust * 0.92h + ((half)(driftSoft - 0.5) * 0.26h + (half)(fineGrain - 0.5) * 0.14h) * dustRamp);

                        // Sand settles gently into mortar joints first, then forms a thin dusty veil over stone faces.
                        half jointMask = (1.0h - stoneHeight) * smoothstep(0.0h, 0.55h, dustSoft);
                        half filmMask = smoothstep(0.18h, 0.95h, dustSoft - stoneHeight * 0.28h + (half)((fineGrain - 0.5) * 0.18));
                        sandMask = min(saturate(max(jointMask * 0.72h, filmMask * 0.85h)) * smoothstep(0.0h, 0.06h, dust), 0.85h);
                    }

                    UNITY_BRANCH
                    if (sandMask > 0.01h)
                    {
                        half3 sandAlbedo = half3(0.38h, 0.29h, 0.19h);
                        half3 sandNormal = baseNormalWS;
                        half sandSmooth = 0.16h;

                        if (input.layerSlice.y >= -0.5)
                        {
                            float sandSlice = max(0.0, floor(input.layerSlice.y + 0.5));
                            float2 sandUV = input.positionWS.xz * 0.33333333; // 3 m tile
                            half3 sandPhoto = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, sandUV, sandSlice).rgb;
                            half3 sandDetail = SAMPLE_TEXTURE2D_ARRAY(_CRRealDetail, sampler_CRRealDetail, sandUV, sandSlice).rgb;

                            // Pale dusty tan average (linear 0.38, 0.29, 0.19) with distant contrast softened.
                            sandPhoto = lerp(sandPhoto, half3(0.36h, 0.36h, 0.36h), distColorFade);
                            sandAlbedo = saturate(half3(0.38h, 0.29h, 0.19h) * (sandPhoto * 2.7777778h));
                            float2 sXY = (float2)sandDetail.rg * 2.0 - 1.0;
                            sandNormal = SafeNormalize(baseNormalWS + half3((half)(sXY.x * 0.45), 0.0h, (half)(sXY.y * 0.45)));
                            sandSmooth = min(sandDetail.b * 0.35h, 0.22h);
                        }

                        albedo = lerp(albedo, sandAlbedo, sandMask);
                        normalWS = SafeNormalize(lerp(normalWS, sandNormal, sandMask * 0.75h));
                        smoothness = lerp(smoothness, sandSmooth, sandMask);
                    }

                    // Where dust is low, stones are polished by wheels (+0.18 smoothness, capped at 0.75 dry).
                    half polish = (1.0h - smoothstep(0.05h, 0.45h, dust)) * (1.0h - sandMask);
                    smoothness = min(smoothness + 0.18h * polish, 0.75h);
                }

                // World-space macro variation (2 cheap value-noise lookups at 0.09 and 0.5 / m, xz + y).
                float nMacroLow = 0.5;
                if (_MacroStrength > 0.001h && isFoliage < 0.5h && isSignFace < 0.5h)
                {
                    float2 macroP = input.positionWS.xz + float2(input.positionWS.y * 0.73, -input.positionWS.y * 0.59);
                    nMacroLow = ValueNoise2D(macroP * 0.09);
                    float nMacroMid = ValueNoise2D(macroP * 0.50 + float2(19.3, 37.1));
                    float mBright = ((nMacroLow * 0.65 + nMacroMid * 0.35) * 2.0 - 1.0) * 0.10 * (float)_MacroStrength;
                    float mTemp = (nMacroLow - nMacroMid) * 0.055 * (float)_MacroStrength;
                    half3 macroTint = half3(
                        (half)(1.0 + mBright + mTemp),
                        (half)(1.0 + mBright + mTemp * 0.2),
                        (half)(1.0 + mBright - mTemp));
                    albedo = saturate(albedo * macroTint);
                }

                // Road puddles from _CRPuddles (dry world has puddles ONLY where the list says).
                half roadPuddleMask = 0.0h;
                half roadWetRing = 0.0h;
                float2 splashWaveGrad = float2(0.0, 0.0);

                if (roadMode)
                {
                    int pCount = min((int)(_CRPuddleCount + 0.5), 8);
                    if (pCount > 0)
                    {
                        float nEdgeA = ValueNoise2D(input.positionWS.xz * 0.48 + float2(4.7, 9.2)) - 0.5;
                        float nEdgeB = ValueNoise2D(input.positionWS.xz * 1.65 + float2(17.1, 23.4)) - 0.5;
                        float edgeNoise = nEdgeA * 1.15 + nEdgeB * 0.45;
                        float heightBias = ((float)stoneHeight - 0.28) * 1.15;

                        for (int i = 0; i < pCount; i++)
                        {
                            float4 pd = _CRPuddles[i];
                            float r = pd.w;
                            float2 dVec = input.positionWS.xz - pd.xz;
                            float distSq = dot(dVec, dVec);
                            float outerR = r + 1.45;
                            if (distSq > outerR * outerR || abs(input.positionWS.y - pd.y) > 2.5)
                                continue;

                            float dist = sqrt(distSq);
                            float noisyR = max(0.25, r + edgeNoise * min(r * 0.52, 1.15));

                            // Soft irregular edge: water fills joints first and stones poke out around the rim.
                            float waterEdge = noisyR - dist - heightBias;
                            half pMask = (half)smoothstep(-0.26, 0.34, waterEdge);
                            roadPuddleMask = max(roadPuddleMask, pMask);

                            // Soft wet dark ring wider around the puddle.
                            float ringEdge = (noisyR + 0.65) - dist - heightBias * 0.45;
                            half wRing = (half)smoothstep(-0.22, 0.48, ringEdge);
                            roadWetRing = max(roadWetRing, wRing);

                            // Expanding splash ring wave from _CRPuddleHit (big waves only right after a splash, fades in 1.6 s).
                            float4 hit = _CRPuddleHit[i];
                            if (hit.y > 0.005 && hit.x >= 0.0 && hit.x < 1.6 && pMask > 0.01h)
                            {
                                float age = hit.x;
                                float fade = 1.0 - age * 0.625; // / 1.6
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
                        smoothness = lerp(smoothness, max(smoothness, 0.62h), wetRingOnly);
                    }

                    if (roadPuddleMask > 0.005h)
                    {
                        albedo *= lerp(1.0h, 0.35h, roadPuddleMask);
                        // Keep standing water very calm; big ripples come only from recent splashes.
                        float t = _Time.y;
                        float2 wp = input.positionWS.xz;
                        float w1 = sin(wp.x * 3.1 + wp.y * 2.1 + t * 0.95);
                        float w2 = cos(wp.x * 2.5 - wp.y * 3.5 - t * 0.78);
                        float2 rippleXZ = float2(w1 * 0.0022 + w2 * 0.0018, w2 * 0.0022 - w1 * 0.0018) + splashWaveGrad;
                        half3 waterNormal = SafeNormalize(baseNormalWS + half3((half)rippleXZ.x, 0.0h, (half)rippleXZ.y));
                        normalWS = SafeNormalize(lerp(normalWS, waterNormal, roadPuddleMask));
                        smoothness = lerp(smoothness, 0.95h, roadPuddleMask);
                    }
                }

                // Weather globals (_CRWet, _CRPuddle, _CRRain, _CRSnowCover) matching SceneryLit so rain/snow still work.
                half wetAmt = saturate((half)_CRWet);
                half weatherPuddleAmt = saturate((half)_CRPuddle);
                half rainAmt = saturate((half)_CRRain);
                half snowAmt = saturate((half)_CRSnowCover);
                half snowMask = 0.0h;
                half totalPuddleMask = roadPuddleMask;

                if (wetAmt > 0.001h)
                {
                    half rainExposure = saturate(baseNormalWS.y * 0.55h + 0.55h) * (1.0h - isSignFace * 0.65h);
                    half dryFactor = 1.0h - max(roadPuddleMask, roadWetRing);
                    albedo *= lerp(1.0h, 0.64h, wetAmt * rainExposure * dryFactor);
                    smoothness = lerp(smoothness, max(smoothness, 0.80h), wetAmt * rainExposure * dryFactor);

                    if (roadMode && weatherPuddleAmt > 0.005h)
                    {
                        float upFlat = smoothstep(0.66, 0.92, (float)baseNormalWS.y);
                        float threshold = lerp(0.84, 0.42, (float)weatherPuddleAmt);
                        half rainPuddle = (half)(smoothstep(threshold - 0.06, threshold + 0.05, 1.0 - nMacroLow) * upFlat);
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
                            float2 rip = RainRippleCell(input.positionWS.xz, 1.35, 0.95, 3.1);
                            float ripWeight = (float)(totalPuddleMask * rainAmt) * nearFade * 0.14;
                            normalWS = SafeNormalize(normalWS + half3((half)(rip.x * ripWeight), 0.0h, (half)(rip.y * ripWeight)));
                        }
                    }
                }

                if (snowAmt > 0.001h)
                {
                    float sn = ValueNoise2D(input.positionWS.xz * 0.14 + float2(7.1, 13.7));
                    half topMask = smoothstep(0.45h, 0.84h, baseNormalWS.y + (half)((sn - 0.5) * 0.24));
                    snowMask = saturate(topMask * snowAmt * 1.15h);
                    albedo = lerp(albedo, half3(0.88h, 0.93h, 0.98h), snowMask);
                    smoothness = lerp(smoothness, 0.28h, snowMask);
                    totalPuddleMask *= (1.0h - snowMask);
                }

                // Shadows & SSAO.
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

                // True Lambert sun diffuse (no wrap, except foliage alpha < 0.95 which uses wrap 0.45).
                half rawNdotL = dot(normalWS, mainLight.direction);
                half ndotl = saturate(rawNdotL);
                half diff = isFoliage > 0.5h ? saturate((rawNdotL + 0.45h) / 1.45h) : ndotl;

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

                half3 directDiff = albedo * mainLight.color * (diff * atten * directOcc);
                half3 directSpec = mainLight.color * (f0 * ggxSpec * ndotl * atten * directOcc);

                // Street bounce lifts shaded vertical faces (+25% warm ambient in sunlit warm worlds,
                // neutral in cool/night worlds) while leaving flat ground shadows crisp and high-contrast.
                half vertMask = saturate(1.0h - normalWS.y) * (1.0h - isFoliage);
                half sunWarmth = saturate((mainLight.color.r - mainLight.color.b) * 2.5h);
                half3 vertLift = lerp(half3(1.12h, 1.12h, 1.14h), half3(1.32h, 1.24h, 1.12h), sunWarmth);
                half3 warmAmbTint = lerp(half3(1.0h, 1.0h, 1.0h), vertLift, vertMask);
                half3 ambient = albedo * SampleSH(normalWS) * warmAmbTint * ambientOcc;

                half heightFade = saturate(1.0h - (half)(max(input.positionWS.y, 0.0) * 0.095));
                half3 warmBounceCol = mainLight.color * lerp(half3(0.95h, 0.95h, 1.00h), half3(1.05h, 0.92h, 0.72h), sunWarmth);
                half3 groundBounce = albedo * warmBounceCol * (0.15h * vertMask * heightFade) * ambientOcc;

                // Water Fresnel rules puddles: steep view shows dark wet stone, flat view shows mirror.
                half oneMinusNdotV = 1.0h - ndotv;
                half fres2 = oneMinusNdotV * oneMinusNdotV;
                half fres5 = fres2 * fres2 * oneMinusNdotV;
                half waterFres = 0.02h + 0.98h * fres5;
                half waterTransmit = lerp(1.0h, 1.0h - waterFres, totalPuddleMask);

                half3 headLocalDiff = albedo * (CRHeadAndLocalLights(input.positionWS, normalWS) * directOcc);
                half3 emission = _EmissionColor.rgb * vertCol;
                half3 color = (directDiff + headLocalDiff + ambient + groundBounce) * waterTransmit + directSpec + emission;

                // Foliage backlit light through the leaves.
                if (isFoliage > 0.5h)
                {
                    half edgeRim = pow(max(1.0h - ndotv, 1e-4h), 2.25h);
                    half backLit = saturate(dot(-viewDirWS, mainLight.direction) * 0.55h + 0.45h);
                    half topBias = saturate(normalWS.y * 0.45h + 0.65h);
                    half leafVar = lerp(0.76h, 1.24h, leafTransSample);
                    half3 transAlbedo = albedo * half3(1.24h, 1.18h, 0.80h) + albedo * 0.12h;
                    half transWeight = edgeRim * (0.18h + 0.36h * backLit) * topBias * leafVar
                                     * (0.35h + 0.65h * atten) * (1.0h - snowMask * 0.72h);
                    color += mainLight.color * transAlbedo * (transWeight * directOcc);
                }

                // Retro-reflective road sign legibility (matches SceneryLit).
                if (isSignFace > 0.5h)
                {
                    half retro = pow(max(ndotv, 1e-4h), 2.2h);
                    color = max(color, albedo * (0.28h + 0.36h * retro));
                }

                // Fresnel sky reflection from _CRRealSky (only when smoothness > 0.35 or wet/puddle).
                // Puddles use a 2-tap blurred, warm-graded horizon/sky mirror ruled by Schlick Fresnel.
                half activeWet = max(wetAmt, roadWetRing) * (1.0h - snowMask);
                if (smoothness > 0.35h || activeWet > 0.02h || totalPuddleMask > 0.01h)
                {
                    half3 reflectWS = reflect(-viewDirWS, normalWS);
                    half surfFres = lerp(0.04h, max(smoothness * 0.52h, 0.04h), fres5)
                                  * saturate((smoothness - 0.20h) * 1.25h);
                    half envFres = lerp(surfFres, waterFres, totalPuddleMask);

                    half3 envCol;
                    if (totalPuddleMask > 0.01h)
                    {
                        envCol = SampleRealSkyPuddle(reflectWS);
                    }
                    else
                    {
                        half3 skyRefl = SampleRealSky(reflectWS);
                        half skyVis = smoothstep(-0.10h, 0.12h, reflectWS.y);
                        half3 horizonFill = GetFogHazeColor() * 0.45h;
                        envCol = lerp(horizonFill, skyRefl, skyVis);
                    }

                    half envOcc = lerp(ambientOcc, indirectAO, totalPuddleMask);
                    color += envCol * (envFres * envOcc);

                    if (totalPuddleMask > 0.01h || activeWet > 0.02h)
                    {
                        half sunReflDot = saturate(dot(reflectWS, mainLight.direction));
                        half glintPow = lerp(36.0h, 180.0h, smoothness);
                        half sunGlint = pow(max(sunReflDot, 1e-4h), glintPow) * atten * directOcc;
                        half wetGlint = max(wetAmt * (1.0h - snowMask), roadWetRing * (1.0h - snowMask) * 0.5h);
                        half glintWeight = totalPuddleMask * 1.25h + wetGlint * (1.0h - totalPuddleMask) * 0.25h;
                        color += mainLight.color * (sunGlint * glintWeight);
                    }
                }

                half3 fogged = MixFog(color, input.fogFactor);
                if (isSignFace > 0.5h)
                {
                    float fogPunch = (1.0 - smoothstep(42.0, 115.0, camDist)) * 0.34;
                    color = lerp(fogged, color, (half)fogPunch);
                }
                else
                {
                    color = fogged;
                }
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
            #pragma multi_compile_instancing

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

                float3 positionWS = ApplyFoliageWindWS(TransformObjectToWorld(input.positionOS.xyz), input.color.a);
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
            #pragma multi_compile_instancing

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
                float3 positionWS = ApplyFoliageWindWS(TransformObjectToWorld(input.positionOS.xyz), input.color.a);
                output.positionCS = TransformWorldToHClip(positionWS);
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
            #pragma multi_compile_instancing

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
                float3 positionWS = ApplyFoliageWindWS(TransformObjectToWorld(input.positionOS.xyz), input.color.a);
                output.positionCS = TransformWorldToHClip(positionWS);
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
