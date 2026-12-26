Shader "CartoonRacer/Ghost"
{
    // The see-through vehicle of the best lap: clear in the middle, brighter towards its outline.
    // In a few places of the models the directions of the corners cancel out. URP's own material made
    // "not a number" of them, and the glow spread that over the whole picture.

    Properties
    {
        _BaseColor ("Colour", Color) = (0.55, 0.94, 1, 0.28)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ FOG_LINEAR

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  normalFog  : TEXCOORD0;
                float3 toEye      : TEXCOORD1;
                half3  light      : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                half3 n = half3(TransformObjectToWorldNormal(input.normalOS));
                output.positionCS = TransformWorldToHClip(posWS);
                output.normalFog = half4(n, (half)ComputeFogFactor(output.positionCS.z));
                output.toEye = _WorldSpaceCameraPos.xyz - posWS;
                output.light = SampleSH(n) + half3(_MainLightColor.rgb) * saturate(dot(n, half3(_MainLightPosition.xyz)));
                return output;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 n = i.normalFog.xyz;
                n.y += 0.01h;
                n *= rsqrt(max(dot(n, n), 0.0001h));
                half3 toEye = half3(i.toEye * rsqrt(max(dot(i.toEye, i.toEye), 0.0001)));
                half edge = 1.0h - abs(dot(n, toEye));
                edge *= edge;
                half own = 0.30h + 0.60h * saturate(dot(i.light, half3(0.3h, 0.5h, 0.2h))); // not dazzling at night
                half3 color = _BaseColor.rgb * (i.light + own * edge);
                return half4(MixFog(color, i.normalFog.w), saturate(_BaseColor.a * (0.75h + 1.5h * edge)));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
