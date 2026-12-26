#ifndef CARTOON_RACER_MID_LEVEL_INCLUDED
#define CARTOON_RACER_MID_LEVEL_INCLUDED

// =============================================================================
//  CartoonRacer "Medium" graphics (_CR_MID): the photo world for middle phones.
//  Everything here is written for few steps per pixel and small numbers ("half"):
//  the light from the sky comes from the corners of the triangles, there is one sun
//  shadow, one simple shine, a simple mirror and one lamp formula.
//  Included by GroundMid.hlsl, SceneryMid.hlsl and the other "Mid" files after the pass has
//  its values, Lighting.hlsl, HeadLights.hlsl, SunGlint.hlsl and NoisePicture.hlsl.
// =============================================================================

// In a few places of the models the directions of the corners cancel out. normalize() makes "not a number"
// of that, and the glow would spread it over the whole picture.
half3 CRMidNormal(half3 n)
{
    n.y += 0.01h;
    return n * rsqrt(max(dot(n, n), 0.0001h));
}

// Sun shadow that fades out where the shadow picture ends, so that nothing pops in.
half CRMidShadow(float4 shadowCoord, float3 posWS)
{
#if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    half s = MainLightRealtimeShadow(shadowCoord);
    return lerp(s, 1.0h, GetMainLightShadowFade(posWS));
#else
    return 1.0h;
#endif
}

half3 CRMidHaze()
{
    return (_CRSkyHorizonColor.a > 0.5h) ? _CRSkyHorizonColor.rgb : (half3)unity_FogColor.rgb;
}

// What wet ground and water mirror: the haze at the horizon and the blue above it.
half3 CRMidMirror(half3 reflectWS)
{
    half up = saturate(reflectWS.y);
    half3 haze = CRMidHaze();
    half3 top = (_CRSkyHorizonColor.a > 0.5h) ? _CRSkyTopColor.rgb : haze;
    half3 sky = lerp(haze * 0.85h, top, saturate(up * 1.6h));
    return sky * saturate(0.55h + reflectWS.y * 4.0h);
}

#if defined(CARTOON_RACER_HEADLIGHTS_INCLUDED)
// Scripts/Look/LampPicture.cs paints both: the light of all lamps on the ground, seen from above
// (rgb = colour times the cube root of the light plus what the way down took, a = height of the lamp),
// and the beam of the head lights (across: middle to edge, up: root of the way ahead).
TEXTURE2D(_CRLampMap); SAMPLER(sampler_CRLampMap);
TEXTURE2D(_CRBeamMap); SAMPLER(sampler_CRBeamMap);
float4 _CRLampMapPlace;  // from metres to the picture: xy = size, zw = start; 0 = no lamps here
float4 _CRLampMapHeight; // 1 / reach of the lamps up and down, height of the lowest lamp, up to the highest

half3 CRMidLamps(float3 posWS, half3 normalWS)
{
    // A wall takes the light from the place in front of it, so its side to the lamp is the bright one. The numbers
    // come from a comparison with the full shaders on everything the driving camera sees.
    float2 uv = (posWS.xz + (float2)normalWS.xz * 5.0) * _CRLampMapPlace.xy + _CRLampMapPlace.zw;
    half4 lamp = SAMPLE_TEXTURE2D_LOD(_CRLampMap, sampler_CRLampMap, uv, 0.0);
    half way = (half)((_CRLampMapHeight.y + lamp.a * _CRLampMapHeight.z - posWS.y) * _CRLampMapHeight.x);
    half most = max(lamp.r, max(lamp.g, lamp.b));
    half q = max(most * 2.0h - way * way, 0.0h);
    return lamp.rgb * (q * q * q * rcp(max(most, 0.004h)) * saturate(normalWS.y * 0.6h + 0.62h));
}

