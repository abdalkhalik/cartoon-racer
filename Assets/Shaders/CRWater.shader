Shader "CartoonRacer/Water"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.16, 0.80, 0.82, 1)
        _DeepColor ("Deep Color", Color) = (0.06, 0.32, 0.72, 1)
        _SkyTintColor ("Fresnel Sky Tint", Color) = (0.70, 0.89, 1.0, 1)
        _FoamColor ("Foam Color", Color) = (0.95, 0.98, 1.0, 1)
        _AccentColor ("River Mouth Accent", Color) = (0.30, 0.14, 0.06, 1)
        _SunGlintColor ("Sun Glint Color", Color) = (1.0, 0.97, 0.86, 1)

        _RippleNormalMap ("Ripple Normal Map", 2D) = "bump" {}
        _RippleScale ("Ripple World Scale", Float) = 0.075
        _RippleStrength ("Ripple Strength", Range(0.0, 1.0)) = 0.34
        _RippleSpeedA ("Ripple Scroll A (xy)", Vector) = (0.042, 0.028, 0, 0)
        _RippleSpeedB ("Ripple Scroll B (xy)", Vector) = (-0.031, 0.039, 0, 0)

        _WaveAmp ("Wave Amplitude (max 0.08)", Range(0.0, 0.08)) = 0.055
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

        // World-space crossing wave trains capped strictly at <= 0.08 m so boats never sink or float.
        void EvalWaterWave(float3 posWS, float waveMask, out float heightOffset, out float3 waveNormalWS)
        {
            float amp = min(_WaveAmp, 0.08) * saturate(waveMask);
            float t = _Time.y * _WaveSpeed;

            float p1 = posWS.x * _WaveFreq + posWS.z * (_WaveFreq * 0.62) + t;
            float p2 = posWS.x * (-_WaveFreq * 0.78) + posWS.z * (_WaveFreq * 1.12) - t * 0.83;

            float s1 = sin(p1);
            float c1 = cos(p1);
            float s2 = sin(p2);
            float c2 = cos(p2);

            heightOffset = amp * (0.62 * s1 + 0.38 * s2);

            float dHx = amp * (0.62 * c1 * _WaveFreq + 0.38 * c2 * (-_WaveFreq * 0.78));
            float dHz = amp * (0.62 * c1 * (_WaveFreq * 0.62) + 0.38 * c2 * (_WaveFreq * 1.12));
            waveNormalWS = normalize(float3(-dHx * 2.4, 1.0, -dHz * 2.4));
        }
        ENDHLSL

        // =====================================================================
        //  UNIVERSAL FORWARD — opaque stylized racing water & open sea
        //  Vertex COLOR channels (raw 0..1 masks):
        //    R = depth blend (0 shallow turquoise -> 1 deep blue)
        //    G = edge / object foam mask (0 clear -> 1 foam rim)
        //    B = vertex wave amplitude mask (0 calm -> 1 full <= 0.08 m wave)
        //    A = optional river-mouth accent blend (e.g. chocolate inflow)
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

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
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
                half   waveH       : TEXCOORD4;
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
                EvalWaterWave(posWS, (float)input.color.b, waveOffset, waveNormWS);
                posWS.y += waveOffset;

                VertexPositionInputs posInputs = GetVertexPositionInputs(TransformWorldToObject(posWS));
                float3 combinedNorm = normalize(lerp(baseNormWS, waveNormWS, 0.85));

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = half3(combinedNorm);
                output.color = input.color;
                output.fogFactor = (half)ComputeFogFactor(posInputs.positionCS.z);
                output.waveH = (half)waveOffset;

            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                output.shadowCoord = GetShadowCoord(posInputs);
            #endif

                return output;
            }

            half3 UnpackProceduralNormal(half4 packedVal, half strength)
            {
                half3 n;
                n.xy = (packedVal.rg * 2.0h - 1.0h) * strength;
                n.z = sqrt(max(0.04h, 1.0h - saturate(dot(n.xy, n.xy))));
                return n;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Two scrolling procedural ripple normal layers in world XZ.
                float2 uvA = input.positionWS.xz * _RippleScale + _Time.y * _RippleSpeedA.xy;
                float2 uvB = input.positionWS.xz * (_RippleScale * 1.47) + _Time.y * _RippleSpeedB.xy;
                half3 nA = UnpackProceduralNormal(SAMPLE_TEXTURE2D(_RippleNormalMap, sampler_RippleNormalMap, uvA), _RippleStrength);
                half3 nB = UnpackProceduralNormal(SAMPLE_TEXTURE2D(_RippleNormalMap, sampler_RippleNormalMap, uvB), _RippleStrength * 0.85h);

                half3 baseN = normalize(input.normalWS);
                half3 tang = normalize(cross(half3(0.0h, 0.0h, 1.0h), baseN));
                half3 bitang = cross(baseN, tang);
                half3 rip = normalize(half3(nA.xy + nB.xy, max(0.15h, nA.z * nB.z)));
                half3 normalWS = normalize(tang * rip.x + bitang * rip.y + baseN * rip.z);

                // Depth-style colour blend from shallow turquoise near edges to deep blue in the middle.
                half depthMask = saturate(input.color.r);
                half rippleShift = (rip.x + rip.y) * 0.08h;
                half3 waterAlbedo = lerp(_ShallowColor.rgb, _DeepColor.rgb, saturate(depthMask + rippleShift));

                // Gentle sunlit glow on wave crests in shallow and mid water.
                half crestBoost = saturate(input.waveH * 7.5h + 0.15h) * (1.0h - depthMask * 0.45h);
                waterAlbedo += _ShallowColor.rgb * (crestBoost * 0.11h);

                // Optional river-mouth accent tint (used on Choco Rapids where the chocolate river meets the bay).
                half accentMask = saturate(input.color.a);
                waterAlbedo = lerp(waterAlbedo, _AccentColor.rgb, accentMask);

                // Fresnel sky tint at grazing angles.
                half3 viewDirWS = normalize(half3(GetWorldSpaceViewDir(input.positionWS)));
                half ndotv = saturate(dot(normalWS, viewDirWS));
                half fresnel = pow(1.0h - ndotv, _FresnelPower) * _FresnelStrength;
                waterAlbedo = lerp(waterAlbedo, _SkyTintColor.rgb, saturate(fresnel * (1.0h - accentMask * 0.45h)));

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

                half3 litWater = waterAlbedo * (direct + ambient * 0.92h + 0.10h);

                // Moving sun glint (broad shimmering path + crisp animated sparkle glints).
                half3 halfVec = normalize(mainLight.direction + viewDirWS);
                half ndoth = saturate(dot(normalWS, halfVec));
                half specBroad = pow(ndoth, max(12.0h, _GlintPower * 0.22h)) * 0.30h;
                half specTight = pow(ndoth, _GlintPower) * 1.40h;
                half sparkleNoise = saturate(pow(ndoth, max(16.0h, _GlintPower * 0.55h)) + abs(nA.x - nB.y) * 0.42h);
                half specSpark = smoothstep(0.60h, 0.94h, sparkleNoise) * 0.65h;
                half3 glint = _SunGlintColor.rgb * mainLight.color * ((specBroad + specTight + specSpark) * _GlintIntensity * atten);

                // Animated edge & object foam lines driven by vertex color G.
                half foamMask = saturate(input.color.g);
                half foam = 0.0h;
                if (foamMask > 0.01h)
                {
                    float2 fUV = input.positionWS.xz * _FoamScale;
                    float fn0 = ValueNoise2D(fUV + float2(_Time.y * _FoamSpeed, -_Time.y * _FoamSpeed * 0.63));
                    float fn1 = ValueNoise2D(fUV * 2.15 - float2(_Time.y * _FoamSpeed * 0.71, _Time.y * _FoamSpeed * 0.89));
                    float fPat = fn0 * 0.60 + fn1 * 0.40;

                    float lap = sin(foamMask * 14.0 - _Time.y * 2.5 + fPat * 4.0) * 0.5 + 0.5;
                    float innerRim = smoothstep(0.56, 0.80, (float)foamMask + (fPat - 0.5) * 0.28);
                    float outerLace = smoothstep(0.24, 0.58, (float)foamMask) * smoothstep(0.45, 0.78, lap * 0.52 + fPat * 0.58) * 0.80;
                    foam = saturate((half)max(innerRim, outerLace) * _FoamStrength);
                }

                half3 foamLit = _FoamColor.rgb * (direct * 0.62h + ambient * 0.78h + 0.26h);
                half3 color = lerp(litWater + glint * (1.0h - foam * 0.85h), foamLit, foam);

                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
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
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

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

            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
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

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float waveOffset;
                float3 dummyN;
                EvalWaterWave(posWS, (float)input.color.b, waveOffset, dummyN);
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

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float waveOffset;
                float3 waveNormWS;
                EvalWaterWave(posWS, (float)input.color.b, waveOffset, waveNormWS);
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
