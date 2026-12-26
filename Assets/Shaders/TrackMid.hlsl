#ifndef CARTOON_RACER_TRACK_MID_INCLUDED
#define CARTOON_RACER_TRACK_MID_INCLUDED

// =============================================================================
//  TrackSurface at "Medium" (_CR_MID): painted lines, kerbs, cloud lanes and the drawn
//  (not photographed) grounds for middle phones, with the same colours and three noises.
// =============================================================================

#include "MidLevel.hlsl"

struct Varyings
{
    float4 positionCS  : SV_POSITION;
    float3 positionWS  : TEXCOORD0;
    half4  normalFog   : TEXCOORD1; // xyz = normal, w = fog
    half4  color       : TEXCOORD2; // rgb = corner colour (linear), a = how green it is
    half4  ambient     : TEXCOORD3; // rgb = light from the sky, a = place across the road
#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    float4 shadowCoord : TEXCOORD4;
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
    half3 n = half3(TransformObjectToWorldNormal(input.normalOS));
    output.positionCS = posInputs.positionCS;
    output.positionWS = posInputs.positionWS;
    output.normalFog = half4(n, (half)ComputeFogFactor(posInputs.positionCS.z));
    output.ambient = half4(SampleSH(n), (half)input.uv.x);

    half3 vc = _UseVertexColor > 0.5h ? saturate(input.color.rgb) : half3(1.0h, 1.0h, 1.0h);
    output.color.a = saturate((vc.g - max(vc.r, vc.b) * 0.90h) * 6.5h);
#if !defined(UNITY_COLORSPACE_GAMMA)
    output.color.rgb = vc * (vc * (vc * 0.305306011h + 0.682171111h) + 0.0125222878h);
#else
    output.color.rgb = vc;
#endif

#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    output.shadowCoord = GetShadowCoord(posInputs);
#endif
    return output;
}

// A soft band around one place across the road.
half MidBand(half across, half middle, half wide)
{
    half d = saturate(1.0h - abs(across - middle) * wide);
    return d * d * (3.0h - 2.0h * d);
}

