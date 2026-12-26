#ifndef CARTOON_RACER_WATER_MID_INCLUDED
#define CARTOON_RACER_WATER_MID_INCLUDED

// =============================================================================
//  Water at "Medium" (_CR_MID): sea, rivers, ponds, chocolate and waterfalls for middle
//  phones. The big waves are exactly those of the full version (boats float on them);
//  the small ones have fewer layers and the sky in the water is a simple one.
// =============================================================================

#include "MidLevel.hlsl"

struct Varyings
{
    float4 positionCS  : SV_POSITION;
    float3 positionWS  : TEXCOORD0;
    half4  normalFog   : TEXCOORD1; // xyz = normal, w = fog
    half4  color       : TEXCOORD2; // depth, shore foam, chocolate, how free the waves are
    float4 flowWave    : TEXCOORD3; // xy = waterfall place, z = wave top, w = slope
    half3  ambient     : TEXCOORD4;
#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    float4 shadowCoord : TEXCOORD5;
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

    float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
    float3 flat = TransformObjectToWorldNormal(input.normalOS);
    float lift, slope, top;
    float3 waveN;
    EvalCRWaterWave(posWS, (float)input.color.a, lift, waveN, slope, top);
    posWS.y += lift;
    half3 n = half3(normalize(lerp(flat, waveN, 0.92)));

    output.positionCS = TransformWorldToHClip(posWS);
    output.positionWS = posWS;
    output.normalFog = half4(n, (half)ComputeFogFactor(output.positionCS.z));
    output.color = saturate(input.color);
    output.flowWave = float4(input.flow, saturate(top), slope);
    output.ambient = SampleSH(n);
#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    output.shadowCoord = TransformWorldToShadowCoord(posWS);
#endif
    return output;
}

// Sky in the water: haze low down, blue above, dark sea where a wave tips away.
half3 MidWaterSky(half3 r)
{
    half3 haze = GetWaterFogColor();
    half3 top = (_CRSkyHorizonColor.a > 0.5h) ? _CRSkyTopColor.rgb : haze;
    half3 sky = lerp(haze, top, saturate(max(r.y, 0.0h) * 1.5h));
    return lerp(haze * 0.42h, sky, smoothstep(-0.18h, 0.04h, r.y));
}

// Small waves of the open sea: a swell, two short wind waves with gusts, and fine ones near the camera.
void MidSeaWaves(float2 xz, float t, float2 wind, half storm, float dist, out half2 slope, out half2 fine)
{
    float2 w = normalize(wind), side = float2(-w.y, w.x);
    float along = dot(xz, w), across = dot(xz, side), ts = t * lerp(1.0, 1.38, storm);
    float3 eddy = ValueNoiseGrad2D(xz * 0.037 + float2(t * 0.05, t * -0.04));
    float warpA = (eddy.x - 0.5) * 4.8, warpB = eddy.y * 1.1;

    float3 swell = ValueNoiseGrad2D(float2(along * 0.24 - ts * 0.58 + warpA * 0.35, across * 0.16 + warpB * 0.22));
    float3 nA = ValueNoiseGrad2D(float2(along * 1.02 - ts * 1.35 + warpB * 0.65, across * 0.41 + warpA * 0.18));
    float3 nB = ValueNoiseGrad2D(float2((along * 0.875 + across * 0.485) * 1.83 - ts * 2.10 + warpA * 0.30 + 17.3, (across * 0.875 - along * 0.485) * 0.70 + 4.1));
    float2 gA = float2(nA.y * 0.45, nA.z * 0.18), gB = float2(nB.y * 0.57, nB.z * 0.22);
    float2 wave = gA + float2(gB.x * 0.875 - gB.y * 0.485, gB.x * 0.485 + gB.y * 0.875);
    half gust = 0.50h + 0.65h * smoothstep(0.25h, 0.75h, CRMidNoise(float2(along * 0.11 - ts * 0.16, across * 0.07 + 3.1)));
    wave *= lerp(gust, 1.0h, storm);
    float2 big = float2(swell.y * 0.27, swell.z * 0.18);
    float2 bigWS = w * big.x + side * big.y, waveWS = w * wave.x + side * wave.y;

    half far = (half)(1.0 - smoothstep(38.0, 195.0, dist)), close = (half)(1.0 - smoothstep(14.0, 70.0, dist));
    float2 small = float2(0.0, 0.0);
    UNITY_BRANCH
    if (close > 0.01h)
    {
        float3 nC = ValueNoiseGrad2D(float2(along * 3.1 - ts * 3.3 + warpB, across * 1.4 + ts * 0.9));
        float3 nD = ValueNoiseGrad2D(xz * 9.4 + float2(ts * 4.2, -ts * 3.1));
        small = (w * (nC.y * 0.75) + side * (nC.z * 0.52) + nD.yz * (0.75 * saturate(1.25 - dist * 0.03))) * close;
    }
    half amp = _RippleStrength * lerp(1.0h, 1.52h, storm);
    slope = half2(bigWS * 0.62 + waveWS * (0.44 * far) + small * 0.27) * amp;
    fine = half2(waveWS * (0.54 * far) + small * 0.80) * amp;
}

