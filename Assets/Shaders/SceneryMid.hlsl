#ifndef CARTOON_RACER_SCENERY_MID_INCLUDED
#define CARTOON_RACER_SCENERY_MID_INCLUDED

// =============================================================================
//  SceneryReal at "Medium" (_CR_MID): the photo houses, trees, walls and streets for
//  middle phones. Same pictures and colours as the full version; relief only near the
//  camera, light from the sky and the warm light from the street at the corners.
// =============================================================================

#define CR_MID_PUDDLES
#include "MidLevel.hlsl"

struct Varyings
{
    float4 positionCS  : SV_POSITION;
    float3 positionWS  : TEXCOORD0;
    half4  normalFog   : TEXCOORD1; // xyz = normal, w = fog
    half4  color       : TEXCOORD2; // rgb = corner colour (linear), a = dark corners, or dust on a street
    float4 uv0         : TEXCOORD3; // xy = picture place, z = picture number, w = number of the sand picture (-1 = none)
    half4  ambient     : TEXCOORD4; // rgb = light from sky and street, a = 1 leaves, 0.5 sign, 0 all else
    half3  puddle      : TEXCOORD5; // street: the nearest puddle and its wave (CRMidNearPuddle)
    half2  wave        : TEXCOORD6;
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
    output.normalFog = half4(n, (half)ComputeFogFactor(posInputs.positionCS.z));

#if !defined(UNITY_COLORSPACE_GAMMA)
    half3 vc = saturate(input.color.rgb);
    output.color.rgb = vc * (vc * (vc * 0.305306011h + 0.682171111h) + 0.0125222878h);
#else
    output.color.rgb = input.color.rgb;
#endif
    output.color.a = saturate((half)input.uv0.w);

    bool world = input.uv0.z < 0.5 && _WorldLayer > 0.5;
    float id = world ? _WorldLayer : input.uv0.z;
    output.uv0 = float4(input.uv0.xy, id > 0.5 ? CRSlot(id) : -1.0, _RoadMode > 0.5h ? CRSlot(9.0) : -1.0);
    if (world)
    {
        output.uv0.xy = posInputs.positionWS.xz / max(_WorldTile, 0.1);
        output.color.a = 0.0h;
    }

    if (_RoadMode > 0.5h)
        CRMidNearPuddle(posInputs.positionWS, 22.0, output.puddle, output.wave);

    half leaf = step(input.color.a, 0.949h);
    half sign = step(0.952h, input.color.a) * step(input.color.a, 0.985h);
    half3 sun = half3(_MainLightColor.rgb);
    half side = saturate(1.0h - n.y) * (1.0h - leaf);
    half warm = saturate((sun.r - sun.b) * 2.5h);
    half3 lift = lerp(half3(1.0h, 1.0h, 1.0h), lerp(half3(1.12h, 1.12h, 1.14h), half3(1.32h, 1.24h, 1.12h), warm), side);
    half low = saturate(1.0h - (half)(max(posInputs.positionWS.y, 0.0) * 0.095));
    output.ambient.rgb = SampleSH(n) * lift
                       + sun * lerp(half3(0.95h, 0.95h, 1.00h), half3(1.05h, 0.92h, 0.72h), warm) * (0.15h * side * low);
    output.ambient.a = leaf + sign * 0.5h;

#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    output.shadowCoord = GetShadowCoord(posInputs);
#endif
    return output;
}

#if defined(_GROUND_STREET)
// A street with sand in its joints, puddles and stones polished by wheels.
void MidStreet(Varyings i, half3 n0, half calm, half height, inout half3 albedo, inout half3 normal, inout half smooth, inout half water, inout half ring)
{
    half dust = i.color.a;
    half cover = 0.0h;
    float2 xz = i.positionWS.xz;
    UNITY_BRANCH
    if (dust > 0.005h)
    {
        half fine = CRMidNoise(xz * 3.4 + float2(11.3, 27.9)) - 0.5h;
        half drift = CRMidNoise(xz * 0.55 + float2(3.1, 15.7)) - 0.5h;
        half soft = saturate(dust * 0.92h + (drift * 0.26h + fine * 0.14h) * smoothstep(0.0h, 0.22h, dust));
        cover = max((1.0h - height) * smoothstep(0.0h, 0.55h, soft) * 0.72h, smoothstep(0.18h, 0.95h, soft - height * 0.28h + fine * 0.18h) * 0.85h);
        cover = min(cover * smoothstep(0.0h, 0.06h, dust), 0.85h);
        half3 sand = half3(0.38h, 0.29h, 0.19h);
        if (i.uv0.w > -0.5)
        {
            half3 photo = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, xz * 0.33333333, i.uv0.w).rgb;
            sand = saturate(sand * (lerp(photo, half3(0.36h, 0.36h, 0.36h), calm) * 2.7777778h));
        }
        albedo = lerp(albedo, sand, cover);
        normal = normalize(lerp(normal, n0, cover * 0.75h));
        smooth = lerp(smooth, 0.16h, cover);
    }
    smooth = min(smooth + 0.18h * (1.0h - smoothstep(0.05h, 0.45h, dust)) * (1.0h - cover), 0.75h);

    half2 wave;
    CRMidPuddle(xz, height, i.puddle, i.wave, water, ring, wave);
    half damp = ring * (1.0h - water);
    albedo *= (1.0h - 0.44h * damp) * (1.0h - 0.65h * water);
    smooth = lerp(lerp(smooth, max(smooth, 0.62h), damp), 0.95h, water);
    normal = normalize(lerp(normal, n0 + half3(wave.x, 0.0h, wave.y), water));
}
#endif