half4 frag(Varyings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

    float3 posWS = i.positionWS;
    float3 toEye = _WorldSpaceCameraPos.xyz - posWS;
    float dist = length(toEye);
    half3 viewDir = half3(toEye * rcp(max(dist, 0.001)));
    half3 n0 = CRMidNormal(i.normalFog.xyz);
    int kind = (int)(_SurfaceKind + 0.5);
    bool terrain = _UseVertexColor > 0.5h;

    half3 base = _BaseColor.rgb * i.color.rgb;
    half3 second = _SecondaryColor.rgb * i.color.rgb;
    half green = i.color.a;
    half onRoad = saturate((half)_HasRoadUV);
    half across = saturate(i.ambient.a);
    half edge = abs(across - 0.5h) * 2.0h;

    float2 wp = posWS.xz * max(_DetailScale, 0.1);
    half nMacro = CRMidNoise(wp * 0.095);
    half nMid = CRMidNoise(wp * 0.48 + float2(17.3, 31.7));
    float2 fineAt = kind == 6 ? float2(wp.x * 5.2 + wp.y * 1.8, wp.y * 1.9 - wp.x * 0.7) + float2(nMid * 1.65, nMid * -1.15)
                              : wp * (kind == 2 ? 10.5 : 2.85) + float2(53.1, 11.9);
    half nFine = CRMidNoise(fineAt);

    half detail = _DetailStrength;
    half close = (half)(terrain ? 1.0 - smoothstep(16.0, 45.0, dist) : 1.0 - smoothstep(22.0, 74.0, dist)) * detail;
    half tyre = lerp(smoothstep(0.30h, 0.72h, nMacro) * 0.55h,
                     saturate(MidBand(across, 0.30h, 3.4h) + MidBand(across, 0.70h, 3.4h) + 0.42h * MidBand(across, 0.50h, 2.6h)), onRoad) * _WearStrength;
    half rim = lerp(smoothstep(0.62h, 0.90h, 1.0h - nMacro) * 0.45h, smoothstep(0.72h, 1.0h, edge), onRoad) * _WearStrength;

    half3 albedo = base;
    half smooth = _Smoothness;
    half2 bump = half2(0.0h, 0.0h);
    half wrap = terrain ? 0.24h : 0.14h;
    half pores = 0.85h;
    half sparkle = 0.0h;

    if (kind == 9)
    {
        // Paint: a little worn, with some dark rubber.
        half worn = smoothstep(0.56h, 0.88h, nMacro * 0.46h + nMid * 0.34h + nFine * 0.20h) * _WearStrength * (0.45h + 0.55h * close);
        half scuff = smoothstep(0.62h, 0.84h, nMid) * smoothstep(0.46h, 0.72h, nMacro) * _WearStrength * close;
        albedo *= 1.0h + (nFine - 0.5h) * 0.10h * close;
        albedo = lerp(albedo, second, worn * 0.40h) * (1.0h - 0.134h * scuff);
        smooth = lerp(smooth, max(smooth, 0.42h), scuff * 0.5h) * (1.0h - 0.38h * worn);
        bump = half2(nMid - 0.5h, nFine - 0.5h) * (0.045h * close);
        pores = 0.78h;
    }
    else if (kind <= 1)
    {
        // Asphalt.
        half patchy = smoothstep(0.48h, 0.80h, nMacro);
        half rubber = saturate(tyre) * (0.78h + 0.22h * nMid);
        half crack = (1.0h - smoothstep(0.0h, 0.036h, abs(nMid - 0.51h))) * smoothstep(0.48h, 0.66h, nMacro) * close;
        half dust = saturate(rim * (0.55h + 0.45h * nMid));
        albedo *= (1.0h + (nFine - 0.5h) * 0.15h * close) * (1.0h - 0.13h * patchy) * (1.0h - 0.20h * rubber) * (1.0h - 0.39h * crack);
        albedo = lerp(albedo, lerp(base, second, 0.65h) * 1.06h, dust * (kind == 1 ? 0.22h : 0.34h));
        smooth = lerp(smooth + patchy * 0.06h + rubber * 0.13h, 0.56h, crack * 0.7h) * (1.0h - 0.45h * dust);
        bump = half2(nMid - 0.5h, nFine - 0.5h) * (0.055h * close);
    }
    else if (kind == 2)
    {
        // Earth with wheel ruts.
        half a = saturate(across + (nMacro - 0.5h) * 0.032h + (nMid - 0.5h) * 0.012h);
        half rut = saturate(MidBand(a, 0.27h, 6.8h) + MidBand(a, 0.73h, 6.8h) + 0.62h * MidBand(a, 0.50h, 8.5h)) * (0.80h + 0.20h * nMid) * onRoad * _WearStrength;
        half damp = smoothstep(0.44h, 0.84h, nMacro * 0.72h + nMid * 0.28h) * detail;
        half dust = smoothstep(0.54h, 1.0h, edge) * (0.72h + 0.28h * nMid) * onRoad * _WearStrength;
        half grain = (half)(1.0 - smoothstep(10.0, 34.0, dist)) * detail;
        albedo *= (1.0h - 0.26h * rut) * (1.0h + (nMacro - 0.5h) * 0.16h + (nMid - 0.5h) * 0.09h) * (1.0h - 0.11h * damp) * (1.0h + (nFine - 0.5h) * 0.16h * grain);
        albedo = lerp(albedo, lerp(base * half3(1.20h, 1.18h, 1.12h), second * 1.12h, 0.28h), dust * 0.44h);
        smooth = (smooth + rut * 0.16h + damp * 0.11h) * (1.0h - 0.55h * dust);
        bump = half2(nFine - 0.5h, (nMid - 0.5h) * 0.45h) * (0.10h * grain);
        pores = 0.95h;
    }
    else if (kind == 3)
    {
        // Sand with wind ripples.
        half grass = terrain ? green : 0.0h;
        float phase = dot(wp, float2(0.84, 0.54)) * 2.65 + nMacro * 3.8 + nMid * 1.25;
        half flat = saturate(tyre * 0.68h);
        half amp = (1.0h - flat) * (1.0h - grass * 0.85h) * (terrain ? close : (half)(1.0 - smoothstep(56.0, 175.0, dist)) * detail);
        bump = half2(0.84h, 0.54h) * ((half)cos(phase) * 0.34h * amp) + half2(nMid - 0.5h, nFine - 0.5h) * (0.14h * grass * close);
        albedo *= (1.0h + (half)sin(phase) * 0.085h * amp + (nMacro - 0.5h) * 0.10h) * (1.0h - 0.088h * flat) * (1.0h + (nFine - 0.5h) * (0.12h + 0.12h * grass) * close);
        wrap = max(wrap, 0.18h);
        pores = 0.92h;
    }
    else if (kind == 4)
    {
        // Snow with packed tracks.
        half packed = saturate(tyre) * (0.78h + 0.22h * nMid);
        half drift = (1.0h - packed * 0.72h) * close;
        half wave = (half)sin(dot(wp, float2(0.72, -0.69)) * 2.1 + nMacro * 3.4);
        albedo = lerp(base, base * half3(0.86h, 0.92h, 1.00h), packed * 0.55h + (1.0h - nMacro) * 0.14h) * (1.0h + ((nFine - 0.5h) * 0.065h + wave * 0.032h) * drift);
        smooth = lerp(smooth, 0.42h, packed);
        bump = (half2(nMacro - 0.5h, nMid - 0.5h) * 0.15h + half2(0.072h, -0.069h) * wave) * drift;
        half near = (half)(1.0 - smoothstep(8.0, 28.0, dist));
        if (near > 0.02h)
            sparkle = (half)MicroSparkle(posWS.xz, (float2)viewDir.xz, 5.5, 0.78, 2.3) * near * 0.68h * detail;
        wrap = max(wrap, 0.24h);
        pores = 0.35h;
    }
    else if (kind == 5)
    {
        // Ice with scratches.
        half scratch = (1.0h - smoothstep(0.0h, 0.09h, abs((half)sin(dot(wp, float2(1.4, 0.35)) * 2.2 + nMid * 6.5)))) * smoothstep(0.35h, 0.82h, nFine) * close;
        albedo = lerp(base, base * half3(0.68h, 0.88h, 1.06h), saturate(nMacro * 0.70h + (1.0h - nMid) * 0.30h) * 0.55h);
        albedo = lerp(albedo, half3(0.90h, 0.96h, 1.00h), scratch * 0.52h);
        smooth = lerp(max(smooth, 0.84h), 0.38h, scratch * 0.75h);
        bump = half2(nMid - 0.5h, nMacro - 0.5h) * 0.04h;
        pores = 0.20h;
    }
    else if (kind == 6)
    {
        // Grass.
        half turf = terrain ? green : 1.0h;
        half clump = smoothstep(0.24h, 0.78h, nMid);
        half blade = (abs((half)frac(wp.x * 3.4 + wp.y * 1.45 + nMid * 1.35) - 0.5h) * 2.0h - 0.5h) * 0.14h * (0.5h + 0.5h * nFine) * (half)(1.0 - smoothstep(10.0, 32.0, dist));
        half shade = ((clump - 0.46h) * 0.24h + (nFine - 0.5h) * 0.30h + blade) * turf * close;
        if (terrain)
            albedo = lerp(base, lerp(second, base * 1.12h, smoothstep(0.18h, 0.82h, nMacro)), (half)(1.0 - smoothstep(30.0, 72.0, dist)) * 0.85h * turf);
        else
            albedo = lerp(second, base, saturate(((half)sin(dot(wp, float2(0.76, 0.65)) * 0.32 + nMacro * 1.65) * 0.5h + 0.5h) * 0.58h + nMacro * 0.42h));
        albedo *= 1.0h + shade + ((nFine - 0.5h) * 0.18h + (nMid - 0.5h) * 0.12h) * (1.0h - turf) * close;
        albedo *= half3(1.0h, 1.0h, 1.0h) + half3(0.08h, 0.07h, -0.03h) * shade;
        albedo = lerp(albedo, lerp(second, half3(0.42h, 0.36h, 0.24h), 0.45h), saturate(tyre * 0.72h) * 0.48h * step(0.5h, onRoad));
        bump = half2((nFine - 0.5h) * 0.18h + (clump - 0.5h) * 0.14h, (nMid - 0.5h) * 0.16h) * close;
        wrap = max(wrap, 0.22h);
        pores = 0.75h;
    }
    else if (kind == 7)
    {
        // Clouds.
        albedo = lerp(base * half3(0.84h, 0.91h, 1.00h), base * 1.04h, smoothstep(0.22h, 0.80h, nMacro * 0.62h + nMid * 0.38h));
        albedo *= 1.0h + 0.0175h * (1.0h - edge) * onRoad;
        smooth = 0.06h;
        wrap = 0.36h;
        bump = half2(nMacro - 0.5h, nMid - 0.5h) * (0.14h * (half)(1.0 - smoothstep(56.0, 175.0, dist)));
        pores = 0.0h;
    }
    else
    {
        // Rock.
        half moss = terrain ? green : 0.0h;
        half crevice = (1.0h - smoothstep(0.0h, 0.055h, abs(nMid - 0.48h))) * close * (1.0h - moss);
        if (terrain)
            albedo *= 1.0h + (nMacro - 0.5h) * 0.14h;
        else
            albedo = lerp(second, base, smoothstep(0.25h, 0.75h, nMacro) * 0.65h + smoothstep(0.35h, 0.65h, nMid) * 0.35h);
        albedo *= (1.0h + (nFine - 0.5h) * 0.24h * close) * (1.0h - 0.27h * crevice) * (1.0h - 0.066h * saturate(tyre));
        smooth += saturate(tyre) * 0.09h;
        bump = half2((nMid - 0.5h) * 0.24h, (nFine - 0.5h) * 0.18h) * close;
        pores = 0.88h;
    }

    half3 normal = normalize(n0 + half3(bump.x, 0.0h, bump.y));

    // Rain and snow.
    half wet = saturate((half)_CRWet) * _WetResponse;
    half cover = saturate((half)_CRSnowCover) * _SnowResponse;
    half water = 0.0h;
    UNITY_BRANCH
    if (wet > 0.001h)
    {
        albedo *= 1.0h - 0.44h * pores * wet;
        smooth = lerp(smooth, max(smooth, 0.78h), wet);
        normal = normalize(lerp(normal, n0, wet * 0.35h));
        half pools = saturate((half)_CRPuddle) * _WetResponse;
        if (pools > 0.005h)
        {
            half limit = lerp(0.84h, 0.42h, pools);
            water = smoothstep(limit - 0.06h, limit + 0.05h, 1.0h - (nMacro * 0.76h + nMid * 0.24h - tyre * 0.10h)) * smoothstep(0.66h, 0.92h, n0.y);
            albedo *= 1.0h - 0.44h * water;
            smooth = lerp(smooth, 0.96h, water);
            normal = normalize(lerp(normal, n0, water));
            half rain = saturate((half)_CRRain) * _WetResponse * water * (half)(1.0 - smoothstep(10.0, 30.0, dist));
            if (rain > 0.01h)
            {
                half2 rip = half2(RainRippleCell(posWS.xz, 1.35, 0.95, 3.1)) * (rain * 0.16h);
                normal = normalize(normal + half3(rip.x, 0.0h, rip.y));
            }
        }
    }
    UNITY_BRANCH
    if (cover > 0.001h)
    {
        half lies = smoothstep(0.42h, 0.84h, n0.y + (nMacro - 0.5h) * 0.22h) * smoothstep(0.18h, 0.78h, nMacro * 0.65h + nMid * 0.35h + cover * 0.65h - 0.32h);
        lies = saturate(lies * (1.0h - saturate(tyre * 0.38h)) * cover * 1.25h);
        albedo = lerp(albedo, half3(0.89h, 0.93h, 0.98h), lies);
        smooth = lerp(smooth, 0.28h, lies);
        water *= 1.0h - lies;
        normal = normalize(lerp(normal, n0, lies * 0.5h));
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
    half direct = lerp(saturate(nl), saturate((nl + wrap) * rcp(1.0h + wrap)), 0.48h) * shadow;
    half3 body = albedo * (1.0h - _Metallic);
    half3 f0 = lerp(half3(0.04h, 0.04h, 0.04h), albedo, _Metallic);

    half3 color = body * (sun * direct + i.ambient.rgb);

    half rough = 1.0h - saturate(smooth);
    rough = max(rough * rough, 0.035h);
    color += sun * f0 * (CRSunGlint(normal, sunDir, viewDir, rough, rough * rough, 18.0) * saturate(nl) * shadow);

    UNITY_BRANCH
    if (smooth > 0.34h || water > 0.01h || _Metallic > 0.05h)
    {
        half3 r = reflect(-viewDir, normal);
        half f = 1.0h - saturate(dot(normal, viewDir));
        half f4 = f * f; f4 *= f4;
        half3 seen = lerp(f0, max(half3(smooth, smooth, smooth), f0), f4) * (saturate(max(_Metallic, smooth * smooth * 0.85h)) * (1.0h + 0.35h * water));
        half glint = pow(max(saturate(dot(r, sunDir)), 0.001h), lerp(32.0h, 128.0h, smooth)) * shadow;
        color += CRMidMirror(r) * seen + sun * (glint * (water * 1.15h + wet * 0.30h + (kind == 5 ? 0.22h : 0.0h)));
    }
    color += sun * (sparkle * (0.35h + 0.65h * saturate(nl) * shadow));

    return half4(MixFog(color, i.normalFog.w), 1.0h);
}

#endif
