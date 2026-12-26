#ifndef CARTOON_RACER_GROUND_MID_INCLUDED
#define CARTOON_RACER_GROUND_MID_INCLUDED

// =============================================================================
//  GroundReal at "Medium" (_CR_MID): the same photo ground and roads for middle phones.
//  Same pictures, colours, layers and world details as the full version, in a short form:
//  relief only near the camera, sky light from the triangle corners, one beam of light.
// =============================================================================

#define CR_MID_PUDDLES
#include "MidLevel.hlsl"

// Every kind of ground has its own short program (Scripts/Look/GroundPrograms.cs picks it):
// on phones the parts that never run cost time as well. Without a word everything is in.
#if defined(_GROUND_ROAD)
    #define MID_ROAD
#elif defined(_GROUND_PLAIN)
    #define MID_TERRAIN
#elif defined(_GROUND_SLABS)
    #define MID_TERRAIN
    #define MID_SLABS
#elif defined(_GROUND_WILD)
    #define MID_TERRAIN
    #define MID_WILD
#else
    #define MID_ROAD
    #define MID_TERRAIN
    #define MID_SLABS
    #define MID_WILD
#endif

struct Varyings
{
    float4 positionCS  : SV_POSITION;
    float3 positionWS  : TEXCOORD0;
    half4  normalFog   : TEXCOORD1; // xyz = normal, w = fog
    half4  color       : TEXCOORD2; // rgb = corner colour (linear), a = shade (terrain) or edge (road)
    float4 uv0         : TEXCOORD3; // road: picture place xy, dust, wheel track; terrain: road side, patch
    half4  kindA       : TEXCOORD4; // road layer A is asphalt, soft, mud, snow
    half4  kindB       : TEXCOORD5; // road layer B is asphalt, soft, mud, snow
    half4  extra       : TEXCOORD6; // road: share of layer B, A is ice, B is ice, sun patches of a wood
    half3  ambient     : TEXCOORD7;
    float4 slots       : TEXCOORD8; // picture numbers of the layers (-1 = none); road: zw = wave of the puddle
    half3  puddle      : TEXCOORD9; // road: the nearest puddle (CRMidNearPuddle)
#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    float4 shadowCoord : TEXCOORD10;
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
    half3 normalWS = half3(TransformObjectToWorldNormal(input.normalOS));

    output.positionCS = posInputs.positionCS;
    output.positionWS = posInputs.positionWS;
    output.normalFog = half4(normalWS, (half)ComputeFogFactor(posInputs.positionCS.z));
    output.ambient = SampleSH(normalWS);

#if !defined(UNITY_COLORSPACE_GAMMA)
    half3 vc = saturate(input.color.rgb);
    output.color.rgb = vc * (vc * (vc * 0.305306011h + 0.682171111h) + 0.0125222878h);
#else
    output.color.rgb = input.color.rgb;
#endif

    if (_GroundMode < 0.5h)
    {
        int idA = (int)floor(input.uv0.z + 0.5);
        int idB = (int)floor(input.uv1.x + 0.5);
        output.color.a = saturate((half)input.uv1.w);
        output.uv0 = float4(input.uv0.xy, saturate(input.uv0.w), saturate(input.uv1.z));
        output.kindA = half4(IsAsphaltLayer(idA), IsSoftRoadLayer(idA), IsMudLayer(idA), IsSnowLayer(idA));
        output.kindB = half4(IsAsphaltLayer(idB), IsSoftRoadLayer(idB), IsMudLayer(idB), IsSnowLayer(idB));
        output.extra = half4(saturate((half)input.uv1.y), IsIceLayer(idA), IsIceLayer(idB),
                             (idB == 17 && (idA == 19 || idA == 18)) ? 1.0h : 0.0h);
        half2 wave;
        CRMidNearPuddle(posInputs.positionWS, 12.9, output.puddle, wave);
        output.slots = float4(input.uv0.z > 0.5 ? CRSlot(input.uv0.z) : -1.0,
                              input.uv1.x > 0.5 ? CRSlot(input.uv1.x) : -1.0, wave);
    }
    else
    {
        output.color.a = saturate((half)input.uv0.w);
        output.uv0 = float4(input.uv0.xy, 0.0, 0.0);
        output.slots = float4(_LayerNear  > 0.5 ? CRSlot(_LayerNear)  : -1.0,
                              _LayerMain  > 0.5 ? CRSlot(_LayerMain)  : -1.0,
                              _LayerSteep > 0.5 ? CRSlot(_LayerSteep) : -1.0,
                              _LayerPatch > 0.5 ? CRSlot(_LayerPatch) : -1.0);
    }

#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    output.shadowCoord = GetShadowCoord(posInputs);
#endif
    return output;
}

