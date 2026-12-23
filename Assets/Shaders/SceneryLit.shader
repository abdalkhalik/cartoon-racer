Shader "CartoonRacer/SceneryLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Wrap ("Diffuse Wrap", Range(0.0, 0.5)) = 0.28
        _NoiseScale ("World Noise Scale", Float) = 0.055
        _NoiseStrength ("World Noise Strength", Range(0.0, 0.5)) = 0.0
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
            half  _Wrap;
            float _NoiseScale;
            half  _NoiseStrength;
        CBUFFER_END

        // Global weather parameters shared with TrackSurface.shader (outside UnityPerMaterial for SRP Batcher).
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
        //  UNIVERSAL FORWARD — vertex-coloured cartoon-soft opaque scenery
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
            #pragma multi_compile_instancing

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
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD4;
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

                // Convert sRGB vertex colours to linear when rendering in Linear colour space,
                // matching how Unity automatically converts material _BaseColor properties.
            #if !defined(UNITY_COLORSPACE_GAMMA)
                half3 vc = saturate(input.color.rgb);
                half3 vertCol = vc * (vc * (vc * 0.305306011h + 0.682171111h) + 0.0125222878h);
            #else
                half3 vertCol = input.color.rgb;
            #endif
                half3 albedo = vertCol * _BaseColor.rgb;
                half3 normalWS = normalize(input.normalWS);

                // Vertex alpha tagging (rigid props/houses/rocks/trunks keep alpha = 1.0):
                //   alpha <= 0.94  : foliage (wind sway + leaf breakup + backlit rim)
                //   0.952..0.985   : retro-reflective roadside sign face (zero sway, lit like scenery + night/fog legibility)
                half isFoliage = step(input.color.a, 0.94h);
                half isSignFace = step(0.952h, input.color.a) * step(input.color.a, 0.985h);

            #if defined(_CR_LIGHT)
                Light mainLight = GetMainLight();
                half ndotl = dot(normalWS, mainLight.direction);
                half wrap = isFoliage > 0.5h ? max(saturate(_Wrap), 0.42h) : saturate(_Wrap);
                half wrapped = saturate((ndotl + wrap) / (1.0h + wrap));
                half diff = lerp(saturate(ndotl), wrapped, 0.72h);
                half3 color = albedo * (mainLight.color * diff + SampleSH(normalWS));
                if (isSignFace > 0.5h)
                    color = max(color, albedo * 0.58h);
                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            #else
                half leafTransSample = 0.5h;

                if (isFoliage > 0.5h)
                {
                    // Base tier uses strictly 2 ValueNoise2D lookups for foliage (+1 in snow = max 3 total).
                    float camDist = length(_WorldSpaceCameraPos.xyz - input.positionWS);
                    float leafFade = 1.0 - smoothstep(26.0, 88.0, camDist);

                    float2 lp = input.positionWS.xz * 2.35 + float2(input.positionWS.y * 1.45, -input.positionWS.y * 1.25);
                    float nLeafA = ValueNoise2D(lp);
                    float nLeafB = ValueNoise2D(lp * 2.55 + float2(17.3, 29.1));
                    float leafDapple = (nLeafA - 0.5) * 0.24 + (nLeafB - 0.5) * 0.18;

                #if defined(_CR_RICH)
                    float nLeafRich = ValueNoise2D(lp * 5.10 + float2(43.7, 13.1));
                    leafDapple += (nLeafRich - 0.5) * 0.15 * (1.0 - smoothstep(12.0, 42.0, camDist));
                #endif

                    albedo *= (half)(1.0 + leafDapple * leafFade);

                    // Subtle normal micro-breakup turns rounded canopy lumps into lush leafy clusters.
                    half3 leafBump = half3((half)(nLeafA - 0.5), (half)((nLeafB - 0.5) * 0.55), (half)(nLeafB - 0.5));
                    normalWS = normalize(normalWS + leafBump * (half)(0.24 * leafFade));
                    leafTransSample = (half)nLeafB;
                }
                else if (_NoiseStrength > 0.001h && isSignFace < 0.5h)
                {
                    // Optional world-space two-octave value noise tint for non-foliage meshes.
                    float2 wp = input.positionWS.xz * _NoiseScale;
                    float n0 = ValueNoise2D(wp);
                    float n1 = ValueNoise2D(wp * 3.17 + float2(19.7, 31.3));
                    float n = (n0 * 0.65 + n1 * 0.35) * 2.0 - 1.0;
                    albedo *= (half)(1.0 + n * (float)_NoiseStrength);
                }

                // Weather globals: wet darkening + subtle rain sheen, and snow accumulation on upward faces.
                half wetAmt = saturate((half)_CRWet);
                half snowAmt = saturate((half)_CRSnowCover);
                half snowMask = 0.0h;

                if (wetAmt > 0.001h)
                {
                    half rainExposure = saturate(normalWS.y * 0.55h + 0.55h) * (1.0h - isSignFace * 0.65h);
                    albedo *= lerp(1.0h, 0.64h, wetAmt * rainExposure);
                }

                if (snowAmt > 0.001h)
                {
                    float sn = ValueNoise2D(input.positionWS.xz * 0.14 + float2(7.1, 13.7));
                    half topMask = smoothstep(0.45h, 0.84h, normalWS.y + (half)((sn - 0.5) * 0.24));
                    snowMask = saturate(topMask * snowAmt * 1.15h);
                    albedo = lerp(albedo, half3(0.88h, 0.93h, 0.98h), snowMask);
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
                half ndotl = dot(normalWS, mainLight.direction);

                // Soft wrap diffuse keeps shapes readable without harsh terminator clipping.
                half wrap = isFoliage > 0.5h ? max(saturate(_Wrap), 0.42h) : saturate(_Wrap);
                half wrapped = saturate((ndotl + wrap) / (1.0h + wrap));
                half diff = lerp(saturate(ndotl), wrapped, 0.72h);

                half atten = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                half3 direct = mainLight.color * (diff * atten * directAO);
                half3 ambient = SampleSH(normalWS) * indirectAO;

                half3 color = albedo * (direct + ambient);

                half activeWet = wetAmt * (1.0h - snowMask);
                if (isFoliage > 0.5h || activeWet > 0.02h || isSignFace > 0.5h)
                {
                    half3 viewDirWS = half3(GetWorldSpaceNormalizeViewDir(input.positionWS));
                    half ndotv = saturate(dot(normalWS, viewDirWS));

                    // Subtle backlit / rim light shining through thin leafy crown edges.
                    // Tinted by crown albedo so green crowns glow warm yellow-green and blossom trees glow pink/cream.
                    if (isFoliage > 0.5h)
                    {
                        half edgeRim = pow(max(1.0h - ndotv, 1e-4h), 2.25h);
                        half backLit = saturate(dot(-viewDirWS, mainLight.direction) * 0.55h + 0.45h);
                        half topBias = saturate(normalWS.y * 0.45h + 0.65h);
                        half leafVar = lerp(0.76h, 1.24h, leafTransSample);
                        half3 transAlbedo = albedo * half3(1.24h, 1.18h, 0.80h) + albedo * 0.12h;
                        half transWeight = edgeRim * (0.18h + 0.36h * backLit) * topBias * leafVar
                                         * (0.35h + 0.65h * atten) * (1.0h - snowMask * 0.72h);
                        color += mainLight.color * transAlbedo * (transWeight * directAO);
                    }

                    // Retro-reflective road sign paint: stays lit like scenery in daylight while
                    // keeping the yellow face and black corner arrow crisp at night and in shadow.
                    if (isSignFace > 0.5h)
                    {
                        half retro = pow(max(ndotv, 1e-4h), 2.2h);
                        half3 retroFloor = albedo * (0.28h + 0.36h * retro);
                        color = max(color, retroFloor);
                    }

                    // Subtle wet surface sky/sun sheen on rain-slicked upward faces (suppressed under snow).
                    if (activeWet > 0.02h)
                    {
                        half fres = (1.0h - ndotv) * (1.0h - ndotv);
                        half upMask = saturate(normalWS.y * 0.75h + 0.25h);
                        half3 halfDir = SafeNormalize(mainLight.direction + viewDirWS);
                        half wetSpec = pow(max(saturate(dot(normalWS, halfDir)), 1e-4h), 36.0h) * atten * directAO;
                        half3 skySheen = (_CRSkyHorizonColor.a > 0.5h) ? _CRSkyHorizonColor.rgb : ambient;
                        half puddleBoost = 1.0h + saturate((half)_CRPuddle) * 0.45h * smoothstep(0.80h, 0.96h, normalWS.y);
                        color += (skySheen * (fres * 0.26h * puddleBoost) + mainLight.color * (wetSpec * 0.34h)) * (activeWet * upMask * indirectAO);
                    }
                }

                half3 fogged = MixFog(color, input.fogFactor);
                if (isSignFace > 0.5h)
                {
                    // Retro-reflective warning signs stay clearly legible through approach fog,
                    // then blend naturally into horizon fog beyond 115 m.
                    float signDist = length(_WorldSpaceCameraPos.xyz - input.positionWS);
                    float fogPunch = (1.0 - smoothstep(42.0, 115.0, signDist)) * 0.34;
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
