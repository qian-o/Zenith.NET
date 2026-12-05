#pragma once

#include "DDGI.slang"
#include "RayTracing.slang"
#include "Water.slang"

float3 EvaluateClippedQuadIrradiance(SceneEnvironment env, float3 worldPos, float3 normal)
{
    if (worldPos.y >= CeilingLightCenter.y - 0.1)
    {
        return 0.0;
    }

    float3 polyIn[4];
    polyIn[0] = CeilingLightCenter + float3(-CeilingLightHalfSize.x, 0.0, -CeilingLightHalfSize.y) - worldPos;
    polyIn[1] = CeilingLightCenter + float3(-CeilingLightHalfSize.x, 0.0, CeilingLightHalfSize.y) - worldPos;
    polyIn[2] = CeilingLightCenter + float3(CeilingLightHalfSize.x, 0.0, CeilingLightHalfSize.y) - worldPos;
    polyIn[3] = CeilingLightCenter + float3(CeilingLightHalfSize.x, 0.0, -CeilingLightHalfSize.y) - worldPos;

    float3 polyOut[5];
    int outCount = 0;

    for (int i = 0; i < 4; i++)
    {
        float3 a = polyIn[i];
        float3 b = polyIn[(i + 1) & 3];
        float da = dot(a, normal);
        float db = dot(b, normal);

        if (da >= 0.0)
        {
            polyOut[outCount++] = a;
            if (db < 0.0)
            {
                polyOut[outCount++] = lerp(a, b, da / (da - db));
            }
        }
        else if (db >= 0.0)
        {
            polyOut[outCount++] = lerp(a, b, da / (da - db));
        }
    }

    if (outCount < 3)
    {
        return 0.0;
    }

    for (int i = 0; i < outCount; i++)
    {
        polyOut[i] = normalize(polyOut[i]);
    }

    float3 sum = 0.0;
    for (int i = 0; i < outCount; i++)
    {
        float3 a = polyOut[i];
        float3 b = polyOut[(i + 1 < outCount) ? (i + 1) : 0];
        float3 c = cross(a, b);
        float sinTheta = length(c);
        if (sinTheta > 1e-5)
        {
            float cosTheta = clamp(dot(a, b), -1.0, 1.0);
            sum += c * (atan2(sinTheta, cosTheta) / sinTheta);
        }
    }

    float formFactor = max(0.0, dot(sum, normal)) * (0.5 * InvPI);

    return env.CeilingLightRadiance * formFactor;
}

float3 EvaluatePedestalHalo(float2 deltaXZ, float maxDist, float innerRadius, float falloff, float strength,
                            float yFade)
{
    float d = length(deltaXZ);
    if (d >= maxDist)
    {
        return 0.0;
    }

    return float3(1.00, 0.76, 0.44) * (exp(-max(d - innerRadius, 0.0) * falloff) * yFade * strength);
}

float3 EvaluateNightAccentIrradiance(SceneEnvironment env, float3 worldPos, float3 normal)
{
    if (env.NightLightIntensity <= 0.001)
    {
        return 0.0;
    }

    float3 accent = 0.0;
    float ax = abs(worldPos.x);

    if (worldPos.y > -28.0 && worldPos.y < -12.0)
    {
        float2 minXZ;
        float2 maxXZ;
        GetPoolBasinBounds(worldPos.xz, minXZ, maxXZ);

        float2 rimCenter = 0.5 * (minXZ + maxXZ);
        float2 rimHalf = 0.5 * (maxXZ - minXZ);
        float2 rimDelta = abs(worldPos.xz - rimCenter) - rimHalf;
        float rimDist = length(max(rimDelta, 0.0)) + abs(min(max(rimDelta.x, rimDelta.y), 0.0));
        if (rimDist < 14.0)
        {
            float rimGlow = exp(-rimDist * 0.14) * (1.0 - smoothstep(9.0, 14.0, rimDist));
            accent += (float3(0.45, 0.86, 0.82) * 0.26 + float3(1.00, 0.82, 0.56) * 0.16) * rimGlow;
        }
    }

    if (ax <= 264.5 && worldPos.z > -206.0 && worldPos.z < -16.0 && worldPos.y > -28.0 && worldPos.y < 6.0)
    {
        for (int i = 0; i < 3; i++)
        {
            float yTop = -20.25 + float(i) * 6.75;
            float zFront = -178.0 + float(i) * 52.0;
            float stripY = yTop - 1.95;
            float stripZ = zFront - 0.35;
            float dy = worldPos.y - stripY;
            float dz = worldPos.z - stripZ;
            float d = sqrt(dy * dy + dz * dz);
            if (d < 22.0)
            {
                float3 dirToStrip = float3(0.0, stripY - worldPos.y, stripZ - worldPos.z) / max(d, 0.5);
                float nDot = saturate(dot(normal, dirToStrip) * 0.6 + 0.4);
                accent += float3(1.00, 0.72, 0.36) * (exp(-d * 0.20) * 0.75 * nDot);
            }
        }
    }

    if (worldPos.y > -28.0 && worldPos.y < 36.0)
    {
        float yFade = saturate(1.0 - abs(worldPos.y + 24.0) / 56.0);
        accent += EvaluatePedestalHalo(worldPos.xz - float2(0.0, 815.0), 130.0, 36.0, 0.032, 0.34, yFade);
        accent += EvaluatePedestalHalo(float2(ax, worldPos.z) - float2(965.0, 845.0), 130.0, 34.0, 0.032, 0.34, yFade);
        accent += EvaluatePedestalHalo(float2(ax, worldPos.z) - float2(965.0, -950.0), 120.0, 34.0, 0.035, 0.30, yFade);
    }

    if (abs(worldPos.x + 548.0) < 90.0 && worldPos.z > -60.0 && worldPos.z < 220.0 && worldPos.y > -16.0 &&
        worldPos.y < 140.0)
    {
        float clampedZ = clamp(worldPos.z, -24.0, 184.0);
        float3 toBar = float3(-548.0, 269.0, clampedZ) - worldPos;
        float d2 = dot(toBar, toBar);
        float d = sqrt(max(d2, 1.0));
        float3 L = toBar / d;
        float nDot = saturate(dot(normal, L) * 0.75 + 0.25);
        accent += float3(1.00, 0.82, 0.56) * (nDot * 14000.0 / (d2 + 24000.0));
    }

    if (ax > 330.0 && ax < 668.0 && worldPos.y > 558.0 && worldPos.y < 590.0 && worldPos.z > -30.0 &&
        worldPos.z < 600.0)
    {
        float dOuter = abs(ax - 663.2);
        float dInner = abs(ax - 334.8);
        float coveFalloff = exp(-dOuter * 0.038) + exp(-dInner * 0.038);
        float rafterFace = saturate(abs(normal.z) * 0.72 + max(-normal.y, 0.0) * 0.45 + 0.15);
        accent += float3(1.00, 0.70, 0.34) * (coveFalloff * rafterFace * 1.45);
    }

    if (ax < 448.0 && worldPos.y > 556.0 && worldPos.y < 590.0 && worldPos.z > -1240.0 && worldPos.z < -1140.0)
    {
        float dPorticoCove = abs(worldPos.z + 1148.6);
        float soffitFace = saturate(max(-normal.y, 0.0) * 0.60 + abs(normal.z) * 0.40 + 0.15);
        accent += float3(1.00, 0.70, 0.34) * (exp(-dPorticoCove * 0.045) * soffitFace * 1.25);
    }

    return accent * env.NightLightIntensity;
}

