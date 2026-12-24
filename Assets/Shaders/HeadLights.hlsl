#ifndef CARTOON_RACER_HEADLIGHTS_INCLUDED
#define CARTOON_RACER_HEADLIGHTS_INCLUDED

// =============================================================================
//  CartoonRacer Real-Look Headlights, Rival Ground Pools & Local Lamps
//  Zero Unity Light objects, zero texture lookups, noise-free analytical optics.
//  All uniforms live outside UnityPerMaterial to preserve SRP Batcher compatibility.
// =============================================================================

float4 _CRHeadPos;     // xyz = player vehicle root pos, w = headlight strength (0 = off)
float4 _CRHeadDir;     // xyz = normalized player forward, w = cone half-width (tan half-angle)
float4 _CRHeadRight;   // xyz = normalized player right,   w = player rear red glow strength (0 = off)
float4 _CRHeadColor;   // rgb = warm white beam colour (linear), w = 1.0 twin beams, 0.0 single beam

float4 _CRRivalPos[4]; // xyz = rival root pos, w = front pool strength (ground shader only)
float4 _CRRivalDir[4]; // xyz = normalized rival forward, w = rear red glow strength
float  _CRRivalCount;

float4 _CRLampPos[8];  // xyz = local lamp pos, w = radius (m)
float4 _CRLampCol[8];  // rgb = linear light colour * intensity, w = distance fade (0..1)
float  _CRLampCount;

// Evaluates one noise-free dipped headlight beam from lampPos aimed along beamDir (tilted 2.5 deg down).
// Returns diffuse scalar irradiance contribution and optional wet specular scalar for ground surfaces.
float CREvalSingleHeadBeam(
    float3 posWS,
    half3  normalWS,
    float3 lampPos,
    float3 beamDir,
    float3 beamRight,
    float3 beamUp,
    float  halfWidth,
    bool   evalWetSpec,
    half3  viewDirWS,
    half   smoothness,
    out float outSpecWeight)
{
    outSpecWeight = 0.0;

    float3 toFrag = posWS - lampPos;
    float z = dot(toFrag, beamDir);
    if (z <= 0.15 || z >= 56.0)
        return 0.0;

    float x = dot(toFrag, beamRight);
    float y = dot(toFrag, beamUp);
    float invZ = rcp(max(z, 0.5));
    float ax = x * invZ;
    float ay = y * invZ;

    // Horizontal cone with bright central oval core.
    float absAx = abs(ax);
    if (absAx >= halfWidth)
        return 0.0;

    // Sharp dipped-beam upper cutoff edge (~2.6..4.8 deg above the -2.5 deg beam axis)
    // and smooth lower bound so light never projects back beneath the vehicle.
    float upperCutoff = 1.0 - smoothstep(0.045, 0.085, ay);
    if (upperCutoff <= 0.0005)
        return 0.0;
    float lowerBound = smoothstep(-0.44, -0.14, ay);

    float outerCone = 1.0 - smoothstep(halfWidth * 0.42, halfWidth, absAx);
    float innerCore = 1.0 - smoothstep(0.0, halfWidth * 0.58, absAx);
    float vCore = exp(-ay * ay * 88.0);

    // Bright oval 6..22 m ahead, soft continuous falloff to 55 m.
    float nearRamp = smoothstep(0.35, 5.2, z);
    float oval = smoothstep(3.0, 7.5, z) * (1.0 - smoothstep(19.0, 31.0, z));
    float farLin = 1.0 - smoothstep(14.0, 55.0, z);
    float farFall = farLin * sqrt(max(farLin, 0.0));
    float rangeAtten = farFall / (1.0 + 0.0010 * z * z);

    float beamShape = outerCone * upperCutoff * lowerBound * nearRamp * rangeAtten
                    * (0.48 + 0.65 * oval * (0.42 + 0.58 * innerCore * vCore));
    if (beamShape <= 0.0005)
        return 0.0;

    float distSq = dot(toFrag, toFrag);
    float invDist = rsqrt(max(distSq, 1e-4));
    half3 lightDir = half3(-toFrag * invDist);

    half rawNdotL = dot(normalWS, lightDir);
    if (rawNdotL <= 0.0h)
        return 0.0;

    // Grazing micro-facet response keeps flat road ahead bright and normal bumps crisp
    // while preventing vertical walls directly facing the car from clipping white.
    float ndotl = (float)rawNdotL;
    float incidence = ndotl / (ndotl + 0.12);

    if (evalWetSpec)
    {
        // Forward-camera wet road streak: combine true GGX half-vector glint (catches bumpy
        // wet road facets and oblique angles) with a soft grazing wet-sheen lobe along the beam.
        half3 halfDir = SafeNormalize(lightDir + viewDirWS);
        half ndoth = saturate(dot(normalWS, halfDir));
        half specPow = lerp(18.0h, 96.0h, smoothness);
        float glintA = pow(max((float)ndoth, 1e-4), (float)specPow);

        half3 grazingHalf = SafeNormalize(lightDir + viewDirWS + normalWS * 0.92h);
        half gNdotH = saturate(dot(normalWS, grazingHalf));
        float glintB = pow(max((float)gNdotH, 1e-4), (float)lerp(8.0h, 24.0h, smoothness));

        float specAlign = (0.35 + 0.65 * innerCore) * (0.30 + 0.70 * saturate((float)normalWS.y));
        outSpecWeight = beamShape * (glintA * 1.15 + glintB * 0.62) * specAlign;
    }

    return beamShape * incidence;
}

