Shader "CartoonRacer/CloudReal"
{
    // Real-look cloud cards (REAL.md section 16). One texture read per pixel.
    // Picture channels: R = sun light, G = sky light, B = light from behind (rim), A = cover.
    // Mesh: POSITION = cloud foot centre, TEXCOORD0 = picture uv, TEXCOORD1 = corner offset in metres
    // (x sideways, y up). The card turns about the vertical axis towards the camera in the vertex shader.
    Properties
    {
        [NoScaleOffset] _MainTex ("Cloud Picture (data)", 2D) = "black" {}
        _SunColor ("Sun Color", Color) = (1, 0.96, 0.88, 1)
        _SkyColor ("Sky Color", Color) = (0.55, 0.66, 0.82, 1)
        _Opacity ("Opacity", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent-10"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ FOG_LINEAR

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _SunColor;
                half4 _SkyColor;
                half  _Opacity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float2 corner     : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half   fogFactor  : TEXCOORD2;
                half3  skyLight   : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;

                float3 centreWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 toCam = _WorldSpaceCameraPos.xyz - centreWS;
                float2 flat = toCam.xz;
                float flatLen = length(flat);
                float2 f = flatLen > 1e-4 ? flat / flatLen : float2(0.0, -1.0);
                // Camera right for a viewer looking along -f (left-handed): (-f.z, 0, f.x).
                float3 right = float3(-f.y, 0.0, f.x);

                float3 posWS = centreWS + right * input.corner.x + float3(0.0, input.corner.y, 0.0);

                output.positionCS = TransformWorldToHClip(posWS);
                output.positionWS = posWS;
                output.uv = input.uv;
                output.fogFactor = (half)ComputeFogFactor(output.positionCS.z);
                output.skyLight = SampleSH(half3(0.0h, 1.0h, 0.0h));
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 pic = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);

                float3 toCloud = input.positionWS - _WorldSpaceCameraPos.xyz;
                float camDist = length(toCloud);
                float3 viewToCloud = toCloud / max(camDist, 1e-4);

                half3 sunDir = (half3)_MainLightPosition.xyz;
                half towardsSun = saturate(dot((half3)viewToCloud, sunDir));
                towardsSun *= towardsSun;
                towardsSun *= towardsSun;

                // Lit by the level's own sun and sky; the two colours of the material are only tints.
                half3 sun = _MainLightColor.rgb * _SunColor.rgb;
                half3 sky = input.skyLight * _SkyColor.rgb;
                half3 color = sun * (pic.r * lerp(0.92h, 0.60h, towardsSun))
                            + sky * (0.42h + 0.58h * pic.g)
                            + sun * (pic.b * pic.b * towardsSun * 0.8h);

            #if defined(FOG_LINEAR)
                // Clouds are far away and bright: haze takes at most half of them.
                half clear = max((half)ComputeFogIntensity(input.fogFactor), 0.50h);
                color = lerp(unity_FogColor.rgb, color, clear);
            #endif

                half nearFade = (half)smoothstep(8.0, 25.0, camDist);
                half alpha = saturate(pic.a * 0.98h * nearFade * _Opacity);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
