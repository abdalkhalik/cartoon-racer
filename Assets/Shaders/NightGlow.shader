Shader "CartoonRacer/NightGlow"
{
    // Light falling on a surface at night (REAL.md section 17): street lamp pools, neon shine on walls and
    // road edges, crystal and lava light on rock. The light multiplies the picture that is already there
    // (Blend DstColor One), so the stone, asphalt or brick under it keeps its own grain and colour.
    // Mesh: POSITION, COLOR = linear light colour times strength, TEXCOORD0 = distance from the middle (0..1).
    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent-20"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend DstColor One
            ColorMask RGB
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ FOG_LINEAR

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  light      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                half clear = (half)ComputeFogIntensity(ComputeFogFactor(output.positionCS.z));
                output.light = half4((half3)input.color.rgb, clear);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half f = saturate(1.0h - (half)dot(input.uv, input.uv));
                f *= f;
            #if defined(FOG_LINEAR)
                f *= input.light.a;
            #endif
                return half4(input.light.rgb * f, 1.0h);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