float ComputeSanctuaryWallLightVisibility(float3 worldPos, float3 lightPos)
{
    float vis = 1.0;

    [unroll]
    for (int side = -1; side <= 1; side += 2)
    {
        float wallX = float(side) * 308.0;
        if ((worldPos.x - wallX) * (lightPos.x - wallX) < 0.0)
        {
            float t = (wallX - worldPos.x) / (lightPos.x - worldPos.x);
            float yCross = lerp(worldPos.y, lightPos.y, t);
            float zCross = lerp(worldPos.z, lightPos.z, t);
            float yCov = smoothstep(-8.0, 8.0, yCross) * (1.0 - smoothstep(552.0, 568.0, yCross));
            float zCov = smoothstep(-4.0, 12.0, zCross) * (1.0 - smoothstep(580.0, 596.0, zCross));
            vis *= 1.0 - yCov * zCov;
        }
    }

    if ((worldPos.z - 574.0) * (lightPos.z - 574.0) < 0.0)
    {
        float t = (574.0 - worldPos.z) / (lightPos.z - worldPos.z);
        float xCross = abs(lerp(worldPos.x, lightPos.x, t));
        float yCross = lerp(worldPos.y, lightPos.y, t);
        float wallXCov = 1.0 - smoothstep(316.0, 332.0, xCross);
        float wallYCov = smoothstep(-8.0, 8.0, yCross) * (1.0 - smoothstep(552.0, 568.0, yCross));
        float winXCov = 1.0 - smoothstep(120.0, 128.0, xCross);
        float winYCov = smoothstep(66.0, 74.0, yCross) * (1.0 - smoothstep(446.0, 454.0, yCross));
        float occ = saturate(wallXCov * wallYCov * (1.0 - 0.67 * winXCov * winYCov));
        vis *= 1.0 - occ;
    }

    return vis;
}

float ComputeNightLightAttenuation(uint lightIdx, float3 worldPos, out float3 L, out float dist)
{
    float4 posRange = NightLightPosAndRange[lightIdx];
    float4 shape = NightLightShapeAndTrim[lightIdx];
    float3 toLight = posRange.xyz - worldPos;
    float distSq = dot(toLight, toLight);
    float rangeSq = posRange.w * posRange.w;
    if (distSq >= rangeSq || distSq < shape.w)
    {
        L = 0.0;
        dist = 0.0;

        return 0.0;
    }

    float invDist = rsqrt(distSq);
    dist = distSq * invDist;
    L = toLight * invDist;

    float beamWeight = 1.0;
    if (shape.x > 0.5)
    {
        if (L.y <= 0.14)
        {
            return 0.0;
        }

        beamWeight = pow(saturate((L.y - 0.14) / 0.86), 1.65);
    }
    else
    {
        beamWeight = smoothstep(-0.99, -0.88, -L.y);
        if (beamWeight <= 1e-4)
        {
            return 0.0;
        }
    }

    float wallVis = ComputeSanctuaryWallLightVisibility(worldPos, posRange.xyz);
    if (wallVis <= 1e-4)
    {
        return 0.0;
    }

    float r2 = distSq / rangeSq;
    float window = saturate(1.0 - r2 * r2);
    float coreFade = saturate((dist - 6.0) / 8.0);

    return (window * window) * coreFade * beamWeight * wallVis / (distSq + shape.y);
}

float3 EvaluateNightLightsSecondary(SceneEnvironment env, float3 worldPos, float3 shadingNormal, float3 diffuseAlbedo)
{
    if (env.NightLightIntensity <= 0.001)
    {
        return 0.0;
    }

    float interiorDepth =
        min(min(289.0 - abs(worldPos.x), worldPos.z - 2.0), min(558.0 - worldPos.z, 556.0 - worldPos.y));
    float exteriorFactor = worldPos.y >= -1.0 ? lerp(0.45, 1.0, 1.0 - smoothstep(0.0, 160.0, interiorDepth)) : 1.0;

    float3 lightSum = 0.0;
    for (uint i = 0u; i < NightLightCount; i++)
    {
        float3 L;
        float dist;
        float atten = ComputeNightLightAttenuation(i, worldPos, L, dist);
        if (atten > 0.0)
        {
            float NdotL = saturate(dot(shadingNormal, L));
            lightSum += NightLightFluxAndRadius[i].xyz * (atten * NdotL);
        }
    }

    float3 nightIrr = lightSum * (exteriorFactor * env.NightLightIntensity * InvPI);
    float3 accentIrr = EvaluateNightAccentIrradiance(env, worldPos, shadingNormal) * InvPI;

    return diffuseAlbedo * (nightIrr + accentIrr);
}

float ComputeReflectionRayWeight(float traceRoughness, float maxSpecAlbedo)
{
    float roughWeight = 1.0 - smoothstep(0.26, MaxReflectionRoughness, traceRoughness);
    float energyFloor = lerp(0.002, 0.032, smoothstep(0.08, 0.22, traceRoughness));
    float energyWeight = smoothstep(energyFloor, energyFloor * 2.2, maxSpecAlbedo);

    return roughWeight * energyWeight;
}

float DistributionGGX(float NdotH, float roughness)
{
    float a = roughness * roughness;
    float a2 = a * a;
    float denom = NdotH * NdotH * (a2 - 1.0) + 1.0;

    return a2 / max(PI * denom * denom, 1e-6);
}

float3 FresnelSchlick(float cosTheta, float3 F0)
{
    return F0 + (1.0 - F0) * Pow5(saturate(1.0 - cosTheta));
}

float DielectricFresnelSchlick(float cosTheta, float ior)
{
    float r0 = (1.0 - ior) / (1.0 + ior);
    r0 = r0 * r0;

    return r0 + (1.0 - r0) * Pow5(saturate(1.0 - cosTheta));
}

float3 ComputeDielectricF0(float ior)
{
    float safeIor = max(ior, 1.0);
    float r0 = (1.0 - safeIor) / (1.0 + safeIor);

    return float3(r0 * r0);
}

float3 ComputeMaterialF0(SceneMaterial material, float3 albedo)
{
    float3 rawF0 = ComputeDielectricF0(material.Ior);
    float clearcoat = saturate(material.Clearcoat);
    if (clearcoat > 0.0)
    {
        float3 sqrtF0 = sqrt(rawF0);
        float3 numer = 1.0 - 5.0 * sqrtF0;
        float3 denom = max(5.0 - sqrtF0, 1e-4);
        float3 coatedF0 = (numer / denom) * (numer / denom);
        rawF0 = lerp(rawF0, coatedF0, clearcoat);
    }

    return lerp(rawF0, albedo, saturate(material.Metallic));
}