// What the ground looks like at one place, before light falls on it.
struct MidGround
{
    half3 albedo;
    half3 normal;
    half3 emission;
    half  smooth;
    half  occ;
    half  height;   // light places of the photo stand up, dark ones are joints
    half  puddle;   // standing water
    half  wetMore;  // damp places of a world
    half  wetLess;  // places that never get wet
    half  ice;
    half  snow;     // snow layers glitter
    half  sunPatch; // sun through the trees of a wood
};

// One photo with a second, seven times larger look at it, so that the tiles do not show.
half3 MidPhoto(float2 uv, float slot, half calm, out half height)
{
    half3 photo = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, uv, slot).rgb;
    half3 wide = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, uv * 0.14285714, slot).rgb;
    photo = lerp(photo, wide, 0.21h) * lerp(1.0h, clamp(CRMidLuma(wide) * 2.7777778h, 0.73h, 1.31h), 0.36h);
    height = saturate((CRMidLuma(photo) - 0.14h) * 2.2h);
    return lerp(photo, half3(0.36h, 0.36h, 0.36h), calm) * 2.7777778h;
}

half3 MidPhotoOnce(float2 uv, float slot, half calm, out half height)
{
    half3 photo = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, uv, slot).rgb;
    height = saturate((CRMidLuma(photo) - 0.14h) * 2.2h);
    return lerp(photo, half3(0.36h, 0.36h, 0.36h), calm) * 2.7777778h;
}

#if defined(MID_ROAD)
void MidRoad(Varyings i, half3 n0, float dist, half calm, half relief, half nLarge, half nMacro, half nMid, inout MidGround g)
{
    float2 uvA = i.uv0.xy;
    float3 dp1 = ddx(i.positionWS), dp2 = ddy(i.positionWS);
    float2 du1 = ddx(uvA), du2 = ddy(uvA);
    half wheel = (half)i.uv0.w;

    half hA;
    half3 photoA = MidPhoto(uvA, i.slots.x, calm, hA);
    half3 detail = SAMPLE_TEXTURE2D_ARRAY(_CRRealDetail, sampler_CRRealDetail, uvA, i.slots.x).rgb;
    g.albedo = saturate(_TintNear.rgb * i.color.rgb * photoA);
    g.smooth = min(detail.b, 0.80h);
    g.height = hA;

    // The verge creeps over the road edge, into the joints first.
    half share = i.extra.x;
    share = saturate(share + ((nMid - 0.5h) * 0.24h + (nMacro - 0.5h) * 0.16h) * smoothstep(0.0h, 0.18h, share));
    half mixB = 0.0h;
    UNITY_BRANCH
    if (i.slots.y > -0.5 && share > 0.01h)
    {
        half hB;
        half3 photoB = MidPhotoOnce(uvA * (_TileNear / max(_TileMain, 0.1)), i.slots.y, calm, hB);
        mixB = smoothstep(-0.18h, 0.18h, hB - hA + (share * 2.0h - 1.0h) * 1.15h) * smoothstep(0.0h, 0.05h, share);
        g.albedo = lerp(g.albedo, saturate(_TintMain.rgb * i.color.rgb * photoB), mixB);
        g.smooth = lerp(g.smooth, 0.20h, mixB);
        g.height = lerp(hA, hB, mixB);
    }

    half4 kind = lerp(i.kindA, i.kindB, mixB);
    relief *= (1.0h - mixB * 0.8h) * (1.0h - wheel * (kind.y * 0.30h + kind.z * 0.55h));
    if (relief > 0.01h)
    {
        half2 xy = (detail.rg * 2.0h - 1.0h) * relief;
        float side = du1.x * du2.y - du1.y * du2.x;
        float3 t = dp1 * du2.y - dp2 * du1.y;
        float3 b = dp2 * du1.x - dp1 * du2.x;
        float s = (side > 0.0 ? 1.0 : -1.0) * rsqrt(max(max(dot(t, t), dot(b, b)), 1e-20));
        g.normal = SafeNormalize(g.normal + half3(t * (s * xy.x) + b * (s * xy.y)));
    }

    // Asphalt: worn patches, sealed cracks, dark smooth wheel lines.
    half patchy = smoothstep(0.50h, 0.78h, nMacro * 0.7h + nLarge * 0.3h) * kind.x;
    half crack = (1.0h - smoothstep(0.0h, 0.032h, abs(nMid - 0.5h))) * smoothstep(0.46h, 0.68h, nMacro)
               * (half)(1.0 - smoothstep(18.0, 62.0, dist)) * kind.x;
    half mud = saturate(wheel * 1.15h + smoothstep(0.55h, 0.82h, nMacro) * 0.35h) * kind.z;
    g.albedo *= (1.0h - 0.105h * patchy) * (1.0h - 0.426h * crack) * (1.0h - 0.46h * mud)
              * (1.0h - wheel * (0.17h * kind.x + 0.22h * kind.y));
    g.albedo *= lerp(half3(1.0h, 1.0h, 1.0h), half3(0.917h, 0.953h, 1.0h), wheel * kind.w);
    g.smooth = min(g.smooth + patchy * 0.05h + crack * 0.25h + wheel * (0.15h * kind.x + 0.09h * kind.y), 0.76h);
    g.smooth = lerp(g.smooth, max(g.smooth, 0.84h), mud);
    g.smooth = lerp(g.smooth, max(g.smooth, 0.46h), wheel * kind.w);
    g.snow = kind.w;
    g.ice = lerp(i.extra.y, i.extra.z, mixB);

    // Dust settles in the joints first.
    half dust = saturate((half)i.uv0.z * 0.92h + (nMid - 0.5h) * 0.18h * smoothstep(0.0h, 0.20h, (half)i.uv0.z));
    half veil = min(max((1.0h - g.height) * smoothstep(0.0h, 0.55h, dust) * 0.65h,
                        smoothstep(0.22h, 0.96h, dust - g.height * 0.25h) * 0.72h), 0.72h);
    g.albedo = lerp(g.albedo, _DustColor.rgb, veil);
    g.smooth *= 1.0h - 0.45h * veil;
    g.occ = i.color.a * 0.10h;

    UNITY_BRANCH
    if (i.extra.w > 0.5h)
    {
        float2 xz = i.positionWS.xz;
        half sun = CRMidNoise(xz * 0.030 + float2(13.7, 5.1)) * 0.66h + CRMidNoise(xz * 0.082 - float2(7.2, 21.4)) * 0.34h;
        g.sunPatch = smoothstep(0.58h, 0.84h, sun) * (0.65h + 0.35h * smoothstep(0.32h, 0.74h, nMid));
    }

    half water, ring;
    half2 wave;
    CRMidPuddle(i.positionWS.xz, g.height, i.puddle, (half2)i.slots.zw, water, ring, wave);
    half damp = ring * (1.0h - water);
    g.albedo *= (1.0h - 0.44h * damp) * (1.0h - 0.65h * water);
    g.smooth = lerp(lerp(g.smooth, max(g.smooth, 0.64h), damp), 0.95h, water);
    g.normal = SafeNormalize(lerp(g.normal, n0 + half3(wave.x, 0.0h, wave.y), water));
    g.puddle = water;
    g.wetMore = ring;
}
#endif

