#ifndef CARTOON_RACER_CRAFTED_MID_INCLUDED
#define CARTOON_RACER_CRAFTED_MID_INCLUDED

// =============================================================================
//  Crafted at "Medium" (_CR_MID): vehicles, drivers and pickups for middle phones.
//  Same paint, pictures, rubber, dust and mud as the full version. Left out: stone chips,
//  water drops and the orange skin of the paint. What the paint mirrors is a simple sky
//  and street, only chrome looks at the picture of the world around it.
// =============================================================================

#include "MidLevel.hlsl"

struct Varyings
{
    float4 positionCS  : SV_POSITION;
    float3 positionWS  : TEXCOORD0;
    half4  normalFog   : TEXCOORD1; // xyz = normal, w = fog
    half4  color       : TEXCOORD2; // rgb = colour (linear, with the paint), a = smoothness
    half4  extra       : TEXCOORD3; // metal, paint, dark corners, glow
    float4 surfUV      : TEXCOORD4; // picture place, which picture, how strong
    float4 place       : TEXCOORD5; // xy = place in the dirt noise, z = picture number, w = side of a tyre
    half4  ambient     : TEXCOORD6; // rgb = light from the sky, a = where dust lies
    half4  fill        : TEXCOORD7; // rgb = light from the street, a = where mud sticks (glass: place of the bright band)
#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    float4 shadowCoord : TEXCOORD8;
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

half MidGrey(half3 c)
{
    return dot(c, half3(0.2126h, 0.7152h, 0.0722h));
}

Varyings vert(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
    half3 n = half3(TransformObjectToWorldNormal(input.normalOS));
    half3 nOS = half3(input.normalOS);
    half3 p = half3(input.positionOS.xyz);
    half4 extra = saturate(half4(input.extra));
    half photoLook = step(0.5h, _RealDetail);

    output.positionCS = posInputs.positionCS;
    output.positionWS = posInputs.positionWS;
    output.normalFog = half4(n, (half)ComputeFogFactor(posInputs.positionCS.z));
    output.extra = extra;
    output.surfUV = input.surfUV;

    half3 vc = saturate(input.color.rgb);
#if !defined(UNITY_COLORSPACE_GAMMA)
    vc = vc * (vc * (vc * 0.305306011h + 0.682171111h) + 0.0125222878h);
#endif
    half3 paint = photoLook > 0.5h ? RealEnamelPaint(_PaintColor.rgb) : _PaintColor.rgb;
    // Keep the stock path vertex-lit. A selected decal needs unpainted vertex
    // colour so its edges can be evaluated between vertices on the hood.
    output.color = half4(_Livery > 0.5h ? vc : vc * lerp(half3(1.0h, 1.0h, 1.0h), paint, extra.y), saturate(input.color.a));

    float id = input.surfUV.z;
    output.place = float4(input.positionOS.xz * 6.0 + input.positionOS.y * float2(4.7, -3.9),
                          id > 0.5 && id < 63.5 ? CRSlot(id) : -1.0, abs(input.normalOS.x));

    // Light from the sky, and what sky and street throw back into the shade.
    half3 sky = SampleSH(n);
    half grey = extra.y * step(0.6h, output.color.a + step(254.5, id)) * 0.65h * photoLook;
    output.ambient.rgb = lerp(sky, MidGrey(sky).xxx, grey);
    half3 sun = half3(_MainLightColor.rgb);
    half3 above = (_CRSkyHorizonColor.a > 0.5h && _CRSkyTopColor.a > 0.5h) ? lerp(_CRSkyHorizonColor.rgb, _CRSkyTopColor.rgb, 0.35h) : sky;
    half3 street = _CRGroundColor.a > 0.5h ? clamp(_CRGroundColor.rgb, half3(0.08h, 0.08h, 0.08h), half3(0.55h, 0.52h, 0.48h)) : half3(0.32h, 0.29h, 0.24h);
    above = lerp(above, MidGrey(above).xxx, grey);
    street = lerp(street, MidGrey(street).xxx, grey * 0.85h);
    half day = saturate(MidGrey(sun) * 0.48h);
    output.fill.rgb = (above * ((0.22h + 0.20h * saturate(n.y * 0.50h + 0.55h)) * (0.28h + 0.72h * day))
                    + street * sun * (0.46h * saturate(0.66h - n.y * 0.58h))) * photoLook;

#if defined(_CRAFTED_GLASS)
    half low = saturate(smoothstep(0.98h, 0.72h, p.y) * 0.90h + smoothstep(0.92h, 0.58h, extra.z) * 0.45h);
    output.ambient.a = low * lerp(0.11h, 0.24h, saturate((_Dust - 0.22h) * 1.282h)) * saturate(_Dust * 4.5h) * photoLook;
    output.fill.a = p.x * 0.95h + p.y * 0.65h;
#else
    // Dust: low on the body, behind the wheels, in the seams; later on the flat tops too.
    half more = smoothstep(0.24h, 1.0h, _Dust);
    half top = smoothstep(0.30h, 0.90h, nOS.y);
    half lowBand = 1.0h - smoothstep(0.05h, lerp(0.42h, 1.15h, more), p.y);
    half kick = (1.0h - smoothstep(0.18h, 0.60h, p.y))
              * saturate(smoothstep(0.35h, 0.80h, abs(p.x)) * smoothstep(1.35h, 0.65h, p.z) + smoothstep(-0.85h, -1.45h, p.z));
    half seam = smoothstep(0.10h, 0.70h, 1.0h - extra.z) * 0.75h;
    half near = saturate(lowBand * 0.85h + kick * (1.0h - top * 0.85h) * 0.55h + seam) * _Dust;
    output.ambient.a = (1.0h - (1.0h - near) * (1.0h - saturate(top * more * 0.62h + more * 0.42h * (1.0h - top * 0.5h)))) * photoLook;
    output.fill.a = saturate((0.75h - p.y) * 2.857h) * lerp(0.35h, 1.0h, saturate(smoothstep(0.38h, 0.78h, abs(p.x)) + smoothstep(-0.85h, -1.35h, p.z)))
                  * saturate(_Mud * 1.35h) * photoLook;
#endif

#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    output.shadowCoord = GetShadowCoord(posInputs);
#endif
    return output;
}

// Sky above, dark warm street below, with a soft or sharp line between them.
half3 MidAround(half3 r, half soft)
{
    half3 haze = CRMidHaze();
    half3 top = _CRSkyTopColor.a > 0.5h ? _CRSkyTopColor.rgb : haze;
    half3 sky = lerp(haze, top, saturate(r.y * 1.4h));
    half3 street = lerp(half3(0.14h, 0.095h, 0.058h), half3(0.042h, 0.028h, 0.016h), saturate(-r.y * 1.6h));
    return lerp(street, sky, smoothstep(-soft, soft, r.y));
}

half4 frag(Varyings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

    float3 toEye = _WorldSpaceCameraPos.xyz - i.positionWS;
    float dist = length(toEye);
    half3 viewDir = half3(toEye * rcp(max(dist, 0.001)));
    half3 normal = CRMidNormal(i.normalFog.xyz);
    half3 sunDir = half3(_MainLightPosition.xyz);
    half3 sun = half3(_MainLightColor.rgb);

    half3 albedo = i.color.rgb;
    half smooth = i.color.a;
    half metal = i.extra.x, paint = i.extra.y, open = i.extra.z, glow = i.extra.w;
    bool photoLook = _RealDetail > 0.5h;
    UNITY_BRANCH
    if (_Livery > 0.5h)
    {
        half3 lacquer = PanelPaint(TransformWorldToObject(i.positionWS));
        if (photoLook) lacquer = RealEnamelPaint(lacquer);
        albedo *= lerp(half3(1.0h, 1.0h, 1.0h), lacquer, paint);
    }

#if defined(_CRAFTED_GLASS)
    half3 r = reflect(-viewDir, normal);
    half f = 1.0h - saturate(dot(normal, viewDir));
    half f2 = f * f;
    half3 around = lerp(CRMidHaze(), _CRSkyTopColor.a > 0.5h ? _CRSkyTopColor.rgb : half3(0.42h, 0.64h, 0.88h), saturate(r.y * 1.4h + 0.15h));
    around = lerp(MidGrey(around).xxx, around, 0.60h);
    half3 body = albedo * _GlassTint.rgb * (i.ambient.rgb * 0.45h + sun * 0.22h);
    half3 color;
    half alpha;
    if (photoLook)
    {
        half dust = saturate(i.ambient.a);
        half d = (i.fill.a + r.y * 0.45h - 0.78h) * 3.8h;
        half band = saturate(rcp(1.0h + d * d * 1.4h + d * d * d * d * 0.6h) * (1.0h - dust * 2.5h));
        color = lerp(body, around * 0.85h, lerp(0.68h, 0.92h, f2 * f));
        color = lerp(color, CRMidHaze() * 0.92h, band * 0.35h);
        color = lerp(color, _DustColor.rgb * 0.72h * (sun * (saturate(dot(normal, sunDir)) * 0.8h) + i.ambient.rgb), saturate(dust * 4.0h));
        alpha = saturate(lerp(0.08h, 0.30h, f2 * f) + band * 0.09h + dust);
    }
    else
    {
        half much = saturate(0.14h + 0.86h * f2 * f2);
        half glint = saturate(dot(normal, SafeNormalize(sunDir + viewDir)));
        glint = pow(max(glint, 0.001h), 96.0h);
        color = body + min(around, half3(0.95h, 0.95h, 0.95h)) * (0.65h + 0.95h * much) + min(sun * glint, half3(0.75h, 0.75h, 0.75h));
        alpha = saturate(lerp(_GlassTint.a, 0.94h, much) + min(glint, 0.75h) * 0.35h);
    }
    color += albedo * (glow * _GlowStrength);
    return half4(MixFog(color, i.normalFog.w), alpha);
#else

#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    float4 shadowCoord = i.shadowCoord;
#elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
#else
    float4 shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
#endif
    half shadow = CRMidShadow(shadowCoord, i.positionWS);
    half lit = shadow * lerp(1.0h, open, 0.35h);
    half3 color, takes;

    UNITY_BRANCH
    if (photoLook)
    {
        float2 uv = i.surfUV.xy;
        float3 dp1 = ddx(i.positionWS), dp2 = ddy(i.positionWS);
        float2 du1 = ddx(uv), du2 = ddy(uv);
        half id = (half)i.surfUV.z;
        bool own = id > 254.5h;
        half skin = 0.0h, slope = 0.0h;
        half2 bend = half2(0.0h, 0.0h);

        UNITY_BRANCH
        if (own)
        {
            half3 photo = SAMPLE_TEXTURE2D(_SkinTex, sampler_SkinTex, uv).rgb;
            half3 detail = SAMPLE_TEXTURE2D(_SkinNTex, sampler_SkinNTex, uv).rgb;
            bend = detail.rg * 2.0h - 1.0h;
            slope = length(bend) * 0.5h;
            smooth = detail.b;
            albedo *= photo;
            skin = smoothstep(0.02h, 0.10h, photo.r - photo.g) * smoothstep(0.02h, 0.06h, photo.b)
                 * (1.0h - smoothstep(0.76h, 0.88h, (photo.r - photo.b) * rcp(max(photo.r, 0.01h)))) * step(paint, 0.5h);
        }
        else if (i.place.z > -0.5)
        {
            half much = saturate((half)i.surfUV.w);
            half3 photo = SAMPLE_TEXTURE2D_ARRAY(_CRRealColor, sampler_CRRealColor, uv, i.place.z).rgb;
            half3 detail = SAMPLE_TEXTURE2D_ARRAY(_CRRealDetail, sampler_CRRealDetail, uv, i.place.z).rgb;
            bend = (detail.rg * 2.0h - 1.0h) * much;
            smooth = lerp(smooth, detail.b, 0.6h * much);
            albedo = lerp(albedo, saturate(albedo * (photo * 2.7777778h)), much);
        }

        bend *= (half)(1.0 - smoothstep(18.0, 40.0, dist));
        UNITY_BRANCH
        if (dot(bend, bend) > 0.0002h)
        {
            float side = du1.x * du2.y - du1.y * du2.x;
            float3 t = dp1 * du2.y - dp2 * du1.y;
            float3 b = dp2 * du1.x - dp1 * du2.x;
            float s = (side > 0.0 ? 1.0 : -1.0) * rsqrt(max(max(dot(t, t), dot(b, b)), 1e-20));
            normal = SafeNormalize(normal + half3(t * (s * bend.x) + b * (s * bend.y)));
        }

        // What it is made of: rubber, cloth, paint.
        half grey = MidGrey(albedo);
        half most = max(albedo.r, max(albedo.g, albedo.b)), least = min(albedo.r, min(albedo.g, albedo.b));
        half tyre = step(grey, 0.085h) * step(most - least, most * 0.35h + 0.004h) * step(smooth, 0.40h) * step(paint, 0.5h) * step(metal, 0.3h);
        half cloth = (own ? 1.0h : 0.0h) * (1.0h - skin) * (1.0h - tyre) * (1.0h - smoothstep(0.34h, 0.42h, smooth));
        half coat = step(0.5h, paint * (1.0h - cloth)) * (own ? smoothstep(0.35h, 0.52h, smooth) : step(0.6h, smooth)) * (1.0h - skin);
        half shell = smoothstep(0.56h, 0.68h, smooth) * (1.0h - skin) * (1.0h - cloth) * (1.0h - tyre)
                   * ((id > 10.5h && id < 12.5h) ? 0.0h : 1.0h) * saturate(1.0h - metal * 3.0h);

        half big = 0.5h, small = 0.5h;
        UNITY_BRANCH
        if (_Dust + _Mud > 0.005h)
        {
            big = CRMidNoise(i.place.xy);
            small = CRMidNoise(i.place.xy * 3.8 + float2(11.3, 19.1));
        }
        half spots = lerp(0.74h, 1.17h, big * 0.65h + small * 0.35h);
        half dust = saturate(i.ambient.a * spots) * (1.0h - skin * 0.85h);

        if (tyre > 0.5h)
        {
            half nx = (half)i.place.w;
            half middle = 1.0h - smoothstep(0.20h, 0.50h, nx);
            half rim = smoothstep(0.22h, 0.52h, nx) * (1.0h - smoothstep(0.60h, 0.88h, nx));
            half wall = smoothstep(0.68h, 0.92h, nx);
            half raised = own ? saturate(smoothstep(0.025h, 0.14h, slope) + smoothstep(0.042h, 0.075h, grey) * 0.55h) : 0.45h;
            albedo = lerp(half3(0.082h, 0.079h, 0.075h), half3(0.066h, 0.064h, 0.061h), middle) * (own ? clamp(grey * 28.57h, 0.68h, 1.75h) : 1.0h);
            smooth = lerp(0.18h, 0.38h, middle);
            half film = saturate((wall * raised * saturate(_Dust * 2.0h + 0.25h) * saturate(_Dust * 6.0h) * 0.30h
                                + rim * lerp(0.34h, 0.48h, _Dust) * smoothstep(0.02h, 0.15h, _Dust)) * spots);
            half full = saturate(smoothstep(0.78h, 0.98h, _Dust) * 0.82h * spots);
            albedo = lerp(lerp(albedo, half3(0.24h, 0.215h, 0.185h), film), _DustColor.rgb * 0.68h, full);
            smooth = lerp(smooth, 0.11h, max(film, full));
            dust = max(film, full);
        }
        else
        {
            albedo = albedo * ((1.0h - dust) * (1.0h - dust * 0.45h)) + _DustColor.rgb * (0.72h * dust);
            smooth = lerp(smooth, 0.12h, dust);
            metal *= 1.0h - dust;
        }

        half mud = smoothstep(0.42h - _Mud * 0.28h, 0.82h - _Mud * 0.28h, big * 0.55h + small * 0.45h) * i.fill.a;
        albedo = lerp(albedo, _DustColor.rgb * 0.36h, mud);
        smooth = lerp(smooth, lerp(0.08h, 0.35h, saturate(_Wet)), mud);
        metal *= 1.0h - mud;

        half wet = saturate(_Wet);
        albedo *= 1.0h - 0.3h * wet;
        smooth = lerp(smooth, max(smooth, 0.9h), wet);
        coat *= saturate(1.0h - dust * 1.35h) * saturate(1.0h - mud * 1.35h);

        // Light.
        half f = 1.0h - saturate(dot(normal, viewDir));
        half f2 = f * f, f4 = f2 * f2, f5 = f4 * f;
        half mirrorCoat = min(0.04h + 0.96h * f5, 0.55h);
        half chrome = smoothstep(0.88h, 0.94h, metal);
        half3 f0 = lerp(lerp(half3(0.04h, 0.04h, 0.04h), albedo, metal), half3(0.86h, 0.86h, 0.86h), chrome);
        half3 body = albedo * ((1.0h - metal) * (1.0h - mirrorCoat * coat));

        half raw = dot(normal, sunDir);
        half nl = saturate(raw);
        half3 diff = lerp(nl.xxx, saturate((raw + half3(0.38h, 0.18h, 0.10h)) * half3(0.7246h, 0.8475h, 0.9091h)), skin * (1.0h - metal));
        half shade = 1.0h - saturate(nl * shadow * 1.35h);

        half rough = 1.0h - smooth;
        rough = max(rough * rough, 0.04h);
        rough = lerp(rough, 0.045h, coat) + (half)min(dist * 0.003, 0.12);
        half glint = min(CRSunGlint(normal, sunDir, viewDir, rough, rough * rough, 64.0) * nl * lerp(1.0h, 0.15h, cloth), 60.0h);
        half3 shine = min(sun * lerp(f0, half3(0.05h, 0.05h, 0.05h), coat) * (glint * lit), half3(6.0h, 6.0h, 6.0h));

        half arch = lerp(open, max(open, lerp(0.38h, 0.52h, tyre)), 0.55h);
        half person = (own ? 1.0h : 0.0h) * step(paint, 0.5h) * (1.0h - tyre);
        half3 indirect = body * (i.ambient.rgb * lerp(1.08h, 1.42h, shade) + i.fill.rgb * lerp(0.38h, 1.0h, shade))
                       * (arch * (1.0h + person * shade * lerp(0.15h, 0.42h, skin)));

        color = body * (sun * diff) * lit + shine + indirect;
        takes = body + albedo * (metal * 0.35h);

        // A thin light edge from the sky.
        half3 around = CRMidHaze();
        color += around * (albedo * 0.5h + 0.33h) * (f4 * saturate(normal.y * 0.45h + 0.65h) * lerp(1.0h, 0.65h, tyre) * lerp(0.05h, 0.13h, shade) * arch);

        // What paint, helmets and chrome mirror.
        half3 r = reflect(-viewDir, normal);
        UNITY_BRANCH
        if (id > 199.5h && id < 200.5h)
        {
            // Still water.
            r.y = abs(r.y);
            half much = 0.05h + 0.90h * f2 * f * (0.35h + 0.65h * f);
            half3 pool = CRMidMirror(r);
            if (_CRHeadPos.w > 0.01)
                pool = max(pool, GlossyEnvironmentReflection(r, 0.10h, 1.0h) * (half)saturate(_CRHeadPos.w));
            color = color * (1.0h - much) + pool * much;
        }
        else
        {
            half clear = max(coat, shell * 0.5h);
            half3 env = MidAround(r, 0.14h);
            env = lerp(MidGrey(env).xxx, env, 0.5h) * 0.75h;
            color += env * (mirrorCoat * clear * open);
            half bare = metal * (1.0h - coat);
            UNITY_BRANCH
            if (bare > 0.05h)
            {
                half3 seen = min(GlossyEnvironmentReflection(r, lerp(max(1.0h - smooth, 0.2h), 0.12h, chrome), 1.0h), half3(2.5h, 2.5h, 2.5h));
                half below = smoothstep(0.06h, -0.18h, r.y);
                seen *= lerp(half3(1.0h, 1.0h, 1.0h), lerp(half3(0.82h, 0.82h, 0.82h), half3(0.55h, 0.42h, 0.30h), below), chrome);
                color += seen * lerp(f0, max(smooth.xxx, f0), f5) * (saturate(bare * 3.0h) * open);
            }
        }
    }
    else
    {
        // Toy look: pickups and other small things.
        half f = 1.0h - saturate(dot(normal, viewDir));
        half f4 = f * f; f4 *= f4;
        half raw = dot(normal, sunDir);
        half nl = saturate(raw);
        half3 body = albedo * (1.0h - metal);
        half3 f0 = lerp(half3(0.04h, 0.04h, 0.04h), albedo, metal);
        half rough = 1.0h - smooth;
        rough = max(rough * rough, 0.04h) + (half)min(dist * 0.003, 0.12);
        half hard = 1.0h - saturate((0.35h - smooth) * 12.0h) * saturate(1.0h - metal * 20.0h);
        half3 shine = min(sun * f0 * (CRSunGlint(normal, sunDir, viewDir, rough, rough * rough, 1.8) * nl * lit * hard), half3(0.65h, 0.65h, 0.65h));
        color = body * (sun * (lerp(nl, saturate((raw + 0.14h) * 0.877h), (1.0h - metal) * 0.42h) * lit) + i.ambient.rgb * open) + shine;
        takes = body + albedo * (metal * 0.35h);
        UNITY_BRANCH
        if (smooth > 0.28h || metal > 0.05h)
        {
            half3 r = reflect(-viewDir, normal);
            half3 low = MidGrey(i.ambient.rgb) * 0.68h;
            half3 env = min(lerp(low, max(CRMidHaze(), half3(0.60h, 0.61h, 0.63h)), smoothstep(-0.65h, 0.65h, r.y)), half3(0.88h, 0.88h, 0.88h));
            color += min(lerp(f0, max(smooth.xxx, f0), f4) * env * (saturate(max(metal, smooth * smooth)) * open), half3(0.85h, 0.85h, 0.85h));
        }
        color += _RimColor.rgb * (sun * 0.55h + i.ambient.rgb * 0.45h) * (f4 * saturate(normal.y * 0.5h + 0.65h) * _RimStrength * open);
    }

    color += takes * CRMidLights(i.positionWS, normal, true) + albedo * (glow * _GlowStrength);
    return half4(MixFog(color, i.normalFog.w), 1.0h);
#endif
}

#endif