float3 EvaluateEnvBrdf(float3 F0, float roughness, float metallic, float NdotV)
{
    float alpha = roughness * roughness;
    float NoV = saturate(abs(NdotV));
    float4 X = float4(1.0, NoV, NoV * NoV, NoV * NoV * NoV);
    float4 Y = float4(1.0, alpha, alpha * alpha, alpha * alpha * alpha);
    float2x2 M1 = float2x2(0.99044, -1.28514, 1.29678, -0.755907);
    float3x3 M2 = float3x3(1.0, 2.92338, 59.4188, 20.3225, -27.0302, 222.592, 121.563, 626.13, 316.627);
    float2x2 M3 = float2x2(0.0365463, 3.32707, 9.0632, -9.04756);
    float3x3 M4 = float3x3(1.0, 3.59685, -1.36772, 9.04401, -16.3174, 9.22949, 5.56589, 19.7886, -20.2123);
    float rawBias = max(0.0, dot(mul(M1, X.xy), Y.xy) / max(dot(mul(M2, X.xyw), Y.xyw), 1e-4));
    float scale = max(0.0, dot(mul(M3, X.xy), Y.xy) / max(dot(mul(M4, X.xzw), Y.xyw), 1e-4));
    float bias = rawBias * saturate(F0.g * 50.0);
    float3 envSpec = F0 * scale + bias;
    if (metallic <= 0.0)
    {
        return envSpec;
    }

    float whiteEss = max(scale + rawBias, 0.1);

    return envSpec * (1.0 + F0 * (1.0 / whiteEss - 1.0) * metallic);
}

float ComputeSpecularOcclusion(float NdotV, float ao, float roughness)
{
    return saturate(pow(max(NdotV + ao, 1e-4), exp2(-16.0 * roughness - 1.0)) - 1.0 + ao);
}

float3 EvaluateMultiBounceAO(float ao, float3 albedo)
{
    float3 a = 2.0404 * albedo - 0.3324;
    float3 b = -4.7951 * albedo + 0.6417;
    float3 c = 2.7552 * albedo + 0.6903;

    return max(float3(ao), ((ao * a + b) * ao + c) * ao);
}

float ComputeMicroShadow(float ao, float NdotL)
{
    float aperture = 2.0 * ao * ao;

    return saturate(abs(NdotL) + aperture - 1.0);
}

float ComputeDominantReflectionRoughness(SceneMaterial material, float effectiveRoughness, out float clearcoatRoughness,
                                         out bool usesClearcoatLobe)
{
    float clearcoat = saturate(material.Clearcoat);
    clearcoatRoughness = clamp(material.ClearcoatRoughness, MinimumRoughness, 1.0);
    usesClearcoatLobe = clearcoat >= 0.20 && saturate(material.Metallic) < 0.5;

    return usesClearcoatLobe ? clearcoatRoughness : effectiveRoughness;
}

float ComputeDominantReflectionRoughness(SceneMaterial material, float effectiveRoughness)
{
    float clearcoatRoughness;
    bool usesClearcoatLobe;

    return ComputeDominantReflectionRoughness(material, effectiveRoughness, clearcoatRoughness, usesClearcoatLobe);
}

void EvaluateSurfaceSpecularFactors(SceneMaterial material, float3 albedo, float effectiveRoughness, float NdotV,
                                    out float3 F0, out float3 envBaseSpec, out float envCoatSpec,
                                    out float clearcoatRoughness, out bool usesClearcoatLobe, out float traceRoughness,
                                    out float maxSpecAlbedo, out float rayWeight)
{
    float metallic = saturate(material.Metallic);
    float clearcoat = saturate(material.Clearcoat);
    traceRoughness =
        ComputeDominantReflectionRoughness(material, effectiveRoughness, clearcoatRoughness, usesClearcoatLobe);
    F0 = ComputeMaterialF0(material, albedo);
    envBaseSpec = EvaluateEnvBrdf(F0, effectiveRoughness, metallic, NdotV);
    envCoatSpec = clearcoat > 0.0 ? EvaluateEnvBrdf(float3(0.04), clearcoatRoughness, 0.0, NdotV).r * clearcoat : 0.0;
    float3 totalSpecAlbedo = envBaseSpec * (1.0 - envCoatSpec) + envCoatSpec;
    maxSpecAlbedo = max(totalSpecAlbedo.r, max(totalSpecAlbedo.g, totalSpecAlbedo.b));
    rayWeight = ComputeReflectionRayWeight(traceRoughness, maxSpecAlbedo);
}

float3 GetSpecularDominantDirection(float3 normal, float3 reflDir, float roughness)
{
    float smoothness = saturate(1.0 - roughness);
    float factor = smoothness * (sqrt(smoothness) + roughness);

    return normalize(lerp(normal, reflDir, factor));
}

float3 EvaluateDielectricSpecular(float3 L, float3 normal, float3 viewDir, float roughness, float3 F0)
{
    float NdotL = saturate(dot(normal, L));
    if (NdotL <= 0.0)
    {
        return 0.0;
    }

    float NdotV = max(dot(normal, viewDir), 1e-3);
    float3 H = normalize(viewDir + L);
    float NdotH = max(dot(normal, H), 0.0);
    float HdotV = max(dot(H, viewDir), 1e-4);

    float D = DistributionGGX(NdotH, roughness);
    float Vis = VisibilitySmithGGX(NdotV, NdotL, roughness);
    float3 F = FresnelSchlick(HdotV, F0);

    return (D * Vis * F) * NdotL;
}

float EvaluateOrenNayar(float NdotL, float NdotV, float LdotV, float roughness)
{
    float sigma2 = roughness * roughness;
    float s = LdotV - NdotL * NdotV;
    float t = s > 0.0 ? max(NdotL, NdotV) : 1.0;
    float A = 1.0 - 0.5 * (sigma2 / (sigma2 + 0.33)) + 0.17 * (sigma2 / (sigma2 + 0.13));
    float B = 0.45 * (sigma2 / (sigma2 + 0.09));

    return max(0.0, A + B * s / max(t, 1e-4));
}

float3 EvaluateDirectLightBrdf(float3 L, float NdotL, float NdotV, float3 normal, float3 viewDir, float3 F0,
                               float3 albedo, float diffuseRoughness, float specRoughness, float metallic,
                               float clearcoat, float clearcoatRoughness, float specularScale = 1.0)
{
    float3 H = normalize(viewDir + L);
    float NdotH = max(dot(normal, H), 0.0);
    float HdotV = max(dot(H, viewDir), 1e-4);

    float D = DistributionGGX(NdotH, specRoughness);
    float Vis = VisibilitySmithGGX(NdotV, NdotL, specRoughness);
    float3 F = FresnelSchlick(HdotV, F0);
    float ess = 1.0 - specRoughness * specRoughness * (0.42 * (1.0 - NdotV * 0.55));
    float3 msScale = 1.0 + F0 * ((1.0 - ess) / max(ess, 0.25)) * lerp(0.35, 1.0, metallic);
    float3 specular = (D * Vis * F) * msScale;
    float orenNayar = EvaluateOrenNayar(NdotL, NdotV, dot(L, viewDir), diffuseRoughness);
    float3 diffFresnel = (1.0 - FresnelSchlick(NdotL, F0) * 0.85) * (1.0 - FresnelSchlick(NdotV, F0) * 0.85);
    float3 diffuse = diffFresnel * (1.0 - metallic) * albedo * (InvPI * orenNayar);

    float3 coatSpec = 0.0;
    float Fc = 0.0;
    if (clearcoat > 0.0)
    {
        float Dc = DistributionGGX(NdotH, clearcoatRoughness);
        float Visc = VisibilitySmithGGX(NdotV, NdotL, clearcoatRoughness);
        Fc = (0.04 + 0.96 * Pow5(saturate(1.0 - HdotV))) * clearcoat;
        coatSpec = float3(Dc * Visc * Fc);
    }

    return (diffuse + specular * specularScale) * (1.0 - Fc) + coatSpec * specularScale;
}

