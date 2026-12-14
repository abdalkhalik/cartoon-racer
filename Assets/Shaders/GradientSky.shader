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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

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
            CBUFFER_END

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

            float Hash21(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                // Quintic C2-continuous curve removes grid creases across cell borders.
                float2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float2 RotateOctave(float2 p)
            {
                return float2(0.80 * p.x - 0.60 * p.y, 0.60 * p.x + 0.80 * p.y);
            }

            float CloudFbm(float2 p)
            {
                p += float2(19.3, 41.7);
                float v = 0.0;
                v += 0.50 * ValueNoise(p);
                p = RotateOctave(p) * 2.02 + float2(13.1, 7.7);
                v += 0.25 * ValueNoise(p);
                p = RotateOctave(p) * 2.03 + float2(29.3, 19.4);
                v += 0.15 * ValueNoise(p);
                p = RotateOctave(p) * 2.01 + float2(47.2, 11.9);
                v += 0.10 * ValueNoise(p);
                return v;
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

                half3 col;
                if (dir.y >= 0.0)
                {
                    float skyT = 1.0 - pow(1.0 - saturate(dir.y), sharpness);
                    col = lerp(_HorizonColor.rgb, _TopColor.rgb, (half)skyT);
                }
                else
                {
                    float groundT = 1.0 - pow(1.0 - saturate(-dir.y), max(sharpness * 0.75, 1.0));
                    col = lerp(_HorizonColor.rgb, _BottomColor.rgb, (half)groundT);
                }

                // Sun disc and warm atmospheric halo
                float3 sunDir = normalize(_SunDirection.xyz + float3(0.0, 0.0001, 0.0));
                float sunDot = max(0.0, dot(dir, sunDir));
                float sunDist = length(dir - sunDir);
                float sunSize = max(_SunSize, 0.005);

                float halo = pow(sunDot, 10.0) * 0.30 + pow(sunDot, 48.0) * 0.45;
                float disc = 1.0 - smoothstep(sunSize * 0.75, sunSize * 1.15, sunDist);
                float aboveHorizon = smoothstep(-0.06, 0.06, dir.y);
                col += _SunColor.rgb * (half)((halo * 0.65 + disc * 1.45) * aboveHorizon);

                // Soft scrolling FBM clouds projected onto a dome above the horizon
                if (dir.y > 0.01 && _CloudCover > 0.001)
                {
                    float2 uv = dir.xz / (dir.y + 0.25) * _CloudScale;
                    uv += float2(_Time.y * _CloudSpeed, _Time.y * _CloudSpeed * 0.37);

                    float n = CloudFbm(uv);
                    float coverage = saturate(_CloudCover);
                    float cover = 1.0 - coverage;
                    float cloudMask = smoothstep(cover - 0.15, cover + 0.15, n);
                    float horizonFade = smoothstep(0.02, 0.25, dir.y);

                    half sunTint = (half)lerp(0.90, 1.10, saturate(sunDot * 0.6 + 0.4));
                    half3 cloudCol = _CloudColor.rgb * sunTint;
                    half blend = (half)(cloudMask * horizonFade * lerp(0.55, 0.85, coverage));
                    col = lerp(col, cloudCol, blend);
                }

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