#if defined(MID_SLABS)
// Robot Factory and Steel Yard: 5 m concrete slabs. Neon city: 1.2 m paving stones.
void MidSlabs(Varyings i, half3 n0, float dist, half nLarge, half nMacro, half nMid, inout MidGround g)
{
    float2 xz = i.positionWS.xz;
    half beside = (half)i.uv0.x;
    bool city = _LayerNear < 6.5;
    if (_LayerMain > 38.5 && _LayerMain < 39.5 && (city ? _LayerNear > 5.5 : (_LayerNear > 36.5 && _LayerNear < 37.5)))
    {
        half level = smoothstep(0.71h, 0.94h, n0.y);
        float2 s = xz * (city ? 0.8333333 : 0.20);
        if (city) s.x += frac(floor(s.y) * 0.5);
        float2 cell = floor(s);
        half2 loc = half2(s - cell - 0.5);
        half2 off = abs(loc);
        half size = city ? 1.2h : 5.0h;
        half edge = (0.5h - max(off.x, off.y)) * size;
        half rnd = (half)Hash21(cell + float2(3.7, 11.3));
        half farFade = (half)(1.0 - (city ? smoothstep(26.0, 96.0, dist) : smoothstep(45.0, 145.0, dist))) * level;
        half jointW = city ? (half)lerp(0.034, 0.085, smoothstep(10.0, 62.0, dist)) : (half)lerp(0.085, 0.19, smoothstep(14.0, 95.0, dist));

        if (city)
        {
            half l = CRMidLuma(g.albedo) * 0.54h;
            g.albedo = lerp(g.albedo, half3(l * 0.94h, l * 0.96h, l * 1.02h), 0.86h) * lerp(1.0h, 0.78h + 0.38h * rnd, farFade * 0.9h);
        }
        else
        {
            g.albedo *= lerp(half3(0.95h, 0.97h, 1.02h), half3(1.04h, 1.01h, 0.95h), frac(rnd * 7.0h)) * (0.84h + 0.28h * rnd);
            half oil = smoothstep(0.50h, 0.80h, CRMidNoise(xz * 0.042 + float2(41.2, 13.7)) * 0.58h + nLarge * 0.42h);
            half rust = smoothstep(0.58h, 0.84h, CRMidNoise(xz * 0.068 + float2(7.4, 53.1)) * 0.65h + nMacro * 0.35h) * (1.0h - oil * 0.5h);
            g.albedo *= lerp(half3(1.0h, 1.0h, 1.0h), half3(0.50h, 0.49h, 0.47h), oil * 0.78h)
                      * lerp(half3(1.0h, 1.0h, 1.0h), half3(0.84h, 0.62h, 0.44h), rust * 0.55h);
            g.smooth = lerp(g.smooth, max(g.smooth, 0.50h), oil * 0.65h * level);
        }

        half joint = (1.0h - smoothstep(0.012h, jointW, edge)) * farFade;
        half slant = (1.0h - smoothstep(0.015h, jointW * 2.0h, edge)) * farFade * 0.24h;
        g.albedo *= 1.0h - (city ? 0.70h : 0.64h) * joint;
        g.occ = max(g.occ, joint * 0.36h);
        g.normal.x += off.x > off.y ? sign(loc.x) * slant : 0.0h;
        g.normal.z += off.x > off.y ? 0.0h : sign(loc.y) * slant;

        half keep = 1.0h;
        if (city)
        {
            // Granite kerb stones right beside the road.
            half kerb = smoothstep(0.76h, 0.84h, beside) * (1.0h - smoothstep(0.95h, 0.995h, beside)) * level;
            float along = (xz.x + xz.y) * 1.11;
            half gap = 1.0h - smoothstep(0.012h, 0.055h, 0.5h - abs((half)frac(along) - 0.5h));
            half shade = 1.0h - smoothstep(0.0h, 0.045h, abs(beside - 0.81h));
            g.albedo = lerp(g.albedo, half3(0.18h, 0.19h, 0.21h), kerb * 0.82h);
            g.albedo *= 1.0h - 0.66h * max(gap * kerb, shade * level) * farFade;
            keep = 1.0h - kerb * 0.75h;
        }
        else
        {
            // Weeds in the joints.
            half weed = (1.0h - smoothstep(0.025h, 0.26h, edge)) * smoothstep(0.50h, 0.78h, nMid * 0.6h + CRMidNoise(xz * 2.10 + float2(21.4, 3.7)) * 0.4h)
                      * (half)(1.0 - smoothstep(28.0, 92.0, dist)) * level;
            g.albedo = lerp(g.albedo, lerp(half3(0.11h, 0.16h, 0.055h), half3(0.19h, 0.19h, 0.08h), nMacro), weed * 0.85h);
            keep = 1.0h - weed;
        }

        // Damp places and standing water.
        half wetN = city ? CRMidNoise(xz * 0.19 + float2(7.7, 19.3)) * 0.62h + nMid * 0.38h
                         : CRMidNoise(xz * 0.13 + float2(11.3, 29.7)) * 0.64h + nMid * 0.36h + beside * 0.14h;
        half damp = smoothstep(0.46h, 0.69h, wetN) * level * (city ? 1.0h : saturate(beside * 1.4h + 0.22h));
        half water = (city ? smoothstep(0.64h, 0.78h, wetN) : smoothstep(0.65h, 0.77h, wetN)) * level * keep;
        g.albedo *= (1.0h - (city ? 0.50h : 0.44h) * damp) * (1.0h - 0.64h * water);
        g.smooth = lerp(city ? min(g.smooth, 0.42h) : g.smooth, city ? 0.86h : max(g.smooth, 0.74h), damp);
        g.smooth = lerp(g.smooth, 0.95h, water);
        g.normal = normalize(lerp(g.normal, n0, water * 0.9h));
        g.wetMore = damp * 0.85h;
        g.wetLess = city ? (1.0h - damp) * 0.65h : 0.0h;
        g.puddle = water;
    }
}
#endif