float3 EvaluateDirectSunPBR(SceneEnvironment env, float3 albedo, float3 F0, float roughness, float metallic,
                            float clearcoat, float clearcoatRoughness, float3 normal, float3 viewDir,
                            float specularScale)
{
    float NdotL = saturate(dot(normal, env.KeyLightDirection));
    if (NdotL <= 0.0)
    {
        return 0.0;
    }

    float NdotV = max(dot(normal, viewDir), 1e-3);
    float3 brdf = EvaluateDirectLightBrdf(env.KeyLightDirection, NdotL, NdotV, normal, viewDir, F0, albedo, roughness,
                                          roughness, metallic, clearcoat, clearcoatRoughness, specularScale);

    return brdf * NdotL * env.KeyLightIrradiance;
}

float SoftClampSymmetric(float x, float halfExtent, float softness)
{
    float s2 = softness * softness;
    float dPos = x + halfExtent;
    float dNeg = x - halfExtent;

    return 0.5 * (sqrt(dPos * dPos + s2) - sqrt(dNeg * dNeg + s2));
}

float3 EvaluateAreaLightSpecular(SceneEnvironment env, float3 worldPos, float3 normal, float3 viewDir, float roughness,
                                 float3 F0)
{
    float deltaY = CeilingLightCenter.y - worldPos.y;
    if (deltaY <= 0.05)
    {
        return 0.0;
    }

    float3 R = reflect(-viewDir, normal);
    float3 toCenter = CeilingLightCenter - worldPos;
    float centerDist = length(toCenter);
    float maxRayDist = centerDist + 125.0;

    float dotCR = dot(toCenter, R);
    float tClosest = 0.5 * (dotCR + sqrt(dotCR * dotCR + 900.0));

    float rMin = saturate(deltaY / maxRayDist);
    float rMax = min(rMin + 0.35, 0.98);
    float planeWeight = smoothstep(rMin, max(rMax, rMin + 0.05), R.y);
    float tPlane = deltaY / max(R.y, max(rMin, 1e-3));
    float t = lerp(tClosest, tPlane, planeWeight);

    float3 rawHit = worldPos + R * t;
    float edgeSoftness = roughness * roughness * 24.0 + 0.25;
    float3 hitPoint;
    hitPoint.x = CeilingLightCenter.x +
                 SoftClampSymmetric(rawHit.x - CeilingLightCenter.x, CeilingLightHalfSize.x, edgeSoftness);
    hitPoint.z = CeilingLightCenter.z +
                 SoftClampSymmetric(rawHit.z - CeilingLightCenter.z, CeilingLightHalfSize.y, edgeSoftness);
    hitPoint.y = CeilingLightCenter.y;

    float3 toLight = hitPoint - worldPos;
    float distSq = max(dot(toLight, toLight), 1.0);
    float dist = sqrt(distSq);
    float3 L = toLight / dist;

    float NdotL = saturate(dot(normal, L));
    if (NdotL <= 0.0 || L.y <= 0.0)
    {
        return 0.0;
    }

    float NdotV = max(dot(normal, viewDir), 1e-3);
    float3 H = normalize(viewDir + L);
    float NdotH = max(dot(normal, H), 0.0);
    float HdotV = max(dot(H, viewDir), 1e-4);

    float lightSinTheta = saturate(99.1 / dist);
    float effectiveRoughness = clamp(sqrt(roughness * roughness + 0.5 * lightSinTheta), MinimumRoughness, 1.0);
    float D = DistributionGGX(NdotH, effectiveRoughness);
    float Vis = VisibilitySmithGGX(NdotV, NdotL, effectiveRoughness);
    float3 F = FresnelSchlick(HdotV, F0);
    float heightFade = saturate((deltaY - 0.05) * 0.25);
    float solidAngle = min(CeilingLightArea * L.y / distSq, TwoPI) * heightFade;
    float specWeight = min(D * Vis * NdotL * solidAngle, 1.0);

    return specWeight * F * env.CeilingLightRadiance;
}

float3 EvaluateNightLightsPBR(SceneEnvironment env, float3 worldPos, float3 shadingNormal, float3 viewDir,
                              float3 albedo, float3 F0, float roughness, float metallic, float clearcoat,
                              float clearcoatRoughness, float nightVis, float ao = 1.0)
{
    if (env.NightLightIntensity <= 0.001)
    {
        return 0.0;
    }

    float3 accumLight = 0.0;
    if (nightVis > 0.001)
    {
        float NdotV = max(dot(shadingNormal, viewDir), 1e-3);
        float3 lightSum = 0.0;

        for (uint i = 0u; i < NightLightCount; i++)
        {
            float3 L;
            float dist;
            float atten = ComputeNightLightAttenuation(i, worldPos, L, dist);
            if (atten <= 0.0)
            {
                continue;
            }

            float NdotL = saturate(dot(shadingNormal, L));
            if (NdotL <= 0.0)
            {
                continue;
            }

            float4 fluxRadius = NightLightFluxAndRadius[i];
            float lightSinTheta = saturate(fluxRadius.w / max(dist, 1.0));
            float effRough = clamp(sqrt(roughness * roughness + 0.5 * lightSinTheta), MinimumRoughness, 1.0);
            float effCoatRough =
                clamp(sqrt(clearcoatRoughness * clearcoatRoughness + 0.5 * lightSinTheta), MinimumRoughness, 1.0);
            float3 brdf = EvaluateDirectLightBrdf(L, NdotL, NdotV, shadingNormal, viewDir, F0, albedo, roughness,
                                                  effRough, metallic, clearcoat, effCoatRough);
            float microShadow = ComputeMicroShadow(ao, NdotL);
            lightSum += brdf * (NdotL * atten * microShadow) * fluxRadius.xyz;
        }

        accumLight = lightSum * (nightVis * env.NightLightIntensity);
    }

    float3 accent = EvaluateNightAccentIrradiance(env, worldPos, shadingNormal);
    if (dot(accent, accent) > 1e-6)
    {
        accumLight += accent * (albedo * (1.0 - metallic) * InvPI);
    }

    return accumLight;
}

float3 ApplyAerialPerspective(float3 color, float distanceValue, SceneEnvironment env)
{
    float haze = saturate((distanceValue - 1650.0) / 4800.0);
    if (haze <= 0.0)
    {
        return color;
    }

    float fogAmount = (1.0 - exp(-haze * 0.36)) * (env.IsLunarDisk ? 0.24 : 0.18);
    float3 hazeColor = lerp(env.SkyHorizonColor, env.SkyZenithColor, 0.20) * (env.IsLunarDisk ? 0.80 : 0.85);

    return lerp(color, hazeColor, fogAmount);
}

float3 BlendExteriorSkyFallback(float3 worldPos, float3 reflDir, float3 ddgiIrr, float skyScale, SceneEnvironment env,
                                Texture2D<float4> skyLut, SamplerState skySampler, float roughness)
{
    if (reflDir.y <= 0.03 || IsInsideSanctuaryShell(worldPos))
    {
        return ddgiIrr;
    }

    float skyRefLuma = max(Luminance(lerp(env.SkyHorizonColor, env.SkyZenithColor, 0.5)), 1e-4);
    float skyOpen = saturate(Luminance(ddgiIrr) / (skyRefLuma * 0.30));

    return max(ddgiIrr, SampleSkyEnvironment(skyLut, skySampler, reflDir, roughness) * (skyOpen * skyScale));
}