// Rivers, ponds and lagoons: broken ripples with rough and smooth patches.
void MidRipples(float2 xz, float t, out half2 slope, out half lost, out half sparkle)
{
    float fA = max(0.35, _RippleScale * 32.0) * 0.30, fB = max(0.55, _RippleScale * 58.0) * 0.32;
    float2 foot = max(abs(ddx(xz)), abs(ddy(xz)));
    float pixel = max(foot.x, foot.y) * 1.9;
    half keepA = (half)saturate(1.55 - pixel * fA), keepB = (half)saturate(1.45 - pixel * fB), keepC = (half)saturate(1.40 - pixel * fB * 2.7);
    float2 pA = xz + t * (_RippleSpeedA.xy * 22.0), pB = xz + t * (_RippleSpeedB.xy * 24.0);
    float2 eddy = ValueNoiseGrad2D(xz * 0.071 + t * 0.021).yz * 1.7;
    half rough = 0.42h + 0.95h * smoothstep(0.30h, 0.70h, CRMidNoise(float2(xz.x * 0.035 - t * 0.038, xz.y * 0.092)));
    float2 a = float2(0.0, 0.0), b = float2(0.0, 0.0);
    if (keepA > 0.01h)
        a = RippleTrain(pA + eddy + t * float2(0.42, 0.31), float2(0.788, 0.616), fA, 0.36) * 1.95
          + RippleTrain(pA - eddy * 0.7 + t * float2(0.47, 0.06), float2(0.978, 0.208), fA * 1.37, 0.42) * 1.20;
    if (keepB > 0.01h)
        b = RippleTrain(pB + eddy * 0.5 + t * float2(0.22, 0.36), float2(0.485, 0.875), fB, 0.45) * 1.95;
    UNITY_BRANCH
    if (keepC > 0.01h)
        b += RippleTrain(pA - eddy * 0.4 + t * float2(0.26, 0.10), float2(0.906, 0.423), fB * 3.3, 0.50) * (1.75 * keepC);
    half2 hA = half2(a) * (rough * keepA), hB = half2(b) * (rough * keepB);
    slope = hA + hB * 0.82h;
    sparkle = abs(hA.x * hB.y - hA.y * hB.x);
    lost = rough * (1.0h - 0.42h * (keepA + keepB) - 0.16h * keepC);
}