#if defined(MID_WILD)
// Mine, volcano and candy land. Only one of them is ever used by a material.
void MidWild(Varyings i, half3 n0, float dist, half nLarge, half nMacro, half nMid, inout MidGround g)
{
    float2 xz = i.positionWS.xz;
    half beside = (half)i.uv0.x;
    int idNear = (int)(_LayerNear + 0.5);
    int idMain = (int)(_LayerMain + 0.5);

    if (idNear == 21 && idMain == 20)
    {
        // Mine: broken brown rock and gravel.
        half pool = saturate((i.color.g - i.color.r) * 3.5h);
        half l = CRMidLuma(g.albedo);
        half3 rock = l * lerp(half3(0.929h, 0.817h, 0.671h), half3(1.017h, 0.722h, 0.508h), smoothstep(0.56h, 0.82h, nLarge) * 0.42h);
        g.albedo = lerp(rock, g.albedo, pool * 0.55h);
        float y = i.positionWS.y;
        half2 tilt = half2(CRMidNoise(xz * 0.38 + float2(y * 0.48, 3.1)), CRMidNoise(xz * 1.12 - float2(7.3, y * 0.62)));
        half2 f = abs(tilt * 2.0h - 1.0h);
        half crevice = 1.0h - smoothstep(0.05h, 0.34h, min(f.x, f.y));
        half grit = (half)(1.0 - smoothstep(14.0, 56.0, dist)) * (0.40h + 0.60h * beside);
        g.albedo *= (0.64h + 0.30h * f.x + 0.22h * f.y) * (1.0h - 0.385h * crevice)
                  * lerp(1.0h, 0.78h + 0.42h * CRMidNoise(xz * 3.6 + float2(13.1, 29.4)), grit);
        g.occ = max(g.occ, crevice * 0.32h);
        tilt = (tilt - 0.5h) * (half)lerp(0.62, 0.26, smoothstep(20.0, 85.0, dist));
        g.normal = normalize(g.normal + half3(tilt.x, 0.0h, tilt.y));
        g.smooth = min(g.smooth, lerp(0.18h, 0.34h, crevice));
        g.wetLess = (1.0h - crevice * 0.65h) * (1.0h - pool);
    }
    else if (idNear == 30 && idMain == 21)
    {
        // Volcano: cooled crust with seams, ash in the hollows, glowing cracks in the lowest places.
        half crustArea = 1.0h - smoothstep(0.15h, 0.55h, (half)i.uv0.y);
        half fade = (half)(1.0 - smoothstep(32.0, 125.0, dist));
        float2 cp = xz * 0.42 + float2(nMacro * 3.4, nLarge * 4.1);
        half cA = CRMidNoise(cp), cB = CRMidNoise(cp * 2.7 + float2(13.1, 4.7));
        half seam = max(1.0h - smoothstep(0.010h, 0.060h, abs(cA - 0.5h)), (1.0h - smoothstep(0.008h, 0.050h, abs(cB - 0.5h))) * 0.65h) * fade;
        half ridge = saturate(cA * 0.55h + cB * 0.60h);
        g.albedo *= lerp(1.0h, lerp(0.52h, 0.86h, ridge) * (1.0h - 0.58h * seam), crustArea * 0.92h);
        g.smooth = lerp(g.smooth, lerp(0.10h, 0.28h, ridge * fade), crustArea);
        half lean = 0.42h * fade * crustArea;
        g.normal = normalize(g.normal + half3((cA - 0.5h) * lean, 0.0h, (cB - 0.5h) * lean));
        half ash = saturate(((1.0h - ridge) * 0.68h * smoothstep(0.32h, 0.72h, 1.0h - nMacro) + smoothstep(0.56h, 0.84h, 1.0h - nLarge) * 0.58h)
                            * smoothstep(0.66h, 0.94h, n0.y)) * crustArea;
        g.albedo = lerp(g.albedo, half3(0.24h, 0.22h, 0.21h) * (0.88h + 0.22h * nMid), ash * 0.78h);
        g.smooth = lerp(g.smooth, 0.07h, ash);
        half heat = saturate((i.color.r - max(i.color.g, i.color.b)) * 4.5h);
        half off = 1.0h - smoothstep(0.20h, 0.55h, beside * (1.0h - heat));
        half low = smoothstep(0.86h, 0.98h, n0.y) * smoothstep(0.64h, 0.86h, 1.0h - nLarge);
        half gate = saturate(max(heat * 1.15h, low * 0.90h)) * crustArea * off * (half)(1.0 - smoothstep(52.0, 145.0, dist));
        UNITY_BRANCH
        if (gate > 0.01h)
        {
            float2 q = xz * 0.34 + float2(nMacro * 2.1 - 1.05, nMid * 0.82 - 0.41);
            half w = (half)lerp(0.018, 0.044, smoothstep(16.0, 82.0, dist));
            half thin = max(1.0h - smoothstep(0.004h, w, abs(CRMidNoise(q) - 0.5h)),
                            (1.0h - smoothstep(0.004h, w * 0.75h, abs(CRMidNoise(q * 1.73 + float2(19.4, 7.2)) - 0.5h))) * 0.70h);
            half glow = thin * gate * smoothstep(0.34h, 0.76h, nMid * 0.5h + CRMidNoise(xz * 0.19 + float2(3.7, 29.1)) * 0.5h);
            g.emission = lerp(half3(2.35h, 0.30h, 0.02h), half3(4.10h, 1.30h, 0.15h), smoothstep(0.45h, 0.92h, glow)) * glow;
        }
    }
    else if (idNear == 53 && idMain == 51)
    {
        // Candy worlds: white and pink icing with mint places.
        half icing = smoothstep(0.64h, 0.88h, n0.y) * smoothstep(0.06h, 0.19h, CRMidLuma(i.color.rgb));
        half grain = clamp(CRMidLuma(g.albedo) * 2.15h, 0.84h, 1.18h);
        float2 sw = xz * 0.075;
        float turn = (sw.x * 1.35 + sw.y * 1.10) * 3.1 + ValueNoise2D(sw * 1.80 + float2(nLarge * 2.3, -nLarge * 2.0)) * 5.2;
        half pink = smoothstep(0.20h, 0.80h, ((half)sin(turn) * 0.5h + 0.5h) * 0.64h + nLarge * 0.36h);
        half mint = smoothstep(0.58h, 0.77h, CRMidNoise(xz * 0.028 + float2(29.4, 17.8)) * 0.68h + nMacro * 0.32h);
        half3 sugar = lerp(half3(0.79h, 0.76h, 0.75h), half3(0.76h, 0.46h, 0.56h), pink);
        sugar = lerp(sugar, half3(0.45h, 0.72h, 0.59h), mint * 0.80h);
        half lean = (half)(cos(turn) * (1.0 - smoothstep(26.0, 95.0, dist))) * icing;
        g.normal = normalize(g.normal + half3(lean * 0.14h, 0.0h, -lean * 0.10h));
        g.albedo = lerp(g.albedo, saturate(sugar * grain), icing * 0.92h);
        g.smooth = lerp(g.smooth, lerp(0.32h, 0.50h, pink), icing);
    }
}
#endif