half4 frag(Varyings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

    float3 posWS = i.positionWS;
    float3 toEye = _WorldSpaceCameraPos.xyz - posWS;
    float dist = length(toEye);
    half3 viewDir = half3(toEye * rcp(max(dist, 0.001)));
    half3 n0 = CRMidNormal(i.normalFog.xyz);
    half leaf = step(0.75h, i.ambient.a);
    half sign = step(0.25h, i.ambient.a) - leaf;

    float3 dp1 = ddx(posWS), dp2 = ddy(posWS);
    float2 du1 = ddx(i.uv0.xy), du2 = ddy(i.uv0.xy);

    half3 albedo = i.color.rgb * _BaseColor.rgb;
    half3 normal = n0;
    half smooth = lerp(0.20h, 0.12h, leaf);
    half height = 0.484h;
    half calm = (half)smoothstep(18.0, 36.0, dist) * 0.20h;
    bool photoOn = i.uv0.z > -0.5;

    UNITY_BRANCH
    if (photoOn)
    {
        half3 photo = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, i.uv0.xy, i.uv0.z).rgb;
        height = saturate((CRMidLuma(photo) - 0.14h) * 2.2h);
        albedo = saturate(albedo * (lerp(photo, half3(0.36h, 0.36h, 0.36h), calm) * 2.7777778h));

        half relief = _NormalStrength * (half)(1.0 - smoothstep(12.0, 44.0, dist));
        UNITY_BRANCH
        if (relief > 0.01h)
        {
            half3 detail = SAMPLE_TEXTURE2D_ARRAY(_CRRealDetail, sampler_CRRealDetail, i.uv0.xy, i.uv0.z).rgb;
            half2 xy = (detail.rg * 2.0h - 1.0h) * relief;
            float side = du1.x * du2.y - du1.y * du2.x;
            float3 t = dp1 * du2.y - dp2 * du1.y;
            float3 b = dp2 * du1.x - dp1 * du2.x;
            float s = (side > 0.0 ? 1.0 : -1.0) * rsqrt(max(max(dot(t, t), dot(b, b)), 1e-20));
            normal = SafeNormalize(n0 + half3(t * (s * xy.x) + b * (s * xy.y)));
            smooth = lerp(smooth, min(detail.b, 0.75h), saturate(relief * 2.0h));
        }
    }

    // Light and dark leaves, and wide light and dark places on everything else.
    float2 place = leaf > 0.5h ? posWS.xz * 2.35 + float2(posWS.y * 1.45, -posWS.y * 1.25)
                               : posWS.xz * 0.09 + float2(posWS.y * 0.066, -posWS.y * 0.053);
    half spot = CRMidNoise(place) - 0.5h;
    half nearLeaf = leaf * (half)(1.0 - smoothstep(26.0, 88.0, dist));
    half wide = (1.0h - leaf) * (1.0h - sign) * _MacroStrength;
    half bright = spot * (0.34h * nearLeaf + 0.17h * wide);
    half warm = spot * 0.045h * wide;
    albedo = saturate(albedo * half3(1.0h + bright + warm, 1.0h + bright + warm * 0.2h, 1.0h + bright - warm));
    if (!photoOn)
        normal = normalize(normal + half3(spot, spot * 0.4h, -spot) * (0.24h * nearLeaf));

    half water = 0.0h, ring = 0.0h;
    half occ = i.color.a;
#if defined(_GROUND_STREET)
    MidStreet(i, n0, calm, height, albedo, normal, smooth, water, ring);
    occ = 0.0h;