half4 frag(Varyings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

    float3 posWS = i.positionWS;
    float2 xz = posWS.xz;
    float3 toEye = _WorldSpaceCameraPos.xyz - posWS;
    float dist = length(toEye);
    half3 viewDir = half3(toEye * rcp(max(dist, 0.001)));
    half3 n0 = CRMidNormal(i.normalFog.xyz);
    half3 sunDir = half3(_MainLightPosition.xyz);
    half3 sun = half3(_MainLightColor.rgb);
    half depth = i.color.r, shore = i.color.g, brown = i.color.b, free = i.color.a;
    half top = (half)i.flowWave.z, steep = (half)i.flowWave.w;

#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    float4 shadowCoord = i.shadowCoord;
#elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    float4 shadowCoord = TransformWorldToShadowCoord(posWS);
#else
    float4 shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
#endif
    half shadow = CRMidShadow(shadowCoord, posWS);

    UNITY_BRANCH
    if (_FallAmount > 0.5h)
    {
        // Falling water: white threads that drop, clearer water between them.
        float x = i.flowWave.x, s = i.flowWave.y - _Time.y;
        float3 broad = ValueNoiseGrad2D(float2(x * 0.95, s * 1.15));
        float bent = x + (broad.x - 0.5) * 0.60;
        float3 cord = ValueNoiseGrad2D(float2(bent * 2.9 + 7.3, s * 2.1));
        half small = lerp(0.5h, CRMidNoise(float2(bent * 9.5, s * 4.6 + 3.1)), (half)(1.0 - smoothstep(22.0, 75.0, dist)));
        half thread = (half)(broad.x * 0.30 + cord.x * 0.42) + small * 0.28h;
        half white = smoothstep(lerp(0.60h, 0.26h, shore), lerp(0.86h, 0.62h, shore), thread);
        half3 side = half3(SafeNormalize(float3(n0.z + 0.001, 0.0, -n0.x)));
        half3 n = normalize(n0 - side * (half)(cord.y * 0.17 + broad.y * 0.08));
        half behind = saturate(-dot(viewDir, sunDir));
        half3 direct = sun * ((saturate((dot(n, sunDir) + 0.45h) * 0.69h) + behind * behind * behind * 0.40h) * shadow);
        half3 clear = lerp(_ShallowColor.rgb, _DeepColor.rgb, depth * 0.72h) * (0.72h + 0.50h * (half)broad.x);
        half rim = 1.0h - saturate(dot(n, viewDir));
        half3 fall = lerp(clear * (direct + i.ambient * 0.92h + 0.05h), _SkyTintColor.rgb * (0.45h + 0.55h * shadow), 0.04h + 0.46h * rim * rim * rim);
        half spark = pow(max(saturate(dot(n, SafeNormalize(sunDir + viewDir))), 0.001h), 42.0h) * _GlintIntensity * shadow * (1.0h - white * 0.6h);
        fall = lerp(fall, _FoamColor.rgb * (direct * 0.66h + i.ambient * 0.80h + 0.10h) * (0.84h + 0.24h * small), white)
             + _SunGlintColor.rgb * sun * (spark * 0.55h);
        return half4(MixFog(fall, i.normalFog.w), 1.0h);
    }

    float t = _CRWave0.w > 0.001 ? _CRWaveTime : _Time.y;
    half3 color, glint, foamLight;
    half foam = 0.0h;

    UNITY_BRANCH
    if (_RealWater > 0.5h)
    {
        // The sea, and the chocolate river.
        float2 wind = dot(_CRWaterWind.xy, _CRWaterWind.xy) > 0.01 ? _CRWaterWind.xy : float2(0.42, 0.91);
        half storm = saturate(max(_StormFactor, (half)_CRWaterWind.w));
        half choco = saturate(max(_ChocoAmount, brown));
        half2 slope = half2(0.0h, 0.0h), fine = half2(0.0h, 0.0h), fold = half2(0.0h, 0.0h);
        half cream = 0.0h, foldTop = 0.5h;
        UNITY_BRANCH
        if (choco < 0.99h)
            MidSeaWaves(xz, t, wind, storm, dist, slope, fine);
        UNITY_BRANCH
        if (choco > 0.01h)
            EvalRealChocolateFlow(xz, t, wind, fold, cream, foldTop);

        half ringLight = 0.0h;
        half rain = saturate((half)_CRRain) * (1.0h - choco) * (half)(1.0 - smoothstep(14.0, 50.0, dist));
        UNITY_BRANCH
        if (rain > 0.01h)
        {
            float crest;
            half2 ring = half2(WaterRainRingCell(xz, 1.45, 0.78, 2.3, crest)) * (0.20h * rain);
            slope += ring;
            fine += ring;
            ringLight = (half)crest * rain * 0.24h;
        }
        slope = lerp(slope, fold, choco);
        half3 n = normalize(half3(n0.x - slope.x, n0.y, n0.z - slope.y));
        half3 nFine = normalize(half3(n0.x - fine.x, n0.y, n0.z - fine.y));
        half nv = saturate(dot(n, viewDir)), f = 1.0h - nv, f2 = f * f, nl = dot(n, sunDir);

        half clear = (1.0h - smoothstep(0.0h, 0.42h, depth)) * (1.0h - storm * 0.55h);
        half3 water = lerp(_ShallowColor.rgb, _SeabedColor.rgb * 0.85h, clear * 0.48h);
        water = lerp(water, _DeepColor.rgb, saturate(sqrt(max(depth, 0.0h)) * lerp(0.80h, 0.88h, depth) + f * 0.20h));
        water += _ShallowColor.rgb * half3(0.45h, 0.82h, 0.68h) * (top * (0.29h - 0.13h * dot(viewDir, sunDir)) * (1.0h - storm * 0.75h) * shadow);
        water = lerp(water, water * half3(1.24h, 1.32h, 1.28h) + half3(0.024h, 0.036h, 0.032h), smoothstep(0.28h, 0.88h, top) * storm * 0.72h);

        half ribbons = 0.0h;
        if (choco > 0.01h)
        {
            half3 thick = lerp(_AccentColor.rgb * 0.84h, _ShallowColor.rgb, saturate((1.0h - depth) * 0.48h + foldTop * 0.34h));
            ribbons = saturate(cream * 0.72h + smoothstep(0.55h, 0.94h, shore) * 0.18h);
            thick = lerp(thick, lerp(lerp(_ShallowColor.rgb, _CreamColor.rgb, 0.48h), _CreamColor.rgb, saturate(cream * 1.15h)), ribbons);
            water = lerp(water, thick, choco);
        }

        half mirror = lerp(saturate((0.02h + 0.98h * f2 * f2 * f) * _FresnelStrength), saturate((0.035h + 0.36h * f2 * f) * (1.0h - ribbons * 0.45h)), choco);
        half3 sky = MidWaterSky(reflect(-viewDir, n));
        sky *= lerp(half3(1.0h, 1.0h, 1.0h), half3(0.84h, 0.76h, 0.69h), choco);
        sky = max(sky, half3(0.085h, 0.105h, 0.105h) * (storm * (1.0h - choco))) * (0.68h + 0.32h * shadow);

        half3 body = water * (sun * (saturate((nl + 0.28h) * 0.78h) * shadow * 0.88h) + i.ambient * lerp(0.96h, 1.08h, storm) + lerp(0.04h, 0.065h, storm));
        color = lerp(body, sky, mirror) + sky * (ringLight * 0.45h);

        // Sun on the water: a soft path and small sharp sparks in it.
        half3 h = SafeNormalize(sunDir + viewDir);
        half nh = max(saturate(dot(n, h)), 0.001h), nhFine = max(saturate(dot(nFine, h)), 0.001h);
        half near = (half)(1.0 - smoothstep(10.0, 44.0, dist));
        half path = pow(nh, lerp(max(22.0h, _GlintPower * 0.28h), 72.0h, near));
        half sharp = 0.0h;
        UNITY_BRANCH
        if (path > 0.05h && choco < 0.9h)
        {
            half cells = CRMidNoise(xz * lerp(3.4, 8.2, near) + float2(t * 2.1, t * -1.6)) * CRMidNoise(xz * lerp(7.2, 14.6, near) - float2(t * 2.7, t * 1.9));
            sharp = pow(nhFine, lerp(max(120.0h, _GlintPower * 1.25h), 320.0h, near))
                  + smoothstep(lerp(0.86h, 0.91h, near), 0.992h, nhFine * 0.80h + cells * 0.34h) * smoothstep(0.16h, 0.72h, path) * 1.65h;
        }
        half seaGlint = (path * lerp(0.10h, 0.025h, near) + sharp) * _GlintIntensity * (1.0h - storm * 0.72h);
        half thickGlint = (pow(nh, 24.0h) * 0.48h + pow(nh, 72.0h) * 0.34h) * (1.0h - ribbons * 0.35h);
        glint = min(_SunGlintColor.rgb * sun * (lerp(seaGlint, thickGlint, choco) * shadow), half3(1.6h, 1.6h, 1.6h));

        // Lacy foam on the shore and on steep wave tops.
        half cap = smoothstep(lerp(0.115h, 0.092h, storm), lerp(0.210h, 0.187h, storm), steep) * smoothstep(lerp(0.50h, 0.46h, storm), lerp(0.76h, 0.72h, storm), top) * free;
        UNITY_BRANCH
        if ((shore > 0.52h || cap > 0.015h) && choco < 0.98h)
        {
            half nA = CRMidNoise(xz * 0.46 + float2(t * 0.40, t * -0.29));
            half nB = CRMidNoise(xz * 1.32 - float2(t * 0.54, t * 0.46) + nA * 1.15);
            half nC = CRMidNoise(xz * 3.15 + float2(t * 0.76, t * -0.58));
            half web = smoothstep(0.56h, 0.88h, (1.0h - abs(nB * 2.0h - 1.0h)) * 0.72h + nC * 0.40h);
            half lace = saturate(max(web * 0.94h, smoothstep(0.36h, 0.72h, nB * 0.55h + nC * 0.45h) * 0.62h));
            half hole = smoothstep(0.28h, 0.58h, nC * 0.58h + nB * 0.42h);
            half reach = smoothstep(lerp(0.86h, 0.56h, nA), 0.985h, shore);
            half thin = lerp(0.76h, 0.22h, reach);
            half cover = smoothstep(thin, thin + 0.24h, lace) * reach * (0.16h + 0.84h * hole) * 0.82h;
            cover = max(cover, smoothstep(0.34h, 0.74h, lace + cap * 0.36h) * hole * cap * lerp(0.75h, 0.96h, storm));
            float laceNear = 1.0 - smoothstep(12.0, 30.0, dist);
            UNITY_BRANCH
            if (laceNear > 0.01 && cover > 0.02h)
            {
                half dense = smoothstep(0.05h, 0.85h, cover);
                half bubble = (half)FoamBubble(xz * 3.6 + float2(nB, nC) * 1.25 - wind * (t * 0.20));
                half strands = smoothstep(lerp(0.56h, 0.10h, dense), lerp(0.73h, 0.46h, dense), bubble);
                half film = 0.18h * smoothstep(0.03h, 0.45h, cover);
                cover = lerp(cover, min(film + strands * 0.72h, 0.90h) * smoothstep(0.02h, 0.12h, cover), (half)laceNear);
            }
            foam = saturate(cover * _FoamStrength * (1.0h - choco));
        }
        foamLight = _FoamColor.rgb * (sun * (saturate(nl) * 0.68h * shadow) + i.ambient * 0.86h + 0.14h);
        color = lerp(color + glint * (1.0h - foam * 0.88h), foamLight, foam);
    }
    else
    {
        // Rivers, ponds and lagoons, and the drawn water of the dream worlds.
        half2 slope;
        half lost = 0.0h, sparkle;
        UNITY_BRANCH
        if (_RealWater > 0.1h)
        {
            MidRipples(xz, t, slope, lost, sparkle);
        }
        else
        {
            half2 gA, gB;
            EvalProceduralRipples(xz, t, _RippleScale, _RippleSpeedA.xy, _RippleSpeedB.xy, gA, gB);
            slope = gA + gB * 0.82h;
            sparkle = abs(gA.x * gB.y - gA.y * gB.x);
        }
        half fade = (half)saturate(1.0 - (dist - 42.0) / 170.0);
        slope *= _RippleStrength * 0.24h * fade;
        half3 n = normalize(half3(n0.x - slope.x, n0.y, n0.z - slope.y));
        half nv = saturate(dot(n, viewDir) + lost * _RippleStrength * 0.16h), nl = dot(n, sunDir);

        half3 deep = lerp(_DeepColor.rgb, half3(0.03h, 0.30h, 0.42h), 0.32h * step(_BankMirror.a, 0.1h));
        half3 water = lerp(_ShallowColor.rgb, deep, saturate(depth * 0.76h + (1.0h - nv) * 0.34h + (slope.x + slope.y) * 0.14h));
        water = lerp(water + _ShallowColor.rgb * (top * (0.20h + 0.16h * (1.0h - depth))), _AccentColor.rgb, brown);

        half3 r = reflect(-viewDir, n);
        half3 sky = _SkyTintColor.rgb * lerp(0.92h, 1.12h, saturate(r.y * 0.85h + 0.25h));
        half bank = 0.0h;
        if (_RealWater > 0.1h)
        {
            sky = lerp(sky, MidWaterSky(half3(r.x, max(r.y, 0.06h), r.z)), 0.60h);
            half edge = _BankMirror.a * (0.62h + 0.76h * CRMidNoise(float2(r.x * rcp(abs(r.z) + 0.35h) * 9.0, 3.7)));
            bank = (1.0h - smoothstep(edge * 0.55h, edge * 1.25h + 0.01h, r.y)) * step(0.001h, _BankMirror.a);
        }
        half mirror = saturate(pow(max(1.0h - nv, 0.001h), _FresnelPower) * _FresnelStrength * (1.0h - brown * 0.50h));
        half3 direct = sun * (lerp(saturate(nl), saturate((nl + 0.38h) * 0.7246h), 0.72h) * shadow);
        sky = lerp(sky * (0.55h + 0.45h * shadow), _BankMirror.rgb * (sun * 0.42h + i.ambient * 0.80h), bank);
        color = lerp(water * (direct + i.ambient * 0.92h + 0.10h), sky, mirror);

        half nh = max(saturate(dot(n, SafeNormalize(sunDir + viewDir))), 0.001h);
        half core = pow(nh, max(18.0h, _GlintPower * 0.52h));
        half shine = pow(nh, max(12.0h, _GlintPower * 0.20h)) * 0.28h + pow(nh, _GlintPower) * 1.45h
                   + smoothstep(0.56h, 0.94h, saturate(core + sparkle * 0.34h * fade)) * 0.72h;
        glint = _SunGlintColor.rgb * sun * (shine * _GlintIntensity * shadow);

        half cap = smoothstep(0.085h, 0.20h, steep) * smoothstep(0.32h, 0.78h, top) * free;
        UNITY_BRANCH
        if (shore > 0.01h || cap > 0.01h)
        {
            float2 at = xz * _FoamScale;
            half p = CRMidNoise(at + float2(t * _FoamSpeed, t * _FoamSpeed * -0.63)) * 0.60h
                   + CRMidNoise(at * 2.15 - float2(t * _FoamSpeed * 0.71, t * _FoamSpeed * 0.89)) * 0.40h;
            half lap = (half)sin(shore * 14.0 - t * 2.5 + p * 4.0) * 0.5h + 0.5h;
            half rim = max(smoothstep(0.56h, 0.80h, shore + (p - 0.5h) * 0.28h),
                           smoothstep(0.24h, 0.58h, shore) * smoothstep(0.45h, 0.78h, lap * 0.52h + p * 0.58h) * 0.80h) * step(0.01h, shore);
            foam = saturate(max(rim, smoothstep(0.34h, 0.72h, p + cap * 0.45h) * cap * 0.95h) * _FoamStrength);
        }
        foamLight = _FoamColor.rgb * (direct * 0.62h + i.ambient * 0.78h + 0.26h);
        color = lerp(color + glint * (1.0h - foam * 0.85h), foamLight, foam);
    }
    return half4(MixFog(color, i.normalFog.w), 1.0h);
}

#endif
