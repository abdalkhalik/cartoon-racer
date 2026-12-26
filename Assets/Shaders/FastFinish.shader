Shader "CartoonRacer/FastFinish"
{
    // The last step of the picture on phones: glow, edge darkening, film-like colours and enlarging to
    // the screen in one light pass. The colours are exactly those of URP's post-processing (ACES or
    // neutral tone mapping, white balance, contrast, colour filter, saturation), but they are worked out
    // once into a table of 32 x 32 x 32 colours instead of again for every pixel of every frame.
    // Driven by FastFinish.cs.

    Properties
    {
        [HideInInspector] _FilmTable ("Film Table", 2D) = "white" {}
        [HideInInspector] _GradeTable ("Grade Table", 2D) = "white" {}
        [HideInInspector] _GlowTex ("Glow", 2D) = "black" {}
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
    #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

    TEXTURE2D(_FilmTable);
    TEXTURE2D(_GradeTable);
    TEXTURE2D(_GlowTex);

    float4 _TableSize;     // 32, 0.5 / 1024, 0.5 / 32, 32 / 31
    float4 _ColorBalance;  // white balance (LMS)
    float4 _ColorFilter;
    float4 _HueSatCon;     // hue shift, saturation, contrast, exposure
    float4 _Film;          // x = tone mapping: 0 none, 1 neutral, 2 ACES
    float4 _GlowPick;      // threshold, soft knee, how much the wide glow counts
    half4  _GlowTint;
    half4  _EdgeColor;
    float4 _Edge;          // centre, strength, softness of the dark edge

    // Reads a colour table that lies as a strip of 32 squares.
    half3 ReadTable(TEXTURE2D_PARAM(table, samplerTable), float3 at)
    {
        float blue = at.z * 31.0;
        float slice = floor(blue);
        float2 uv = at.xy * 31.0 * float2(1.0 / 1024.0, 1.0 / 32.0) + float2(0.5 / 1024.0, 0.5 / 32.0);
        uv.x += slice * (1.0 / 32.0);
        half3 a = SAMPLE_TEXTURE2D_LOD(table, samplerTable, uv, 0.0).rgb;
        half3 b = SAMPLE_TEXTURE2D_LOD(table, samplerTable, uv + float2(1.0 / 32.0, 0.0), 0.0).rgb;
        return lerp(a, b, (half)(blue - slice));
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always
        ZWrite Off
        Cull Off

        // 0: colour grading of already tone mapped colours, as URP's table for "Low Dynamic Range" does it.
        Pass
        {
            Name "GradeTable"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                float3 c = GetLutStripValue(input.texcoord, _TableSize);
                c = max(0.0, LMSToLinear(LinearToLMS(c) * _ColorBalance.xyz)); // cool light gives strong greens less than no red
                float3 l = LinearToLogC(c);
                c = LogCToLinear((l - ACEScc_MIDGRAY) * _HueSatCon.z + ACEScc_MIDGRAY);
                c = max(0.0, c * _ColorFilter.xyz);
                if (abs(_HueSatCon.x) > 0.0001)
                {
                    float3 hsv = RgbToHsv(c);
                    hsv.x = RotateHue(hsv.x + _HueSatCon.x, 0.0, 1.0);
                    c = HsvToRgb(hsv);
                }
                float grey = Luminance(c);
                return half4(saturate(grey + _HueSatCon.y * (c - grey)), 1.0);
            }
            ENDHLSL
        }

        // 1: from the light of the scene to the finished colour of the screen (stored as sRGB).
        Pass
        {
            Name "FilmTable"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                float3 c = max(0.0, LogCToLinear(GetLutStripValue(input.texcoord, _TableSize))) * _HueSatCon.w;
                if (_Film.x > 1.5)
                    c = AcesTonemap(unity_to_ACES(c));
                else if (_Film.x > 0.5)
                    c = NeutralTonemap(c);
                c = ReadTable(TEXTURE2D_ARGS(_GradeTable, sampler_LinearClamp), saturate(c));
                return half4(LinearToSRGB(saturate(c)), 1.0);
            }
            ENDHLSL
        }

        // 2: keeps only what is brighter than the threshold, at a quarter of the size.
        Pass
        {
            Name "GlowPick"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            // One broken pixel ("not a number") must not spread: every comparison with it is false, so it gets dark.
            half3 Tap(float2 uv)
            {
                half3 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0.0).rgb;
                return c > 0.0h ? min(c, 60.0h) : 0.0h;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 o = _BlitTexture_TexelSize.xy;
                half3 c = (Tap(uv - o) + Tap(uv + o) + Tap(uv + float2(o.x, -o.y)) + Tap(uv + float2(-o.x, o.y))) * 0.25h;
                half bright = max(c.r, max(c.g, c.b));
                half soft = clamp(bright - (half)_GlowPick.x + (half)_GlowPick.y, 0.0h, 2.0h * (half)_GlowPick.y);
                soft = soft * soft / (4.0h * (half)_GlowPick.y + 0.001h);
                return half4(c * (max(bright - (half)_GlowPick.x, soft) / max(bright, 0.001h)), 1.0h);
            }
            ENDHLSL
        }

        // 3: half the size, five soft reads.
        Pass
        {
            Name "GlowDown"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 o = _BlitTexture_TexelSize.xy;
                half3 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0.0).rgb * 4.0h;
                c += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv - o, 0.0).rgb;
                c += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + o, 0.0).rgb;
                c += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + float2(o.x, -o.y), 0.0).rgb;
                c += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + float2(-o.x, o.y), 0.0).rgb;
                return half4(c * 0.125h, 1.0h);
            }
            ENDHLSL
        }

        // 4: back to double the size, laid over the finer glow.
        Pass
        {
            Name "GlowUp"
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 o = _BlitTexture_TexelSize.xy;
                half3 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv - o * 0.5, 0.0).rgb;
                c += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + o * 0.5, 0.0).rgb;
                c += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + float2(o.x, -o.y) * 0.5, 0.0).rgb;
                c += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + float2(-o.x, o.y) * 0.5, 0.0).rgb;
                return half4(c * 0.25h, (half)_GlowPick.z);
            }
            ENDHLSL
        }

        // 5: the finished picture.
        Pass
        {
            Name "Finish"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ _CR_GLOW
            #pragma multi_compile_local_fragment _ _CR_ENCODE_SRGB

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                half3 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0.0).rgb;
            #if defined(_CR_GLOW)
                c += SAMPLE_TEXTURE2D_LOD(_GlowTex, sampler_LinearClamp, uv, 0.0).rgb * _GlowTint.rgb;
            #endif
                float2 d = (uv - _Edge.xy) * _Edge.z;
                half clear = (half)exp2(log2(max(1.0 - dot(d, d), 0.00001)) * _Edge.w);
                c *= lerp(_EdgeColor.rgb, half3(1.0h, 1.0h, 1.0h), clear);

                // LinearToLogC, with the numbers put together.
                float3 at = saturate(log2(5.555556 * max(c, 0.0h) + 0.047996) * 0.07349979 + 0.386036);
                half3 o = ReadTable(TEXTURE2D_ARGS(_FilmTable, sampler_LinearClamp), at);
            #if !defined(_CR_ENCODE_SRGB)
                o = o * (o * (o * 0.305306011h + 0.682171111h) + 0.012522878h);
            #endif
                return half4(o, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