// Evaluates player headlights + nearest local lamps (shared core for all real shaders).
half3 CREvalHeadAndLampsCore(
    float3 posWS,
    half3  normalWS,
    bool   excludePlayerSelf,
    bool   evalWetSpec,
    half3  viewDirWS,
    half   smoothness,
    half   wetFactor,
    out half3 outSpec)
{
    outSpec = half3(0.0h, 0.0h, 0.0h);

    float headStr = _CRHeadPos.w;
    int lampCount = min((int)(_CRLampCount + 0.5), 8);

    // Single fast-out branch when both headlights and local lamps are inactive.
    UNITY_BRANCH
    if (headStr <= 0.001 && lampCount <= 0)
        return half3(0.0h, 0.0h, 0.0h);

    half3 added = half3(0.0h, 0.0h, 0.0h);

    // ---- Player Headlights (2 overlapping beams for cars/tanks, 1 centered beam for bikes) ----
    UNITY_BRANCH
    if (headStr > 0.001)
    {
        float3 vehPos   = _CRHeadPos.xyz;
        float3 vehFwd   = _CRHeadDir.xyz;
        float3 vehRight = _CRHeadRight.xyz;
        float3 vehUp    = normalize(cross(vehFwd, vehRight));

        float selfGate = 1.0;
        if (excludePlayerSelf)
        {
            // Keep player's own vehicle body, wheels, turret and driver completely unlit by
            // their own headlights while still lighting rival vehicles/drivers directly ahead.
            float3 relSelf = posWS - vehPos;
            float fwdSelf = dot(relSelf, vehFwd);
            float latSqSelf = max(0.0, dot(relSelf, relSelf) - fwdSelf * fwdSelf);
            if (latSqSelf < 5.5)
                selfGate = smoothstep(2.15, 2.85, fwdSelf);
        }

        if (selfGate > 0.001)
        {
            // Tilt beams 2.5 deg downward from 0.7 m height at the front lamp housing.
            const float cosTilt = 0.9990482;
            const float sinTilt = 0.0436194;
            float3 beamDir = normalize(vehFwd * cosTilt - vehUp * sinTilt);
            float3 beamUp  = normalize(vehFwd * sinTilt + vehUp * cosTilt);

            bool twin = (_CRHeadColor.w > 0.5);
            float noseOffset = twin ? 1.65 : 0.95;
            float halfWidth = max(_CRHeadDir.w, 0.15);
            float3 noseCenter = vehPos + vehFwd * noseOffset + vehUp * 0.70;

            float totalDiff = 0.0;
            float totalSpec = 0.0;

            if (twin)
            {
                float sL, sR;
                float dL = CREvalSingleHeadBeam(
                    posWS, normalWS, noseCenter - vehRight * 0.58,
                    beamDir, vehRight, beamUp, halfWidth,
                    evalWetSpec, viewDirWS, smoothness, sL);
                float dR = CREvalSingleHeadBeam(
                    posWS, normalWS, noseCenter + vehRight * 0.58,
                    beamDir, vehRight, beamUp, halfWidth,
                    evalWetSpec, viewDirWS, smoothness, sR);
                totalDiff = (dL + dR) * 0.62;
                totalSpec = (sL + sR) * 0.62;
            }
            else
            {
                float sC;
                float dC = CREvalSingleHeadBeam(
                    posWS, normalWS, noseCenter,
                    beamDir, vehRight, beamUp, halfWidth,
                    evalWetSpec, viewDirWS, smoothness, sC);
                totalDiff = dC * 1.05;
                totalSpec = sC * 1.05;
            }

            float beamGain = headStr * selfGate * 3.1;
            added += half3(_CRHeadColor.rgb) * (half)(totalDiff * beamGain);
            if (evalWetSpec && wetFactor > 0.01h && totalSpec > 0.0005)
                outSpec += half3(_CRHeadColor.rgb) * (half)(totalSpec * beamGain * 0.42) * wetFactor;
        }
    }

    // ---- Nearest Local Lamps (street lamps, sodium lamps, work lamps, lava & crystals) ----
    if (lampCount > 0)
    {
        for (int i = 0; i < lampCount; i++)
        {
            float4 lp = _CRLampPos[i];
            float rad = max(lp.w, 0.1);
            float3 toL = lp.xyz - posWS;
            float distSq = dot(toL, toL);
            if (distSq >= rad * rad)
                continue;

            float dist = sqrt(max(distSq, 1e-6));
            float u = saturate(1.0 - dist / rad);
            float falloff = u * u * u * (3.0 - 2.0 * u);

            half3 lDir = half3(toL / dist);
            half wrapDiff = saturate((dot(normalWS, lDir) + 0.35h) / 1.35h);

            float4 lc = _CRLampCol[i];
            half lampGain = (half)(falloff * lc.w);
            half3 lampCol = half3(lc.rgb) * lampGain;
            added += lampCol * wrapDiff;

            if (evalWetSpec && wetFactor > 0.02h)
            {
                half3 lHalf = SafeNormalize(lDir + viewDirWS);
                half lNdotH = saturate(dot(normalWS, lHalf));
                half lSpec = pow(max(lNdotH, 1e-4h), lerp(16.0h, 80.0h, smoothness)) * saturate(dot(normalWS, lDir));
                outSpec += lampCol * (lSpec * 0.45h * wetFactor);
            }
        }
    }

    return added;
}

