Shader "CartoonRacer/GradientSky"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.22, 0.56, 0.96, 1)
        _HorizonColor ("Horizon Color", Color) = (0.74, 0.90, 1.0, 1)
        _BottomColor ("Bottom Color", Color) = (0.36, 0.50, 0.34, 1)
        _HorizonSharpness ("Horizon Sharpness", Range(0.5, 16.0)) = 3.5
        _SunDirection ("Sun Direction", Vector) = (0.35, 0.72, 0.60, 0)
        [HDR] _SunColor ("Sun Color", Color) = (1.0, 0.96, 0.84, 1)
        _SunSize ("Sun Size", Range(0.005, 0.25)) = 0.045
        _CloudColor ("Cloud Color", Color) = (1.0, 0.99, 0.97, 1)
        _CloudCover ("Cloud Cover", Range(0.0, 1.0)) = 0.32
        _CloudScale ("Cloud Scale", Range(0.5, 12.0)) = 2.6
        _CloudSpeed ("Cloud Speed", Range(0.0, 1.0)) = 0.03
        _Overcast ("Weather Overcast", Range(0.0, 1.0)) = 0.0
        _LightningFlash ("Lightning Cloud Glow", Range(0.0, 1.0)) = 0.0
        _BelowDetail ("Below-Horizon Sea/Land Detail", Range(0.0, 1.0)) = 0.0
        _BelowAccentColor ("Below-Horizon Sea/Land Accent", Color) = (0.14, 0.54, 0.84, 1)
        _PhotoSky ("Photo Sky", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Background"
            "Queue" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            Name "GradientSky"

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _CR_LIGHT _CR_MID

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NoisePicture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                float _HorizonSharpness;
                float4 _SunDirection;
                half4 _SunColor;
                float _SunSize;
                half4 _CloudColor;
                float _CloudCover;
                float _CloudScale;
                float _CloudSpeed;
                float _Overcast;
                float _LightningFlash;
                float _BelowDetail;
                half4 _BelowAccentColor;
                float _PhotoSky;
            CBUFFER_END

            TEXTURE2D(_CRRealSky);
            SAMPLER(sampler_CRRealSky);
            float  _CRRealSkyYaw;
            float4 _CRSkyGrade; // x = desaturation, y = haze strength, z = haze height (v = deg / 90)

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDirWS  : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // The same noise picture as in the other shaders, read with a softer curve: no creases in the clouds.
            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = p - i;
                float2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
                return SAMPLE_TEXTURE2D_LOD(_CRNoiseTex, sampler_CRNoiseTex, (i + u + 0.5) * 0.0078125, 0.0).r;
            }

            float2 RotateOctave(float2 p)
            {
                return float2(0.80 * p.x - 0.60 * p.y, 0.60 * p.x + 0.80 * p.y);
            }

            float CloudFbm(float2 p)
            {
                p += float2(19.3, 41.7);
            #if defined(_CR_LIGHT) || defined(_CR_MID)
                float v = 0.66 * ValueNoise(p);
                p = RotateOctave(p) * 2.02 + float2(13.1, 7.7);
                v += 0.34 * ValueNoise(p);
                return v;
            #else
                float v = 0.0;
                v += 0.50 * ValueNoise(p);
                p = RotateOctave(p) * 2.02 + float2(13.1, 7.7);
                v += 0.25 * ValueNoise(p);
                p = RotateOctave(p) * 2.03 + float2(29.3, 19.4);
                v += 0.15 * ValueNoise(p);
                p = RotateOctave(p) * 2.01 + float2(47.2, 11.9);
                v += 0.10 * ValueNoise(p);
                return v;
            #endif
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.viewDirWS = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 dir = normalize(input.viewDirWS);
                float sharpness = max(_HorizonSharpness, 0.25);
                float3 sunDir = normalize(_SunDirection.xyz + float3(0.0, 0.0001, 0.0));
                float sunDot = max(0.0, dot(dir, sunDir));
                // sunDot to the 10th, 48th and 220th, by multiplying: much cheaper on a phone than pow().
                float sun2 = sunDot * sunDot, sun4 = sun2 * sun2, sun8 = sun4 * sun4, sun16 = sun8 * sun8, sun32 = sun16 * sun16;
                float sun10 = sun8 * sun2, sun48 = sun32 * sun16;
                float overcast = saturate(_Overcast);
                bool usePhotoSky = _PhotoSky > 0.5 && dir.y >= 0.0;

                half3 col = half3(0.0h, 0.0h, 0.0h);
                if (!usePhotoSky || overcast > 0.001)
                {
                    if (dir.y >= 0.0)
                    {
                        float skyT = 1.0 - pow(1.0 - saturate(dir.y), sharpness);
                        col = lerp(_HorizonColor.rgb, _TopColor.rgb, (half)skyT);
                    }
                    else
                    {
                        float down = saturate(-dir.y);
                        float groundT = 1.0 - pow(1.0 - down, max(sharpness * 0.75, 1.0));
                        half3 belowCol = _BottomColor.rgb;

                        // Visible distant sea & sunlit land patchwork below plane levels.
                    #if !defined(_CR_LIGHT)
                        if (_BelowDetail > 0.001)
                        {
                            float2 groundUV = dir.xz / (down + 0.14) * 1.15;
                            float landNoise = ValueNoise(groundUV * 1.1 + float2(7.3, 19.1)) * 0.65
                                            + ValueNoise(groundUV * 2.9 + float2(31.4, 5.7)) * 0.35;
                            float coastMask = smoothstep(0.42, 0.60, landNoise);
                            half3 seaCol = _BelowAccentColor.rgb;
                            half3 landCol = _BottomColor.rgb * (half)lerp(0.86, 1.12, ValueNoise(groundUV * 5.2 + float2(11.0, 23.0)));
                            // Soft sun shimmer on the sea far below.
                            float seaGlint = pow(saturate(dot(normalize(float3(dir.x, -dir.y, dir.z)), sunDir)), 24.0) * (1.0 - coastMask) * (1.0 - overcast);
                            half3 surfaceCol = lerp(seaCol, landCol, (half)coastMask) + _SunColor.rgb * (half)(seaGlint * 0.35);
                            // Gentle aerial perspective blends far sea/land smoothly into the horizon.
                            float detailFade = smoothstep(0.015, 0.22, down) * saturate(_BelowDetail);
                            belowCol = lerp(belowCol, surfaceCol, (half)detailFade);
                        }
                    #endif

                        col = lerp(_HorizonColor.rgb, belowCol, (half)groundT);
                    }

                    // Sun disc and warm atmospheric halo (softened naturally by overcast weather).
                    float sunDist = length(dir - sunDir);
                    float sunSize = max(_SunSize, 0.005);

                    float halo = sun10 * 0.30 + sun48 * 0.45;
                    float disc = 1.0 - smoothstep(sunSize * 0.75, sunSize * 1.15, sunDist);
                    float aboveHorizon = smoothstep(-0.06, 0.06, dir.y);
                    float sunVis = (1.0 - overcast * 0.82);
                    col += _SunColor.rgb * (half)((halo * 0.65 * (1.0 - overcast * 0.55) + disc * 1.45 * sunVis) * aboveHorizon);

                    // Soft scrolling FBM clouds projected onto a dome above the horizon with sunlit tops.
                    if (dir.y > 0.01 && _CloudCover > 0.001)
                    {
                        float2 uv = dir.xz / (dir.y + 0.25) * _CloudScale;
                        uv += float2(_Time.y * _CloudSpeed, _Time.y * _CloudSpeed * 0.37);

                        float n = CloudFbm(uv);
                        float coverage = saturate(_CloudCover);
                        float cover = 1.0 - coverage;
                        float cloudMask = smoothstep(cover - 0.15, cover + 0.15, n);
                        float horizonFade = smoothstep(0.02, 0.25, dir.y);

                        // Sculpted lighting: bright sunlit crests, softer cool-tinted undersides.
                        float core = smoothstep(cover, min(1.0, cover + 0.36), n);
                        half sunTint = (half)lerp(0.92, 1.12, saturate(sunDot * 0.55 + 0.45) * (1.0 - overcast * 0.55));
                        half3 cloudBase = lerp(_CloudColor.rgb * half3(0.76h, 0.83h, 0.94h), _CloudColor.rgb * half3(0.56h, 0.62h, 0.72h), (half)overcast);
                        half3 cloudLit = _CloudColor.rgb * sunTint;
                        half3 cloudCol = lerp(cloudBase, cloudLit, (half)lerp(0.32, 1.0, core));

                        // Soft non-strobing sheet-lightning illumination inside storm clouds.
                    #if !defined(_CR_LIGHT)
                        if (_LightningFlash > 0.001)
                        {
                            float flashZone = smoothstep(0.25, 0.85, n) * smoothstep(0.08, 0.55, dir.y);
                            cloudCol += half3(0.62h, 0.74h, 0.96h) * (half)(_LightningFlash * flashZone * 0.95);
                        }
                    #endif

                        half blend = (half)(cloudMask * horizonFade * lerp(0.58, 0.92, coverage));
                        col = lerp(col, cloudCol, blend);
                    }
                }

                if (usePhotoSky)
                {
                    float u = frac(atan2(dir.x, dir.z) * 0.159154943 + _CRRealSkyYaw);
                    float v = saturate(asin(saturate(dir.y)) * 0.636619772);
                    half3 photoCol = SAMPLE_TEXTURE2D_LOD(_CRRealSky, sampler_CRRealSky, float2(u, v), 0.0).rgb;

                    // Desaturate photo sky blue by _CRSkyGrade.x (Baghdad = 0.25 -> 0.20..0.28).
                    half desatBase = saturate((half)_CRSkyGrade.x);
                    half skyLuma = dot(photoCol, half3(0.299h, 0.587h, 0.114h));
                    half blueExcess = saturate((photoCol.b - max(photoCol.r, photoCol.g)) * 2.5h);
                    half desat = saturate(desatBase * lerp(0.80h, 1.12h, blueExcess));
                    photoCol = lerp(photoCol, half3(skyLuma, skyLuma, skyLuma), desat);

                    // Lift the lower horizon band (_CRSkyGrade.z, strength _CRSkyGrade.y) into warm/world haze matching fog.
                    half hazeStrength = saturate((half)_CRSkyGrade.y);
                    float seamH = max(_CRSkyGrade.z, 0.0556);
                    half lowHaze = 1.0h - (half)smoothstep(0.0, seamH, v);
                    half seamBlend = 1.0h - (half)smoothstep(0.0, 0.0556, v);
                    float invV = 1.0 - saturate(v);
                    float invV2 = invV * invV;
                    half highTail = (half)(invV2 * invV2 * 0.14) * hazeStrength;
                    half lowCombined = max(seamBlend, lowHaze * hazeStrength);
                    half hazeAmt = saturate(lowCombined + highTail * (1.0h - lowCombined));
                    photoCol = lerp(photoCol, _HorizonColor.rgb, hazeAmt);

                    // Keep the atmospheric halo and draw a small, very bright (HDR 6x) sun disc with a soft glow.
                    float sunDist = length(dir - sunDir);
                    float sunSize = max(_SunSize, 0.005);
                    float discSize = sunSize * 0.40;
                    float halo = sun10 * 0.28 + sun48 * 0.44;
                    float sun64 = sun32 * sun32;
                    float glow = sun64 * sun64 * sun64 * sun16 * sun8 * sun4 * 1.35;
                    float disc = 1.0 - smoothstep(discSize * 0.65, discSize * 1.25, sunDist);
                    float aboveHorizon = smoothstep(0.0, 0.05, dir.y);
                    float sunVis = 1.0 - overcast * 0.85;
                    photoCol += _SunColor.rgb * (half)((halo * 0.65 * (1.0 - overcast * 0.55) + (glow + disc * 6.0) * sunVis) * aboveHorizon);

                    col = overcast > 0.001 ? lerp(photoCol, col, (half)overcast) : photoCol;
                }

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