#endif

    // Rain and snow.
    half through = leaf; // snow on the leaves keeps the sun from shining through them
    half wet = saturate((half)_CRWet);
    half cover = saturate((half)_CRSnowCover);
    UNITY_BRANCH
    if (wet > 0.001h)
    {
        half soak = wet * saturate(n0.y * 0.55h + 0.55h) * (1.0h - sign * 0.65h) * (1.0h - max(water, ring));
        albedo *= 1.0h - 0.36h * soak;
        smooth = lerp(smooth, max(smooth, 0.80h), soak);
#if defined(_GROUND_STREET)
        half pools = saturate((half)_CRPuddle);
        if (pools > 0.005h)
        {
            half edge = lerp(0.84h, 0.42h, pools);
            half more = max(smoothstep(edge - 0.06h, edge + 0.05h, 0.5h - spot) * smoothstep(0.66h, 0.92h, n0.y) - water, 0.0h);
            albedo *= 1.0h - 0.45h * more;
            smooth = lerp(smooth, 0.95h, more);
            normal = normalize(lerp(normal, n0, more));
            water += more;
        }
        half rain = saturate((half)_CRRain) * water * (half)(1.0 - smoothstep(18.0, 45.0, dist));
        if (rain > 0.01h)
        {
            half2 rip = half2(RainRippleCell(posWS.xz, 1.35, 0.95, 3.1)) * (rain * 0.14h);
            normal = normalize(normal + half3(rip.x, 0.0h, rip.y));
        }
#endif
    }
    UNITY_BRANCH
    if (cover > 0.001h)
    {
        half lies = smoothstep(0.45h, 0.84h, n0.y + (CRMidNoise(posWS.xz * 0.14 + float2(7.1, 13.7)) - 0.5h) * 0.24h);
        lies = saturate(lies * cover * 1.15h);
        albedo = lerp(albedo, half3(0.88h, 0.93h, 0.98h), lies);
        smooth = lerp(smooth, 0.28h, lies);
        water *= 1.0h - lies;
        ring *= 1.0h - lies;
        wet *= 1.0h - lies;
        through *= 1.0h - lies * 0.72h;
    }

    // Light.
#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    float4 shadowCoord = i.shadowCoord;
#elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    float4 shadowCoord = TransformWorldToShadowCoord(posWS);
#else
    float4 shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
#endif
    half shadow = CRMidShadow(shadowCoord, posWS);
    half3 sunDir = half3(_MainLightPosition.xyz);
    half3 sun = half3(_MainLightColor.rgb);
    half nl = dot(normal, sunDir);
    half lit = shadow * (1.0h - occ * 0.25h);
    half direct = saturate(lerp(nl, nl * 0.69h + 0.31h, leaf)) * lit;

    half3 light = sun * direct + i.ambient.rgb * (1.0h - occ) + CRMidLights(posWS, normal, false);

    half f = 1.0h - saturate(dot(normal, viewDir));
    half f2 = f * f;
    half f5 = f2 * f2 * f;
    half waterF = 0.02h + 0.98h * f5;

    // Sun shining through the leaves at their edges.
    light += sun * half3(1.36h, 1.30h, 0.92h) * (through * f2 * (0.30h + 0.18h * saturate(-dot(viewDir, sunDir))) * (0.35h + 0.65h * shadow) * (1.0h + spot));

    half3 color = albedo * light * (1.0h - waterF * water) + _EmissionColor.rgb * i.color.rgb;

    half rough = 1.0h - smooth;
    rough = max(rough * rough, 0.035h);
    color += sun * (CRSunGlint(normal, sunDir, viewDir, rough, rough * rough, 16.0) * saturate(nl) * lit * lerp(0.04h, 0.02h, water));

    color = lerp(color, max(color, albedo * (0.28h + 0.36h * (1.0h - f) * (1.0h - f))), sign);

    half damp = max(wet, ring);
    UNITY_BRANCH
    if (smooth > 0.35h || damp > 0.02h)
    {
        half3 r = reflect(-viewDir, normal);
        half much = lerp(lerp(0.04h, max(smooth * 0.52h, 0.04h), f5) * saturate((smooth - 0.20h) * 1.25h), waterF, water);
        color += CRMidMirror(r) * (much * (1.0h - occ));
        half glint = pow(max(saturate(dot(r, sunDir)), 0.001h), lerp(36.0h, 120.0h, smooth)) * lit;
        color += sun * (glint * (water * 1.25h + damp * 0.20h * (1.0h - water)));
    }

    color = MixFog(color, i.normalFog.w);
    return half4(color, 1.0h);
}

#endif