// Primary shared entry point for SceneryReal and LeafReal (player headlights + local lamps).
half3 CRHeadAndLocalLights(float3 posWS, half3 normalWS)
{
    half3 unusedSpec;
    return CREvalHeadAndLampsCore(posWS, normalWS, false, false, half3(0.0h, 1.0h, 0.0h), 0.0h, 0.0h, unusedSpec);
}

// Entry point for Crafted vehicles & drivers (local lamps for all, player headlights for rivals only).
half3 CRHeadAndLocalLightsCrafted(float3 posWS, half3 normalWS)
{
    half3 unusedSpec;
    return CREvalHeadAndLampsCore(posWS, normalWS, true, false, half3(0.0h, 1.0h, 0.0h), 0.0h, 0.0h, unusedSpec);
}

// GroundReal entry point: player headlights + local lamps + wet specular streak
// + soft red tail-light glow behind player (0.3..3 m) + 4 closest rival front/rear ground pools.
half3 CRHeadAndLocalLightsGround(
    float3 posWS,
    half3  normalWS,
    half3  viewDirWS,
    half   smoothness,
    half   wetMask,
    out half3 outSpec)
{
    outSpec = half3(0.0h, 0.0h, 0.0h);

    int rivalCount = min((int)(_CRRivalCount + 0.5), 4);
    UNITY_BRANCH
    if (_CRHeadPos.w <= 0.001 && _CRHeadRight.w <= 0.001 && _CRLampCount < 0.5 && rivalCount <= 0)
        return half3(0.0h, 0.0h, 0.0h);

    half activeWet = saturate(wetMask * (0.45h + 0.55h * smoothness));
    half3 added = CREvalHeadAndLampsCore(posWS, normalWS, false, true, viewDirWS, smoothness, activeWet, outSpec);

    // ---- Player rear red tail-light glow on ground (0.3 to 3 m behind rear bumper, stronger while braking) ----
    float tailStr = _CRHeadRight.w;
    if (tailStr > 0.001)
    {
        float3 rel = posWS - _CRHeadPos.xyz;
        float dy = abs(rel.y);
        if (dy < 1.5)
        {
            float back = -dot(rel, _CRHeadDir.xyz);
            float rearOff = (_CRHeadColor.w > 0.5) ? 1.45 : 0.95;
            float behind = back - rearOff;
            if (behind > -0.35 && behind < 3.4)
            {
                float lat = dot(rel, _CRHeadRight.xyz);
                float rearLong = smoothstep(-0.25, 0.32, behind) * (1.0 - smoothstep(0.85, 3.15, behind));
                float rearLat = exp(-lat * lat * ((_CRHeadColor.w > 0.5) ? 0.42 : 0.78));
                float rearY = 1.0 - smoothstep(0.45, 1.45, dy);
                half upMask = saturate(normalWS.y * 0.85h + 0.15h);
                half redPool = (half)(rearLong * rearLat * rearY * tailStr) * upMask;
                half3 redCol = half3(1.0h, 0.07h, 0.025h);
                added += redCol * (redPool * 0.50h);
                if (activeWet > 0.02h)
                    outSpec += redCol * (redPool * activeWet * 0.22h);
            }
        }
    }

    // ---- Four closest rivals: short warm front pool + soft red rear glow (ground only) ----
    if (rivalCount > 0)
    {
        half3 warmPoolCol = half3(_CRHeadColor.rgb);
        half3 tailRedCol  = half3(1.0h, 0.07h, 0.025h);
        half upMask = saturate(normalWS.y * 0.85h + 0.15h);

        for (int ri = 0; ri < rivalCount; ri++)
        {
            float4 rp = _CRRivalPos[ri];
            float4 rd = _CRRivalDir[ri];
            float3 d = posWS - rp.xyz;
            float dy = abs(d.y);
            if (dy > 1.6)
                continue;
            float distSqXZ = dot(d.xz, d.xz);
            if (distSqXZ > 360.0)
                continue;

            float along = dot(d, rd.xyz);
            float3 latVec = d - rd.xyz * along;
            float latSq = dot(latVec.xz, latVec.xz);
            float yMask = 1.0 - smoothstep(0.45, 1.50, dy);

            // Short warm ground pool ahead (1..16 m).
            if (rp.w > 0.001 && along > 0.3 && along < 17.5)
            {
                float wAtZ = 1.55 + along * 0.26;
                float pLong = smoothstep(0.55, 3.2, along) * (1.0 - smoothstep(6.8, 16.5, along));
                float pLat = exp(-latSq / max(wAtZ * wAtZ, 0.25));
                half frontPool = (half)(pLong * pLat * yMask * rp.w * 1.15) * upMask;
                added += warmPoolCol * frontPool;
                if (activeWet > 0.02h)
                    outSpec += warmPoolCol * (frontPool * activeWet * 0.20h);
            }

            // Soft red tail glow behind rival (0.3..3 m).
            if (rd.w > 0.001 && along < -0.9 && along > -4.8)
            {
                float rBehind = -along - 1.35;
                float rLong = smoothstep(-0.25, 0.32, rBehind) * (1.0 - smoothstep(0.85, 3.15, rBehind));
                float rLat = exp(-latSq * 0.45);
                half rPool = (half)(rLong * rLat * yMask * rd.w) * upMask;
                added += tailRedCol * (rPool * 0.46h);
                if (activeWet > 0.02h)
                    outSpec += tailRedCol * (rPool * activeWet * 0.18h);
            }
        }
    }

    return added;
}

#endif // CARTOON_RACER_HEADLIGHTS_INCLUDED
