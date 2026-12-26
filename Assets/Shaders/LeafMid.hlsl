#ifndef CARTOON_RACER_LEAF_MID_INCLUDED
#define CARTOON_RACER_LEAF_MID_INCLUDED

// =============================================================================
//  LeafReal at "Medium" (_CR_MID): leaves and grass for middle phones. Many cards lie
//  over each other, so the light is worked out at the corners of the cards and a pixel
//  only needs the leaf picture, the sun shadow and the haze.
// =============================================================================

#include "MidLevel.hlsl"

struct Varyings
{
    float4 positionCS  : SV_POSITION;
    float3 positionWS  : TEXCOORD0;
    float2 uv          : TEXCOORD1;
    half4  color       : TEXCOORD2; // rgb = tint (linear), a = how much of the card is in flower
    half4  ambient     : TEXCOORD3; // rgb = light without the sun, a = fog
    half4  sun         : TEXCOORD4; // rgb = sun on the leaf, a = height on the card
    half4  through     : TEXCOORD5; // rgb = sun shining through the leaf, a = shade
    half3  normalWS    : TEXCOORD6;
#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    float4 shadowCoord : TEXCOORD7;
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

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
    half3 n = half3(TransformObjectToWorldNormal(input.normalOS));

    output.positionCS = posInputs.positionCS;
    output.positionWS = posInputs.positionWS;
    output.normalWS = n;
    output.uv = ComputeLeafAtlasUV(input.uv0);

#if !defined(UNITY_COLORSPACE_GAMMA)
    half3 vc = saturate(input.color.rgb);
    half3 tint = vc * (vc * (vc * 0.305306011h + 0.682171111h) + 0.0125222878h);
#else
    half3 tint = input.color.rgb;
#endif
    float cardNo = input.uv0.z - 100.0;
    half bloom = (half)saturate((cardNo - floor(cardNo + 0.5)) * 4.0);
    output.color = half4(tint * _BaseColor.rgb, bloom);

    half occ = saturate((half)input.uv0.w);
    half open = 1.0h - occ * 0.25h;
    half3 sun = half3(_MainLightColor.rgb) * open;
    half3 sunDir = half3(_MainLightPosition.xyz);
    half3 viewDir = half3(GetWorldSpaceNormalizeViewDir(posInputs.positionWS));

    half against = saturate(-dot(viewDir, sunDir));
    half rim = 1.0h - saturate(dot(n, viewDir));
    half through = against * against * against * 0.52h + against * 0.20h + rim * rim * (0.14h + 0.24h * against);

    output.sun = half4(sun * saturate((dot(n, sunDir) + 0.45h) * 0.6896552h), saturate((half)input.uv0.y));
    output.through = half4(sun * (lerp(half3(1.26h, 1.20h, 0.72h), half3(1.02h, 0.96h, 0.96h), bloom) + 0.08h) * through, occ);
    output.ambient = half4(SampleSH(n) * (1.0h - occ * 0.65h) + CRMidLights(posInputs.positionWS, n, false) * open,
                           (half)ComputeFogFactor(posInputs.positionCS.z));

#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    output.shadowCoord = GetShadowCoord(posInputs);
#endif
    return output;
}

half4 frag(Varyings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

    half4 leaf = SAMPLE_TEXTURE2D(_CRRealLeaves, sampler_CRRealLeaves, i.uv);
    ClipLeafAlpha(leaf.a);

    half petal = saturate(sqrt(dot(leaf.rgb, half3(0.30h, 0.59h, 0.11h))) * 1.9h);
    half3 albedo = saturate(lerp(leaf.rgb, half3(petal, petal, petal), i.color.a) * i.color.rgb);

#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    float4 shadowCoord = i.shadowCoord;
#elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
#else
    float4 shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
#endif
    half shadow = CRMidShadow(shadowCoord, i.positionWS);
    half3 sun = i.sun.rgb * shadow;
    half3 through = i.through.rgb * (0.35h + 0.65h * shadow);
    half3 sheen = half3(0.0h, 0.0h, 0.0h);

    half wet = saturate((half)_CRWet);
    half cover = saturate((half)_CRSnowCover);
    UNITY_BRANCH
    if (max(wet, cover) > 0.001h)
    {
        half3 n = CRMidNormal(i.normalWS);
        albedo *= 1.0h - 0.30h * wet;
        half lies = 0.0h;
        if (cover > 0.001h)
        {
            // Snow lies in clumps on the boughs with green needles between them.
            half sn = CRMidNoise(i.positionWS.xz * 0.22 + float2(7.1, 13.7)) - 0.5h;
            half clump = CRMidNoise(float2((i.positionWS.x + i.positionWS.z) * 0.95, i.positionWS.y * 2.3) + float2(3.7, 19.1)) - 0.5h;
            lies = saturate(smoothstep(0.40h, 0.82h, n.y * 0.62h + i.sun.a * 0.18h + sn * 0.22h + clump * 0.95h) * cover * 1.2h);
            albedo = lerp(albedo, half3(0.72h, 0.78h, 0.86h), lies);
            through *= 1.0h - lies;
        }
        half3 viewDir = half3(GetWorldSpaceNormalizeViewDir(i.positionWS));
        half3 sunDir = half3(_MainLightPosition.xyz);
        sun *= 1.0h - lies * smoothstep(0.0h, 0.75h, saturate(-dot(viewDir, sunDir))) * 0.55h;
        half damp = wet * (1.0h - lies);
        if (damp > 0.02h)
        {
            half nv = dot(n, viewDir);
            half f = 1.0h - saturate(nv);
            half tone = saturate(CRMidLuma(leaf.rgb) * 4.0h);
            half shine = saturate(dot(n, SafeNormalize(sunDir + viewDir)));
            shine *= shine; shine *= shine; shine *= shine; shine *= shine; shine *= shine;
            sheen = (CRMidMirror(reflect(-viewDir, n)) * ((0.04h + 0.24h * f * f * f) * smoothstep(0.0h, 0.45h, nv) * lerp(0.30h, 1.0h, tone))
                    + half3(_MainLightColor.rgb) * (shine * shadow * 0.28h)) * (damp * (1.0h - i.through.a * 0.65h));
        }
    }

    half3 color = albedo * (i.ambient.rgb + sun + through) + sheen;
    return half4(MixFog(color, i.ambient.a), 1.0h);
}

#endif
