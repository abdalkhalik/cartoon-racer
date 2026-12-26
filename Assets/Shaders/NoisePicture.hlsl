#ifndef CARTOON_RACER_NOISE_PICTURE_INCLUDED
#define CARTOON_RACER_NOISE_PICTURE_INCLUDED

// =============================================================================
//  CartoonRacer smooth noise, read from one small picture that NoisePicture.cs makes
//  (128 x 128 random greys, repeating). The place between two greys follows the same
//  soft curve as noise that is calculated, so it looks the same, but it takes one fast
//  picture read instead of about sixty steps. That is most of the work of a ground pixel.
// =============================================================================
TEXTURE2D(_CRNoiseTex);
SAMPLER(sampler_CRNoiseTex);

float ValueNoise2D(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float2 u = f * f * (3.0 - 2.0 * f);
    return SAMPLE_TEXTURE2D_LOD(_CRNoiseTex, sampler_CRNoiseTex, (i + u + 0.5) * 0.0078125, 0.0).r;
}

// The same in three directions: every whole step of z looks at another place of the picture.
float ValueNoise3D(float3 p)
{
    float3 i = floor(p);
    float3 f = p - i;
    float3 u = f * f * (3.0 - 2.0 * f);
    float2 at = i.xy + float2(37.0, 17.0) * i.z + u.xy + 0.5;
    float near = SAMPLE_TEXTURE2D_LOD(_CRNoiseTex, sampler_CRNoiseTex, at * 0.0078125, 0.0).r;
    float next = SAMPLE_TEXTURE2D_LOD(_CRNoiseTex, sampler_CRNoiseTex, (at + float2(37.0, 17.0)) * 0.0078125, 0.0).r;
    return lerp(near, next, u.z);
}

// Noise with its slope: (value, change along x, change along y). A second picture holds, for every
// grey, also its right, upper and upper right neighbour, so one read gives all four corners.
TEXTURE2D(_CRNoiseCornersTex);
SAMPLER(sampler_CRNoiseCornersTex);

float3 ValueNoiseGrad2D(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float2 u = f * f * (3.0 - 2.0 * f);
    float2 du = 6.0 * f * (1.0 - f);
    float4 c = SAMPLE_TEXTURE2D_LOD(_CRNoiseCornersTex, sampler_CRNoiseCornersTex, (i + 0.5) * 0.0078125, 0.0);
    float across = c.y - c.x, up = c.z - c.x, both = c.x - c.y - c.z + c.w;
    return float3(c.x + across * u.x + up * u.y + both * u.x * u.y, du * float2(across + both * u.y, up + both * u.x));
}

#endif