float3 ClosestPointOnSegmentToRay(float3 origin, float3 dir, float3 segA, float3 segB)
{
    float3 v = segB - segA;
    float3 w0 = origin - segA;
    float b = dot(dir, v);
    float c = dot(v, v);
    float d = dot(dir, w0);
    float e = dot(v, w0);
    float denom = c - b * b;
    float s = denom > 1e-5 ? saturate((b * d - e) / denom) : 0.5;

    return segA + v * s;
}

float EvaluateCapsuleSunTransmittance(float3 lightDir, float3 worldPos, float3 segA, float3 segB, float radius)
{
    float3 lensCenter = ClosestPointOnSegmentToRay(worldPos, lightDir, segA, segB);
    float3 toLens = lensCenter - worldPos;
    float lensProj = dot(toLens, lightDir);
    if (lensProj > 2.0)
    {
        float perpSq = max(dot(toLens, toLens) - lensProj * lensProj, 0.0);
        float r2 = perpSq / (radius * radius);
        if (r2 < 1.0)
        {
            return lerp(0.22, 1.0, smoothstep(0.06, 0.92, r2));
        }
    }

    return 1.0;
}

void GetAstrolabeCrystalCapsules(float elapsedSeconds, out float3 eastA, out float3 eastB, out float3 westA,
                                 out float3 westB)
{
    float eastY = 114.0 + 3.0 * sin(elapsedSeconds * 1.04 + 0.65);
    float westY = 114.0 + 3.0 * sin(elapsedSeconds * 1.04 + 2.25);
    eastA = float3(965.0, eastY - 1.0, -116.0);
    eastB = float3(965.0, eastY + 1.0, -116.0);
    westA = float3(-965.0, westY - 1.0, -116.0);
    westB = float3(-965.0, westY + 1.0, -116.0);
}

float ComputeRefractiveSunTransmittance(float3 lightDir, float3 worldPos, float elapsedSeconds)
{
    float3 eastCrystalA;
    float3 eastCrystalB;
    float3 westCrystalA;
    float3 westCrystalB;
    GetAstrolabeCrystalCapsules(elapsedSeconds, eastCrystalA, eastCrystalB, westCrystalA, westCrystalB);

    float transmittance = 1.0;
    transmittance = min(transmittance, EvaluateCapsuleSunTransmittance(lightDir, worldPos, GlassSphereCenter,
                                                                       GlassSphereCenter, GlassSphereRadius));
    transmittance = min(transmittance, EvaluateCapsuleSunTransmittance(lightDir, worldPos, EmeraldUrnCapsuleA,
                                                                       EmeraldUrnCapsuleB, EmeraldUrnCapsuleRadius));
    transmittance = min(transmittance, EvaluateCapsuleSunTransmittance(lightDir, worldPos, eastCrystalA, eastCrystalB,
                                                                       AstrolabeCrystalRadius));
    transmittance = min(transmittance, EvaluateCapsuleSunTransmittance(lightDir, worldPos, westCrystalA, westCrystalB,
                                                                       AstrolabeCrystalRadius));
    transmittance = min(transmittance, EvaluateCapsuleSunTransmittance(lightDir, worldPos, EastPrismCapsuleA,
                                                                       EastPrismCapsuleB, ForecourtPrismRadius));
    transmittance = min(transmittance, EvaluateCapsuleSunTransmittance(lightDir, worldPos, WestPrismCapsuleA,
                                                                       WestPrismCapsuleB, ForecourtPrismRadius));

    return transmittance;
}

float3 EvaluateSphereLensCaustic(float3 lightDir, float3 worldPos, float3 normal, float3 lensCenter, float lensRadius,
                                 float3 causticTint, float3 lightIrradiance, float focusGain, float shadowDepth,
                                 float minProj, float fadeInEnd, float maxProjStart, float maxProjEnd)
{
    float NdotL = saturate(dot(normal, lightDir));
    if (NdotL <= 0.0)
    {
        return 0.0;
    }

    float3 toLens = lensCenter - worldPos;
    float proj = dot(toLens, lightDir);
    if (proj <= minProj || proj >= maxProjEnd)
    {
        return 0.0;
    }

    float axialWeight = smoothstep(minProj, fadeInEnd, proj) * (1.0 - smoothstep(maxProjStart, maxProjEnd, proj));
    float perpSq = max(dot(toLens, toLens) - proj * proj, 0.0);
    float r2 = perpSq / (lensRadius * lensRadius);
    if (r2 >= 1.35)
    {
        return 0.0;
    }

    float radialFade = 1.0 - smoothstep(0.88, 1.35, r2);
    float3 focus = focusGain * exp(-r2 * float3(9.4, 10.5, 11.8));
    float discShadow = shadowDepth * smoothstep(0.08, 0.24, r2) * radialFade;
    float3 absorptionTint = 1.0 - causticTint * 0.35;

    return (causticTint * focus - absorptionTint * discShadow) * (axialWeight * NdotL) * lightIrradiance;
}

float3 EvaluateCrystalPedestalCaustic(float2 worldXZ, float2 centerXZ, float innerR, float outerR, float twist,
                                      uint symmetry, float3 tint, float gain)
{
    float2 delta = worldXZ - centerXZ;
    float distSq = dot(delta, delta);
    if (distSq <= innerR * innerR || distSq >= outerR * outerR)
    {
        return 0.0;
    }

    float dist = sqrt(distSq);
    float t = saturate((dist - innerR) / max(outerR - innerR, 1.0));
    float radialEnv = smoothstep(0.0, 0.16, t) * pow(1.0 - t, 1.85);
    float phi = atan2(delta.y, delta.x);
    float petals;
    if (symmetry == 6u)
    {
        float p5 = 0.5 + 0.5 * cos(5.0 * phi - twist * 0.6);
        petals = 0.60 * pow(0.5 + 0.5 * cos(6.0 * phi + twist), 2.6) + 0.40 * (p5 * p5 * p5);
    }
    else
    {
        float p = 0.5 + 0.5 * cos(float(symmetry) * phi + twist);
        petals = p * p * p;
    }

    float ringDelta = (t - 0.24) * (1.0 / 0.14);
    float ring = exp(-ringDelta * ringDelta);

    return tint * (radialEnv * (0.28 + 0.72 * petals + 0.45 * ring) * gain);
}

