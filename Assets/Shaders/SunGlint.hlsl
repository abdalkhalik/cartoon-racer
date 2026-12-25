#ifndef CARTOON_RACER_SUN_GLINT_INCLUDED
#define CARTOON_RACER_SUN_GLINT_INCLUDED

// =============================================================================
//  CartoonRacer sun highlight (GGX, the short form Unity uses on phones), without
//  the reflectance and the light colour. Shared by all lit shaders.
//  Phones calculate "half" with 16 bits. Where a glossy surface shines, N.H is so
//  close to 1 that its last steps would show as rings. Therefore 1 - N.H^2 comes
//  from the cross product and the sum is done in float. The cross product is the
//  same for a surface that faces away, and there is no highlight on that one.
// =============================================================================
half CRSunGlint(half3 normalWS, half3 lightDir, half3 viewDirWS, half roughness, half roughness2, float ceiling)
{
    float3 halfDir = SafeNormalize(float3(lightDir) + float3(viewDirWS));
    float3 side = cross(float3(normalWS), halfDir);
    float away = dot(float3(normalWS), halfDir) > 0.0 ? dot(side, side) : 1.0;
    float ldoth = saturate(dot(float3(lightDir), halfDir));
    float r2 = (float)roughness2;
    float d = away * (1.0 - r2) + r2 + 0.00001;
    float below = d * d * max(0.1, ldoth * ldoth) * ((float)roughness * 4.0 + 2.0);
    return (half)min(r2 / max(below, 1e-5), ceiling);
}

#endif