half3 CRMidBeam(float3 posWS, half3 normalWS, bool ownVehicle)
{
    float3 d = posWS - _CRHeadPos.xyz;
    half ahead = (half)dot(d, _CRHeadDir.xyz);
    half twin = (half)step(0.5, _CRHeadColor.w);
    half z = ahead - (0.95h + 0.70h * twin);
    if (z < 0.15h || z > 56.0h)
        return half3(0.0h, 0.0h, 0.0h);

    half inv = rcp(max(z, 0.5h));
    half side = max(abs((half)dot(d, _CRHeadRight.xyz)) - 0.45h * twin, 0.0h) * inv * rcp(max((half)_CRHeadDir.w, 0.15h));
    half high = ((half)(d.y - _CRHeadDir.y * ahead) - 0.70h) * inv + 0.0436h;
    if (side >= 1.0h || high >= 0.085h || high <= -0.44h)
        return half3(0.0h, 0.0h, 0.0h);
    half beam = SAMPLE_TEXTURE2D_LOD(_CRBeamMap, sampler_CRBeamMap, half2(side, sqrt(z * 0.017857h)) * 0.984375h + 0.0078125h, 0.0).r;
    beam *= saturate((0.085h - high) * 25.0h) * saturate((high + 0.44h) * 3.3333h);
    half nl = saturate(dot(normalWS, normalize(half3(-d.x, 0.7 - d.y, -d.z))));
    half self = ownVehicle ? saturate((z - 0.5h) * 1.4286h) : 1.0h;
    return half3(_CRHeadColor.rgb) * (beam * nl * rcp(nl + 0.12h) * self * (half)_CRHeadPos.w * 4.25h);
}

// Head lights of the own vehicle and all lamps. Off by day.
half3 CRMidLights(float3 posWS, half3 normalWS, bool ownVehicle)
{
    half3 sum = half3(0.0h, 0.0h, 0.0h);
    UNITY_BRANCH
    if (_CRHeadPos.w > 0.001)
        sum = CRMidBeam(posWS, normalWS, ownVehicle);
    UNITY_BRANCH
    if (_CRLampMapPlace.x > 0.0)
        sum += CRMidLamps(posWS, normalWS);
    return sum;
}
#endif

half CRMidNoise(float2 p)
{
    return (half)ValueNoise2D(p);
}

half CRMidLuma(half3 c)
{
    return dot(c, half3(0.299h, 0.587h, 0.114h));
}

#if defined(CR_MID_PUDDLES)
// For the corners of the triangles: the nearest puddle, if it is less than "near" metres away. Puddles lie at
// least twice as far from each other, so all corners around a puddle find the same one.
// puddle = place seen from its middle and its radius (far below 0 = none), wave = how far the wave has run
// after somebody drove through, and how high it is.
void CRMidNearPuddle(float3 posWS, float near, out half3 puddle, out half2 wave)
{
    puddle = half3(0.0h, 0.0h, -100.0h);
    wave = half2(0.0h, 0.0h);
    int count = min((int)(_CRPuddleCount + 0.5), 8);
    float least = near * near;
    for (int k = 0; k < count; k++)
    {
        float4 pd = _CRPuddles[k];
        float2 away = posWS.xz - pd.xz;
        float far2 = dot(away, away);
        if (far2 < least && abs(posWS.y - pd.y) < 2.5)
        {
            least = far2;
            float2 hit = _CRPuddleHit[k].xy;
            float fade = saturate(1.0 - hit.x * 0.625);
            puddle = half3(away, pd.w);
            wave = half2(0.25 + hit.x * 2.6, hit.y * fade * fade * 0.14);
        }
    }
}

// The puddle with a damp ring around it.
void CRMidPuddle(float2 xz, half height, half3 puddle, half2 hit, out half water, out half ring, out half2 wave)
{
    water = 0.0h;
    ring = 0.0h;
    wave = half2(0.0h, 0.0h);
    half d = length(puddle.xy);
    UNITY_BRANCH
    if (d < puddle.z + 1.45h)
    {
        half rough = (CRMidNoise(xz * 0.48 + float2(4.7, 9.2)) - 0.5h) * 1.15h + (CRMidNoise(xz * 1.65 + float2(17.1, 23.4)) - 0.5h) * 0.45h;
        half rise = (height - 0.28h) * 1.15h;
        half r = max(0.25h, puddle.z + rough * min(puddle.z * 0.52h, 1.15h));
        water = smoothstep(-0.26h, 0.34h, r - d - rise);
        ring = smoothstep(-0.22h, 0.48h, r + 0.65h - d - rise * 0.45h);
        half delta = d - hit.x;
        wave = puddle.xy * (rcp(max(d, 0.02h)) * cos(delta * 16.0h) * exp(-delta * delta * 5.5h) * hit.y)
             + half2((half)sin(xz.x * 3.1 + xz.y * 2.1 + _Time.y * 0.95), (half)cos(xz.x * 2.5 - xz.y * 3.5 - _Time.y * 0.78)) * 0.003h;
    }
}
#endif

#endif