float3 EvaluateCrystalNightCaustics(SceneEnvironment env, float3 worldPos, float3 normal, float nightVis)
{
    if (env.NightLightIntensity <= 0.001 || nightVis <= 0.001 || normal.y <= 0.35)
    {
        return 0.0;
    }

    float3 result = 0.0;
    if (abs(worldPos.y + 22.0) < 12.0)
    {
        if (worldPos.x > 390.0 && worldPos.x < 700.0 && abs(worldPos.z + 364.0) < 150.0)
        {
            result += EvaluateCrystalPedestalCaustic(worldPos.xz, float2(548.0, -364.0), 22.0, 136.0, 0.32 * 6.0, 6u,
                                                     float3(0.24, 1.00, 0.60), 0.72);
        }
        else if (worldPos.x < -390.0 && worldPos.x > -700.0 && abs(worldPos.z + 364.0) < 150.0)
        {
            result += EvaluateCrystalPedestalCaustic(worldPos.xz, float2(-548.0, -364.0), 22.0, 136.0, -0.32 * 6.0, 6u,
                                                     float3(1.00, 0.76, 0.42), 0.72);
        }
        else if (abs(worldPos.x) > 820.0 && abs(worldPos.z + 116.0) < 140.0)
        {
            float sign = worldPos.x >= 0.0 ? 1.0 : -1.0;
            float phase = worldPos.x >= 0.0 ? 0.65 : 2.25;
            float twist = (-sign * env.ElapsedSeconds * 0.74 + phase) * 8.0;
            float3 tint = worldPos.x >= 0.0 ? float3(1.00, 0.76, 0.42) : float3(0.24, 1.00, 0.60);
            result += EvaluateCrystalPedestalCaustic(worldPos.xz, float2(sign * 965.0, -116.0), 20.0, 122.0, twist, 8u,
                                                     tint, 0.64);
        }
    }
    else if (abs(worldPos.y + 15.0) < 8.0 && worldPos.x < -410.0 && worldPos.x > -690.0 &&
             abs(worldPos.z - 425.0) < 130.0)
    {
        result += EvaluateCrystalPedestalCaustic(worldPos.xz, float2(-548.0, 425.0), 28.0, 118.0, 0.0, 6u,
                                                 float3(0.24, 1.00, 0.60), 0.55);
    }
    else if (abs(worldPos.y - 136.0) < 4.0 && abs(worldPos.x + 168.0) < 54.0 && abs(worldPos.z - 195.0) < 54.0)
    {
        result += EvaluateCrystalPedestalCaustic(worldPos.xz, float2(-168.0, 195.0), 33.0, 54.0,
                                                 (0.28 + PI * 0.25) * 4.0, 4u, float3(1.00, 0.78, 0.44), 0.48);
    }

    return result * (env.NightLightIntensity * nightVis * saturate(normal.y));
}

float3 EvaluateGlassCaustics(SceneEnvironment env, float3 worldPos, float3 normal, float sunVis, float areaVis,
                             float nightVis, float3 diffuseReflectance)
{
    float3 causticIrradiance = 0.0;

    if (areaVis > 0.001 && worldPos.y < GlassSphereCenter.y)
    {
        float3 toLight = CeilingLightCenter - worldPos;
        float distSq = max(dot(toLight, toLight), 1.0);
        float dist = sqrt(distSq);
        float3 L = toLight / dist;
        float3 ceilIrr = env.CeilingLightRadiance * (CeilingLightArea * saturate(L.y) / max(PI * distSq, 1.0));
        causticIrradiance +=
            EvaluateSphereLensCaustic(L, worldPos, normal, GlassSphereCenter, GlassSphereRadius,
                                      float3(1.00, 0.97, 0.92), ceilIrr * areaVis, 3.20, 0.56, 6.0, 22.0, 72.0, 175.0);
    }

    if (sunVis > 0.001)
    {
        float3 keyDir = env.KeyLightDirection;
        float3 sunIrr = env.KeyLightIrradiance * (sunVis * InvPI);
        float3 eastCrystalA;
        float3 eastCrystalB;
        float3 westCrystalA;
        float3 westCrystalB;
        GetAstrolabeCrystalCapsules(env.ElapsedSeconds, eastCrystalA, eastCrystalB, westCrystalA, westCrystalB);

        float3 urnLens = ClosestPointOnSegmentToRay(worldPos, keyDir, EmeraldUrnCapsuleA, EmeraldUrnCapsuleB);
        float3 eastCrystalLens = ClosestPointOnSegmentToRay(worldPos, keyDir, eastCrystalA, eastCrystalB);
        float3 westCrystalLens = ClosestPointOnSegmentToRay(worldPos, keyDir, westCrystalA, westCrystalB);
        float3 eastPrismLens = ClosestPointOnSegmentToRay(worldPos, keyDir, EastPrismCapsuleA, EastPrismCapsuleB);
        float3 westPrismLens = ClosestPointOnSegmentToRay(worldPos, keyDir, WestPrismCapsuleA, WestPrismCapsuleB);

        causticIrradiance +=
            EvaluateSphereLensCaustic(keyDir, worldPos, normal, GlassSphereCenter, GlassSphereRadius,
                                      float3(0.98, 0.99, 1.02), sunIrr, 2.50, 0.54, 8.0, 24.0, 140.0, 360.0);
        causticIrradiance +=
            EvaluateSphereLensCaustic(keyDir, worldPos, normal, urnLens, EmeraldUrnCapsuleRadius,
                                      float3(0.36, 0.94, 0.64), sunIrr, 2.30, 0.58, 6.0, 22.0, 180.0, 380.0);
        causticIrradiance +=
            EvaluateSphereLensCaustic(keyDir, worldPos, normal, eastCrystalLens, AstrolabeCrystalRadius,
                                      float3(0.98, 0.99, 1.02), sunIrr, 2.15, 0.48, 6.0, 20.0, 120.0, 260.0);
        causticIrradiance +=
            EvaluateSphereLensCaustic(keyDir, worldPos, normal, westCrystalLens, AstrolabeCrystalRadius,
                                      float3(0.36, 0.94, 0.64), sunIrr, 2.15, 0.48, 6.0, 20.0, 120.0, 260.0);
        causticIrradiance +=
            EvaluateSphereLensCaustic(keyDir, worldPos, normal, eastPrismLens, ForecourtPrismRadius,
                                      float3(0.36, 0.94, 0.64), sunIrr, 2.20, 0.50, 6.0, 18.0, 110.0, 240.0);
        causticIrradiance +=
            EvaluateSphereLensCaustic(keyDir, worldPos, normal, westPrismLens, ForecourtPrismRadius,
                                      float3(0.98, 0.99, 1.02), sunIrr, 2.20, 0.50, 6.0, 18.0, 110.0, 240.0);
    }

    causticIrradiance += EvaluateCrystalNightCaustics(env, worldPos, normal, nightVis);

    return diffuseReflectance * causticIrradiance;
}