#if defined(MID_TERRAIN)
void MidTerrain(Varyings i, half3 n0, float dist, half calm, half relief, half nLarge, half nMacro, half nMid, inout MidGround g)
{
    half beside = (half)i.uv0.x, patchy = (half)i.uv0.y;
    half wSteep = i.slots.z > -0.5 ? smoothstep(0.14h, 0.40h, 1.0h - n0.y + (nMacro - 0.5h) * 0.12h) : 0.0h;
    half wNear = i.slots.x > -0.5 ? saturate(beside + (nMid - 0.5h) * 0.16h * smoothstep(0.0h, 0.25h, beside)) : 0.0h;
    half wPatch = i.slots.w > -0.5 ? saturate(patchy + (nMacro - 0.5h) * 0.14h * smoothstep(0.0h, 0.20h, patchy)) : 0.0h;
    wNear *= 1.0h - wPatch * 0.55h;
    half4 w = half4(wNear, max(0.0h, 1.0h - wNear - wPatch), 0.0h, wPatch) * (1.0h - wSteep);
    w.z = wSteep;

    // The strongest layer and the next one, as "which one" vectors.
    half4 a = half4(0.0h, 1.0h, 0.0h, 0.0h);
    half m1 = w.y;
    if (w.x > m1) { m1 = w.x; a = half4(1.0h, 0.0h, 0.0h, 0.0h); }
    if (w.z > m1) { m1 = w.z; a = half4(0.0h, 0.0h, 1.0h, 0.0h); }
    if (w.w > m1) { m1 = w.w; a = half4(0.0h, 0.0h, 0.0h, 1.0h); }
    half4 rest = w - a * 4.0h;
    half4 b = half4(0.0h, 1.0h, 0.0h, 0.0h);
    half m2 = rest.y;
    if (rest.x > m2) { m2 = rest.x; b = half4(1.0h, 0.0h, 0.0h, 0.0h); }
    if (rest.z > m2) { m2 = rest.z; b = half4(0.0h, 0.0h, 1.0h, 0.0h); }
    if (rest.w > m2) { m2 = rest.w; b = half4(0.0h, 0.0h, 0.0h, 1.0h); }

    // Steep places take the picture from the side.
    bool alongX = abs(n0.x) > abs(n0.z);
    float2 flatUV = i.positionWS.xz;
    float2 sideUV = alongX ? i.positionWS.zy : i.positionWS.xy;
    float4 size = rcp(max(float4(_TileNear, _TileMain, _TileSteep, _TilePatch), 0.1));

    float2 uvA = (a.z > 0.5h ? sideUV : flatUV) * dot(size, a);
    float slotA = dot(i.slots, a);
    half3 tintA = _TintNear.rgb * a.x + _TintMain.rgb * a.y + _TintSteep.rgb * a.z + _TintPatch.rgb * a.w;
    half hA;
    half3 photoA = MidPhoto(uvA, slotA, calm, hA);
    g.albedo = saturate(lerp(tintA, i.color.rgb, _TintKeep) * photoA);
    g.height = hA;

    half mixB = 0.0h;
    half next = m2 * rcp(max(m1 + max(m2, 0.0h), 0.001h));
    UNITY_BRANCH
    if (next > 0.025h)
    {
        float2 uvB = (b.z > 0.5h ? sideUV : flatUV) * dot(size, b);
        half3 tintB = _TintNear.rgb * b.x + _TintMain.rgb * b.y + _TintSteep.rgb * b.z + _TintPatch.rgb * b.w;
        half hB;
        half3 photoB = MidPhotoOnce(uvB, dot(i.slots, b), calm, hB);
        mixB = smoothstep(-0.20h, 0.20h, hB - hA + (next * 2.0h - 1.0h) * 1.15h) * smoothstep(0.025h, 0.09h, next);
        g.albedo = lerp(g.albedo, saturate(lerp(tintB, i.color.rgb, _TintKeep) * photoB), mixB);
        g.height = lerp(hA, hB, mixB);
    }

    // Relief and shine of the strongest layer; both layers meet without relief, so no line shows where they swap.
    half3 detail = half3(0.5h, 0.5h, 0.2h);
    UNITY_BRANCH
    if (relief > 0.01h)
    {
        detail = SAMPLE_TEXTURE2D_ARRAY(_CRRealDetail, sampler_CRRealDetail, uvA, slotA).rgb;
        relief *= saturate(1.0h - mixB * 2.0h);
        half2 xy = (detail.rg * 2.0h - 1.0h) * relief;
        half3 up = half3(xy.x, 0.0h, xy.y);
        half3 side = alongX ? half3(0.0h, xy.y, xy.x) : half3(xy.x, xy.y, 0.0h);
        g.normal = normalize(g.normal + (a.z > 0.5h ? side : up));
    }
    g.smooth = lerp(0.20h, min(detail.b, 0.80h), saturate(relief * 2.0h));
    g.occ = i.color.a;

    // What the layers are made of.
    half4 layer = half4(_LayerNear, _LayerMain, _LayerSteep, _LayerPatch);
    int idA = (int)(dot(layer, a) + 0.5h), idB = (int)(dot(layer, b) + 0.5h);
    g.ice = lerp(IsIceLayer(idA), IsIceLayer(idB), mixB);
    g.snow = lerp(IsSnowLayer(idA), IsSnowLayer(idB), mixB);
    half mud = lerp(IsMudLayer(idA), IsMudLayer(idB), mixB) * smoothstep(0.42h, 0.78h, nMacro);
    g.albedo *= 1.0h - 0.32h * mud;
    g.smooth = lerp(g.smooth, max(g.smooth, 0.72h), mud);

#if defined(MID_SLABS)
    MidSlabs(i, n0, dist, nLarge, nMacro, nMid, g);
#endif
#if defined(MID_WILD)
    MidWild(i, n0, dist, nLarge, nMacro, nMid, g);
#endif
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

    half nLarge = CRMidNoise(posWS.xz * 0.024 + float2(7.3, 19.1));
    half nMacro = CRMidNoise(posWS.xz * 0.095 + float2(31.7, 11.3));
    half nMid   = CRMidNoise(posWS.xz * 0.48  + float2(19.3, 37.1));

    half calm = (half)smoothstep(18.0, 36.0, dist) * 0.20h;
    half relief = _NormalStrength * (half)(1.0 - smoothstep(16.0, 48.0, dist));

    MidGround g = (MidGround)0;
    g.normal = n0;
#if defined(MID_ROAD) && defined(MID_TERRAIN)
    if (_GroundMode < 0.5h)
        MidRoad(i, n0, dist, calm, relief, nLarge, nMacro, nMid, g);
    else
        MidTerrain(i, n0, dist, calm, relief, nLarge, nMacro, nMid, g);
#elif defined(MID_ROAD)
    MidRoad(i, n0, dist, calm, relief, nLarge, nMacro, nMid, g);
#else
    MidTerrain(i, n0, dist, calm, relief, nLarge, nMacro, nMid, g);
#endif

    if (g.ice > 0.01h)
    {
        half deep = saturate(CRMidNoise((posWS.xz - (float2)viewDir.xz * 0.38) * 0.16 + float2(4.2, 18.7)) * 0.65h + nMacro * 0.35h);
        g.albedo = lerp(g.albedo, lerp(half3(0.11h, 0.29h, 0.50h), g.albedo * half3(0.76h, 0.92h, 1.06h), 0.42h), g.ice * (0.45h + 0.40h * deep));
        g.smooth = lerp(g.smooth, max(g.smooth, 0.88h), g.ice);
        g.normal = normalize(lerp(g.normal, n0, g.ice * 0.55h));
    }

    // Wide light and dark, warm and cool places over everything.
    half bright = 1.0h + ((nLarge * 1.10h + nMacro * 0.90h) - 1.0h) * 0.11h * _MacroStrength;
    half warm = (nLarge - nMid) * 0.045h * _MacroStrength;
    g.albedo = saturate(g.albedo * half3(bright + warm, bright + warm * 0.2h, bright - warm));

    // Rain and snow.
    half wet = saturate(max((half)_CRWet * _WetResponse, _BaseWet)) * (1.0h - g.wetLess * 0.85h);
    half cover = saturate((half)_CRSnowCover) * _SnowResponse;
    UNITY_BRANCH
    if (wet > 0.001h)
    {
        half soak = wet * saturate(n0.y * 0.55h + 0.55h) * (1.0h - max(g.puddle, g.wetMore)) * lerp(1.0h, 0.72h + 0.28h * nMacro, _CityNight);
        g.albedo *= 1.0h - 0.38h * soak;
        g.smooth = lerp(g.smooth, max(g.smooth, lerp(0.80h, 0.88h, _CityNight)), soak);
        g.normal = normalize(lerp(g.normal, n0, soak * 0.30h));
        half pools = saturate((half)_CRPuddle) * _WetResponse * (1.0h - _GroundMode);
        if (pools > 0.005h)
        {
            half edge = lerp(0.84h, 0.42h, pools);
            half more = max(smoothstep(edge - 0.06h, edge + 0.05h, 1.0h - nMacro) * smoothstep(0.66h, 0.92h, n0.y) - g.puddle, 0.0h);
            g.albedo *= 1.0h - 0.45h * more;
            g.smooth = lerp(g.smooth, 0.95h, more);
            g.normal = normalize(lerp(g.normal, n0, more));
            g.puddle += more;
        }
        half rain = saturate((half)_CRRain) * _WetResponse * g.puddle * (half)(1.0 - smoothstep(18.0, 45.0, dist));
        if (rain > 0.01h)
        {
            half2 rip = half2(RainRippleCell(posWS.xz, 1.35, 0.95, 3.1)) * (rain * 0.14h);
            g.normal = normalize(g.normal + half3(rip.x, 0.0h, rip.y));
        }
    }
    UNITY_BRANCH
    if (cover > 0.001h)
    {
        half lies = smoothstep(0.45h, 0.84h, n0.y + (CRMidNoise(posWS.xz * 0.14 + float2(7.1, 13.7)) - 0.5h) * 0.24h);
        lies = saturate(lies * cover * 1.15h * (1.0h - (half)i.uv0.w * 0.35h));
        g.albedo = lerp(g.albedo, half3(0.86h, 0.91h, 0.97h), lies);
        g.smooth = lerp(g.smooth, 0.28h, lies);
        g.puddle *= 1.0h - lies;
        g.ice *= 1.0h - lies;
        g.wetMore *= 1.0h - lies;
        wet *= 1.0h - lies;
        g.snow = max(g.snow, lies);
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
    half direct = saturate(dot(g.normal, sunDir)) * shadow * (1.0h - g.occ * 0.25h);
    half damp = saturate(max(max(wet, g.wetMore), g.puddle));

    half3 light = sun * direct + (i.ambient + sun * half3(0.086h, 0.081h, 0.072h) * saturate(1.0h - g.normal.y)) * (1.0h - g.occ);
    light += sun * half3(1.18h, 1.04h, 0.76h) * (g.sunPatch * 0.72h * lerp(0.45h, 1.0h, shadow));
    light += CRMidLights(posWS, g.normal, false) * (1.0h + 1.5h * damp);

    half nv = saturate(dot(g.normal, viewDir));
    half f = 1.0h - nv;
    half f5 = f * f; f5 = f5 * f5 * f;
    half waterF = 0.02h + 0.98h * f5;
    half3 color = g.albedo * light * (1.0h - waterF * g.puddle) + g.emission;

    half rough = 1.0h - g.smooth;
    rough = max(rough * rough, 0.035h);
    half shine = CRSunGlint(g.normal, sunDir, viewDir, rough, rough * rough, 16.0);
    color += sun * (shine * direct * lerp(0.04h, 0.02h, g.puddle) * lerp(_SunGloss, 1.0h, g.puddle));

    UNITY_BRANCH
    if (g.smooth > 0.35h || damp > 0.02h || g.ice > 0.05h)
    {
        half3 r = reflect(-viewDir, g.normal);
        half surf = lerp(0.04h, max(g.smooth * lerp(0.54h, 0.88h, max(g.ice, _CityNight * 0.65h)), 0.04h), f5) * saturate((g.smooth - 0.18h) * 1.25h);
        half much = max(surf, max(g.ice * (0.14h + 0.62h * f5), _CityNight * damp * (0.05h + 0.32h * f5) * (half)(1.0 - smoothstep(28.0, 115.0, dist) * 0.68)));
        much = lerp(much, waterF, g.puddle);
        half3 mirror;
        if (_CityNight > 0.05h)
        {
            // Night city: the wet street only mirrors what is bright.
            half3 seen = GlossyEnvironmentReflection(r, (1.0h - g.smooth) * 0.65h, 1.0h);
            mirror = seen * lerp(0.14h, 1.38h, smoothstep(0.11h, 0.40h, dot(seen, half3(0.2126h, 0.7152h, 0.0722h))))
                   + CRMidMirror(r) * (0.10h + 0.14h * g.puddle);
        }
        else
        {
            mirror = CRMidMirror(r);
        }
        color += mirror * (much * (1.0h - g.occ));
        half glint = pow(max(saturate(dot(r, sunDir)), 0.001h), lerp(36.0h, 120.0h, g.smooth)) * shadow;
        color += sun * (glint * (g.puddle * 1.25h + max(damp * 0.22h, g.ice * 0.55h) * (1.0h - g.puddle)));
    }

    // Snow glitters near the camera.
    half glitter = g.snow * (half)(1.0 - smoothstep(6.0, 22.0, dist));
    UNITY_BRANCH
    if (glitter > 0.05h)
        color += sun * ((half)MicroSparkle(posWS.xz, (float2)viewDir.xz, 5.8, 0.78, 2.7) * glitter * direct * 0.5h);

    color = MixFog(color, i.normalFog.w);
    return half4(color, 1.0h);
}

#endif