float3 EvaluateCrystalInternalUplight(float3 pos, float3 exitNormal, float3 rayDir, float pathLength,
                                      SceneMaterial glassMat, SceneEnvironment env)
{
    if (env.NightLightIntensity <= 0.001)
    {
        return 0.0;
    }

    float proximity = 0.0;
    float2 prismDelta = float2(abs(pos.x) - 548.0, pos.z + 364.0);
    if (dot(prismDelta, prismDelta) < 30.0 * 30.0 && pos.y > 34.0 && pos.y < 142.0)
    {
        float heightFade = lerp(1.0, 0.30, saturate((pos.y - 35.8) / 102.0));
        proximity = max(proximity, heightFade);
    }

    float2 astroDelta = float2(abs(pos.x) - 965.0, pos.z + 116.0);
    if (dot(astroDelta, astroDelta) < 28.0 * 28.0 && pos.y > 84.0 && pos.y < 144.0)
    {
        float heightFade = lerp(1.0, 0.45, saturate((pos.y - 90.0) / 48.0));
        proximity = max(proximity, heightFade * 1.15);
    }

    float2 urnDelta = pos.xz - float2(-548.0, 425.0);
    if (dot(urnDelta, urnDelta) < 46.0 * 46.0 && pos.y > 85.0 && pos.y < 248.0)
    {
        float heightFade = lerp(1.0, 0.25, saturate((pos.y - 87.2) / 145.0));
        proximity = max(proximity, heightFade * 0.90);
    }

    float3 sphereDelta = pos - GlassSphereCenter;
    if (dot(sphereDelta, sphereDelta) < (GlassSphereRadius + 4.0) * (GlassSphereRadius + 4.0))
    {
        float heightFade = lerp(0.72, 0.16, saturate((pos.y - 152.6) / 62.0));
        proximity = max(proximity, heightFade);
    }

    if (proximity <= 0.001)
    {
        return 0.0;
    }

    bool isEmerald = glassMat.Albedo.g > glassMat.Albedo.r * 1.35;
    float3 beamTint = isEmerald ? float3(0.22, 0.96, 0.58) : float3(1.00, 0.76, 0.42);
    float grazing = 0.28 + 0.72 * pow(1.0 - abs(dot(exitNormal, rayDir)), 2.2);
    float pathWeight = 1.0 - exp(-pathLength * 0.020);

    return beamTint * (proximity * grazing * pathWeight * env.NightLightIntensity * 1.65);
}

float3 ShadeSecondaryHit(GeometryHit hit, float3 rayDir, float hitDistance, SceneEnvironment env,
                         RaytracingAccelerationStructure scene, StructuredBuffer<SceneMaterial> materials,
                         Texture2D<float4> irradianceAtlas, Texture2D<float2> distanceAtlas,
                         Texture2D<float4> probeOffsets, SamplerState linearSampler, Texture2D<float4> skyLut,
                         SamplerState skySampler, float extraConeSpread)
{
    SceneMaterial material = materials[hit.MaterialId];
    float3 albedo = material.Albedo;
    float roughness = max(material.Roughness, MinimumRoughness);

    float3 normal = dot(hit.Normal, rayDir) > 0.0 ? -hit.Normal : hit.Normal;
    float3 geoNormal = dot(hit.GeometricNormal, rayDir) > 0.0 ? -hit.GeometricNormal : hit.GeometricNormal;
    float cosInc = max(abs(dot(geoNormal, rayDir)), 0.22);
    float rayFootprint = hitDistance * max(0.0022, extraConeSpread);
    float coneWidth = rayFootprint / cosInc;

    EvaluateSecondaryMaterial(material, hit.ObjectPosition, hit.LocalNormal, coneWidth, albedo, roughness);

    float3 viewDir = -rayDir;
    float metallic = saturate(material.Metallic);
    float clearcoat = saturate(material.Clearcoat);
    float clearcoatRoughness = max(material.ClearcoatRoughness, MinimumRoughness);
    float3 F0 = ComputeMaterialF0(material, albedo);

    float minSecRough = lerp(0.065, 0.20, saturate(extraConeSpread * 18.0 + hitDistance * 0.00012));
    float secSpecRough = clamp(sqrt(roughness * roughness + extraConeSpread * extraConeSpread), minSecRough, 1.0);
    float secCoatRough =
        clamp(sqrt(clearcoatRoughness * clearcoatRoughness + extraConeSpread * extraConeSpread), minSecRough, 1.0);

    float3 keyDir = env.KeyLightDirection;
    float3 shadowOrigin = OffsetRayOrigin(hit.Position, geoNormal, keyDir);
    float sunVis = (dot(normal, keyDir) > 0.0 && any(env.KeyLightIrradiance > 1e-3) &&
                    TraceVisibilityRay(scene, shadowOrigin, keyDir, RayMaxDistance))
                       ? 1.0
                       : 0.0;

    float areaVis = 0.0;
    if (IsCeilingLightPotentiallyVisible(hit.Position))
    {
        if (extraConeSpread < 0.05)
        {
            areaVis = TraceCeilingPointVisibility(scene, hit.Position, geoNormal, normal, -0.2) ? 1.0 : 0.0;
        }
        else
        {
            areaVis = IsInsideSanctuaryShell(hit.Position) ? 1.0 : 0.0;
        }
    }

    bool isWater = hit.MaterialId == WaterMaterialId;
    float3 surfaceAlbedo = isWater ? 0.0 : albedo;

    float3 sunDirect = 0.0;
    if (sunVis > 0.0)
    {
        float sunSpecScale = ComputeRefractiveSunTransmittance(keyDir, hit.Position, env.ElapsedSeconds);
        sunDirect = EvaluateDirectSunPBR(env, surfaceAlbedo, F0, secSpecRough, metallic, clearcoat, secCoatRough,
                                         normal, viewDir, sunSpecScale) *
                    sunVis;
    }

    float NdotV = saturate(dot(normal, viewDir));
    float3 F = FresnelSchlick(NdotV, F0);
    float3 envSpec = EvaluateEnvBrdf(F0, roughness, metallic, NdotV);
    float coatSpec =
        clearcoat > 0.0 ? EvaluateEnvBrdf(float3(0.04), clearcoatRoughness, 0.0, NdotV).r * clearcoat : 0.0;
    float3 kd = saturate(1.0 - envSpec) * (1.0 - metallic) * (1.0 - coatSpec);
    float Fc = clearcoat > 0.0 ? (0.04 + 0.96 * Pow5(1.0 - NdotV)) * clearcoat : 0.0;
    bool hasDiffuse = any(kd * surfaceAlbedo > 1e-4);

    float3 ceilingDirect = 0.0;
    if (areaVis > 0.0)
    {
        if (hasDiffuse)
        {
            ceilingDirect += kd * surfaceAlbedo * EvaluateClippedQuadIrradiance(env, hit.Position, normal) * areaVis;
        }

        ceilingDirect +=
            EvaluateAreaLightSpecular(env, hit.Position, normal, viewDir, secSpecRough, F0) * ((1.0 - Fc) * areaVis);
        if (clearcoat > 0.0)
        {
            ceilingDirect += EvaluateAreaLightSpecular(env, hit.Position, normal, viewDir, secCoatRough, float3(0.04)) *
                             (clearcoat * areaVis);
        }
    }

    float3 nightDirect = EvaluateNightLightsSecondary(env, hit.Position, normal, kd * surfaceAlbedo);

    float3 ddgiIrr = SampleDDGIIrradiance(hit.Position, normal, viewDir, env, irradianceAtlas, distanceAtlas,
                                          probeOffsets, linearSampler);
    float3 indirectDiffuse = hasDiffuse ? kd * surfaceAlbedo * ddgiIrr : 0.0;
    float3 caustics =
        hasDiffuse ? EvaluateGlassCaustics(env, hit.Position, normal, sunVis, areaVis, 1.0, kd * surfaceAlbedo) : 0.0;
    float3 waterSubsurface =
        isWater ? (1.0 - F) * EvaluateWaterAnalyticalSubsurface(env, hit.Position, viewDir, sunVis, ddgiIrr) : 0.0;
    float3 emission =
        EvaluateMaterialEmission(hit.MaterialId, material, env, hit.Position, max(rayFootprint, coneWidth), viewDir);

    if (hit.MaterialId == WarmAccentStripMaterialId)
    {
        emission *= smoothstep(4.0, 24.0, hitDistance);
    }

    float3 color =
        max(sunDirect + ceilingDirect + indirectDiffuse + caustics, 0.0) + nightDirect + waterSubsurface + emission;

    if (metallic > 0.15 || clearcoat > 0.20 || isWater)
    {
        float3 reflDir = reflect(rayDir, normal);
        float effEnvRough = max(clearcoat > 0.25 ? secCoatRough : secSpecRough, 0.08);
        float3 domReflDir = GetSpecularDominantDirection(normal, reflDir, effEnvRough);
        float3 envRadiance =
            BlendExteriorSkyFallback(hit.Position, domReflDir, ddgiIrr, 0.80, env, skyLut, skySampler, effEnvRough);

        float3 baseAlbedo = (metallic > 0.15 || isWater) ? envSpec : 0.0;
        float3 specScale = baseAlbedo * (1.0 - coatSpec) + coatSpec;
        color += envRadiance * specScale;
    }

    color = ApplyAerialPerspective(color, hitDistance, env);
    float luma = Luminance(color);
    if (luma > 24.0)
    {
        color *= (24.0 + (luma - 24.0) / (1.0 + (luma - 24.0) * 0.08)) / luma;
    }

    return color;
}

void AdvanceThroughGlass(float3 entryPos, float3 frontNormal, float3 incidentDir, SceneMaterial glassMat,
                         SceneEnvironment env, RaytracingAccelerationStructure scene,
                         StructuredBuffer<SceneVertex> vertices, StructuredBuffer<uint> indices,
                         StructuredBuffer<SceneMaterial> materials, StructuredBuffer<SceneInstance> instances,
                         Texture2D<float4> irradianceAtlas, Texture2D<float2> distanceAtlas,
                         Texture2D<float4> probeOffsets, SamplerState linearSampler, Texture2D<float4> skyLut,
                         SamplerState skySampler, out float3 outOrigin, out float3 outDir, out float3 outThroughput,
                         out float3 outAdditive, out float3 outDispersion, out bool outHitDynamic,
                         out bool outHitOpaque, out GeometryHit outOpaqueHit, out float outOpaqueDist)
{
    outThroughput = 1.0;
    outAdditive = 0.0;
    outDispersion = 0.0;
    outHitDynamic = false;
    outHitOpaque = false;
    outOpaqueHit = {};
    outOpaqueDist = RayMaxDistance;

    float3 absorbCoeff = max(1.0 - glassMat.Albedo, 0.01) * 0.014;
    float ior = max(glassMat.Ior, 1.0);
    bool insideGlass = true;
    float3 currDir = refract(incidentDir, frontNormal, 1.0 / ior);
    if (dot(currDir, currDir) < 1e-6)
    {
        currDir = reflect(incidentDir, frontNormal);
        insideGlass = false;
    }
    else
    {
        currDir = normalize(currDir);
    }

    float3 stepOrigin = entryPos - frontNormal * RayOffset;
    bool exitedToSky = false;

    [loop]
    for (int step = 0; step < 4; step++)
    {
        uint hInst;
        uint hPrim;
        float2 hBary;
        float hDist;
        if (!TraceClosestHit(scene, stepOrigin, currDir, RayMaskAll, hInst, hPrim, hBary, hDist))
        {
            exitedToSky = true;

            break;
        }

        if (insideGlass)
        {
            outThroughput *= exp(-absorbCoeff * hDist);
        }

        GeometryHit hit = ReconstructGeometryHit(hInst, hPrim, hBary, vertices, indices, instances);
        if (dot(hit.Velocity, hit.Velocity) > 1e-7)
        {
            outHitDynamic = true;
        }

        SceneMaterial hitMat = materials[hit.MaterialId];
        if (hitMat.Transmission <= 0.5)
        {
            outHitOpaque = true;
            outOpaqueHit = hit;
            outOpaqueDist = hDist;

            break;
        }

        float3 exitNormal = dot(hit.Normal, currDir) > 0.0 ? -hit.Normal : hit.Normal;
        float3 exitGeo = dot(hit.GeometricNormal, currDir) > 0.0 ? -hit.GeometricNormal : hit.GeometricNormal;

        if (insideGlass)
        {
            float3 midPos = 0.5 * (stepOrigin + hit.Position);
            outAdditive +=
                outThroughput * EvaluateCrystalInternalUplight(midPos, exitNormal, currDir, hDist, hitMat, env);
        }

        float nextEta = insideGlass ? max(hitMat.Ior, 1.0) : (1.0 / max(hitMat.Ior, 1.0));
        float3 nextDir = refract(currDir, exitNormal, nextEta);

        if (dot(nextDir, nextDir) < 1e-6)
        {
            if (insideGlass && env.NightLightIntensity > 0.001)
            {
                outAdditive += outThroughput *
                               EvaluateCrystalInternalUplight(hit.Position, exitNormal, currDir, hDist, hitMat, env) *
                               0.45;
            }

            currDir = normalize(reflect(currDir, exitNormal));
            stepOrigin = OffsetRayOrigin(hit.Position, exitGeo, currDir);
        }
        else
        {
            float3 refractedExit = normalize(nextDir);
            if (insideGlass)
            {
                float dispStrength = hitMat.Albedo.g > hitMat.Albedo.r * 1.35 ? 0.014 : 0.022;
                outDispersion = (refractedExit - currDir) * dispStrength;
                float dispLenSq = dot(outDispersion, outDispersion);
                if (dispLenSq > 0.016 * 0.016)
                {
                    outDispersion *= 0.016 * rsqrt(dispLenSq);
                }

                if (step <= 1)
                {
                    float cosTransmitted = abs(dot(exitNormal, -refractedExit));
                    float internalFresnel = DielectricFresnelSchlick(cosTransmitted, nextEta);
                    float3 intReflDir = reflect(currDir, exitNormal);
                    float3 intEnv = SampleDDGIIrradiance(hit.Position, intReflDir, -currDir, env, irradianceAtlas,
                                                         distanceAtlas, probeOffsets, linearSampler);
                    intEnv =
                        BlendExteriorSkyFallback(hit.Position, intReflDir, intEnv, 1.0, env, skyLut, skySampler, 0.12);
                    outAdditive += outThroughput * (internalFresnel * (step == 0 ? 1.0 : 0.55)) * intEnv;
                    outThroughput *= 1.0 - internalFresnel;
                }
            }

            currDir = refractedExit;
            insideGlass = !insideGlass;
            if (insideGlass)
            {
                absorbCoeff = max(1.0 - hitMat.Albedo, 0.01) * 0.014;
                outDispersion = 0.0;
            }

            stepOrigin = hit.Position - exitGeo * RayOffset;
        }
    }

    if (!outHitOpaque && !exitedToSky)
    {
        uint hInst;
        uint hPrim;
        float2 hBary;
        float hDist;
        if (TraceClosestHit(scene, stepOrigin, currDir, RayMaskOpaque, hInst, hPrim, hBary, hDist))
        {
            outOpaqueHit = ReconstructGeometryHit(hInst, hPrim, hBary, vertices, indices, instances);
            if (dot(outOpaqueHit.Velocity, outOpaqueHit.Velocity) > 1e-7)
            {
                outHitDynamic = true;
            }

            outOpaqueDist = hDist;
            outHitOpaque = true;
        }
    }

    if (insideGlass)
    {
        outDispersion = 0.0;
    }

    outOrigin = stepOrigin;
    outDir = currDir;
}
