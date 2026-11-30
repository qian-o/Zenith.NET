#include "Common.slang"

static const float MaxReflectionRoughness = 0.58;
static const float MirrorRoughnessThreshold = 0.048;

float3 EvaluateStarLayer(float3 dir, float gridScale, float densityThreshold, float intensityScale,
                         float elapsedSeconds)
{
    float3 absD = abs(dir);
    uint faceId = 0u;
    float2 faceUV = 0.0;
    if (absD.x >= absD.y && absD.x >= absD.z)
    {
        faceId = dir.x >= 0.0 ? 0u : 1u;
        faceUV = dir.yz / absD.x;
    }
    else if (absD.y >= absD.z)
    {
        faceId = dir.y >= 0.0 ? 2u : 3u;
        faceUV = dir.xz / absD.y;
    }
    else
    {
        faceId = dir.z >= 0.0 ? 4u : 5u;
        faceUV = dir.xy / absD.z;
    }

    float2 scaled = (faceUV * 0.5 + 0.5) * gridScale;
    int2 cell = int2(floor(scaled));
    float2 local = frac(scaled);

    uint seed = PCGHash((faceId * 1597334677u) ^ (uint(cell.x) * 374761393u) ^ (uint(cell.y) * 668265263u));
    float presence = float(seed & 0xFFFFu) * (1.0 / 65535.0);
    if (presence < densityThreshold)
    {
        return 0.0;
    }

    uint seed2 = PCGHash(seed);
    float2 starPos = float2(float(seed2 & 0xFFu), float((seed2 >> 8u) & 0xFFu)) * (1.0 / 255.0);
    starPos = lerp(0.20, 0.80, starPos);

    float dist = length(local - starPos);
    float sizeFactor = lerp(0.09, 0.18, float((seed2 >> 16u) & 0xFFu) * (1.0 / 255.0));
    float falloff = smoothstep(sizeFactor, 0.0, dist);
    falloff = falloff * falloff;

    float mag = pow(float((seed2 >> 24u) & 0xFFu) * (1.0 / 255.0), 4.0);
    float twinkle = 0.86 + 0.14 * sin(elapsedSeconds * lerp(1.2, 2.8, presence) + float(seed & 255u));
    float temp = float((seed >> 16u) & 0xFFu) * (1.0 / 255.0);
    float3 starColor = lerp(float3(1.00, 0.78, 0.58), float3(0.74, 0.86, 1.05), temp);

    return starColor * (falloff * (0.20 + 2.40 * mag) * twinkle * intensityScale);
}

float3 EvaluateSky(float3 direction, SceneEnvironment env, float starVisibility = 1.0, bool includeSolarDisk = true)
{
    float3 keyDir = env.KeyLightDirection;
    float keyAlign = saturate(dot(direction, keyDir));
    float3 gradient = EvaluateSkyAmbient(direction, env);

    if (env.StarIntensity > 0.01 && direction.y > 0.004)
    {
        float horizonVis = smoothstep(0.008, 0.14, direction.y);
        float3 galNormal = normalize(float3(0.32, 0.82, -0.47));
        float galacticY = dot(direction, galNormal);
        if (abs(galacticY) < 0.55)
        {
            float3 galU;
            float3 galV;
            BuildOrthonormalBasis(galNormal, galU, galV);
            float3 galDir = float3(dot(direction, galU), dot(direction, galV), galacticY);
            float band = exp(-galacticY * galacticY * 14.0);
            float neb = FbmNoise3D(galDir * float3(3.6, 3.6, 7.5) + float3(1.7, -2.3, 0.9)) / 0.875;
            float rift =
                smoothstep(0.42, 0.72, FbmNoise3D(galDir * float3(7.4, 7.4, 14.0) + float3(-4.1, 3.3, 2.6)) / 0.875);
            gradient +=
                band * neb * (1.0 - 0.55 * rift) * float3(0.034, 0.048, 0.092) * (env.StarIntensity * horizonVis);
        }

        if (starVisibility > 0.001)
        {
            float3 stars = EvaluateStarLayer(direction, 138.0, 0.945, 1.35, env.ElapsedSeconds) +
                           EvaluateStarLayer(direction, 275.0, 0.920, 0.65, env.ElapsedSeconds + 13.7);
            gradient += stars * (env.StarIntensity * horizonVis * saturate(starVisibility));
        }
    }

    float diskCos = env.KeyLightCosRadius;
    float rimMargin = (1.0 - diskCos) * 0.18;
    if (includeSolarDisk && keyAlign >= diskCos - rimMargin)
    {
        float diskAlpha = smoothstep(diskCos - rimMargin, diskCos + rimMargin * 0.35, keyAlign);
        if (env.IsLunarDisk)
        {
            float3 moonRight;
            float3 moonUp;
            BuildOrthonormalBasis(keyDir, moonRight, moonUp);
            float sinRadius = sqrt(max(1.0 - diskCos * diskCos, 1e-7));
            float3 delta = direction - keyDir * dot(direction, keyDir);
            float2 moonUV = float2(dot(delta, moonRight), dot(delta, moonUp)) / sinRadius;
            float r2 = saturate(dot(moonUV, moonUV));
            float z = sqrt(max(1.0 - r2, 0.0));
            float maria = FbmNoise2D(moonUV * 2.1 + float2(1.4, -0.8)) / 0.875;
            float crater = FbmNoise2D(moonUV * 6.4 + float2(-2.1, 3.2)) / 0.875;
            float albedoTex = lerp(0.24, 1.06, smoothstep(0.34, 0.60, maria)) * lerp(0.80, 1.15, crater);
            float limb = pow(max(z, 0.08), 0.38);
            float3 moonColor = float3(0.90, 0.95, 1.04) * (1.85 * albedoTex * limb);
            gradient = lerp(gradient, moonColor, diskAlpha);
        }
        else
        {
            float limb = pow(saturate((keyAlign - (diskCos - rimMargin)) / max(1.0 - diskCos + rimMargin, 1e-6)), 0.35);
            float3 sunColor = env.SunAtmosphereFactor < 0.7 ? float3(16.0, 6.2, 1.6) : env.KeyLightIrradiance * 18.0;
            gradient += sunColor * (limb * diskAlpha);
        }
    }

    if (env.CloudCoverage > 0.01 && direction.y > 0.014)
    {
        float2 wind = env.ElapsedSeconds * float2(0.0085, 0.0042);
        float2 cloudUV = direction.xz / (direction.y + 0.13);
        float n1 = FbmNoise2D(cloudUV * 0.45 + wind) / 0.875;
        float n2 = FbmNoise2D(cloudUV * 1.25 - wind * 0.55) / 0.875;
        float cloudField = n1 * 0.68 + n2 * 0.32;
        float threshold = lerp(0.58, 0.30, env.CloudCoverage);
        float cumulus = smoothstep(threshold, threshold + 0.24, cloudField);
        float cirrus = smoothstep(
            0.56, 0.84, FbmNoise2D(float2(cloudUV.x * 0.26 + env.ElapsedSeconds * 0.004, cloudUV.y * 0.95)) / 0.875);
        float horizFade = smoothstep(0.018, 0.085, direction.y);
        float cloudAlpha = saturate((cumulus * 0.86 + cirrus * 0.28) * horizFade * (env.IsLunarDisk ? 0.42 : 0.88));

        if (cloudAlpha > 0.005)
        {
            float cloudTop = saturate((n1 - 0.35) * 1.6 - (n2 - 0.5) * 0.3 + 0.48);
            float silver = pow(keyAlign, 8.0) * 0.65 + pow(keyAlign, 2.0) * 0.18;
            float3 cloudLit;
            if (env.IsLunarDisk)
            {
                cloudLit = lerp(float3(0.016, 0.025, 0.048), float3(0.075, 0.108, 0.175), cloudTop) +
                           float3(0.18, 0.26, 0.42) * silver;
            }
            else if (env.SunAtmosphereFactor > 0.7)
            {
                float3 cloudBase = float3(1.12, 1.12, 1.10);
                float3 cloudShadow = float3(0.16, 0.28, 0.52);
                cloudLit = lerp(cloudShadow, cloudBase + env.KeyLightIrradiance * (0.05 + 0.12 * silver), cloudTop);
            }
            else
            {
                float3 cloudBase =
                    lerp(env.SkyHorizonColor * 0.75, float3(1.15, 1.12, 1.08), env.SunAtmosphereFactor * 0.72 + 0.24);
                float3 cloudShadow =
                    lerp(env.SkyZenithColor * 0.72 + float3(0.10, 0.15, 0.24), env.SkyHorizonColor * 0.52, 0.40);
                cloudLit = lerp(cloudShadow, cloudBase + env.KeyLightIrradiance * (0.12 + 0.20 * silver), cloudTop);
            }

            gradient = lerp(gradient, cloudLit, cloudAlpha);
        }
    }

    float3 horizonHaze = gradient;

    if (direction.y > -0.006 && direction.y < 0.085)
    {
        float2 horizDir = normalize(direction.xz + float2(1e-6, 0.0));
        float distantRidge = 0.022 + 0.048 * (FbmNoise2D(horizDir * 2.4 + float2(-1.9, 0.9)) / 0.875);
        float farRidge = 0.010 + 0.042 * (FbmNoise2D(horizDir * 4.4 + float2(1.1, 2.7)) / 0.875);
        float nearRidge = -0.006 + 0.026 * (FbmNoise2D(horizDir * 8.6 + float2(6.4, 8.3)) / 0.875);
        float ridgeHeight = max(distantRidge, max(farRidge, nearRidge));
        if (direction.y < ridgeHeight)
        {
            float ridgeMask = 1.0 - smoothstep(ridgeHeight - 0.003, ridgeHeight + 0.002, direction.y);
            float nearMask = 1.0 - smoothstep(nearRidge - 0.0025, nearRidge + 0.0025, direction.y);
            float midMask = 1.0 - smoothstep(farRidge - 0.0025, farRidge + 0.0025, direction.y);

            float3 dayRidge = lerp(lerp(float3(0.24, 0.36, 0.54), float3(0.16, 0.26, 0.42), midMask),
                                   float3(0.09, 0.17, 0.30), nearMask);
            float3 duskRidge = lerp(lerp(float3(0.36, 0.21, 0.27), float3(0.25, 0.15, 0.23), midMask),
                                    float3(0.15, 0.085, 0.16), nearMask);
            float3 nightRidge = lerp(lerp(float3(0.019, 0.030, 0.058), float3(0.014, 0.022, 0.044), midMask),
                                     float3(0.008, 0.013, 0.028), nearMask);
            float3 ridgeAlbedo =
                env.IsLunarDisk ? nightRidge : lerp(duskRidge, dayRidge, saturate(env.SunAtmosphereFactor * 1.15));

            float mistBlend = lerp(lerp(0.68, 0.45, midMask), 0.22, nearMask);
            mistBlend = saturate(mistBlend + (1.0 - smoothstep(-0.015, 0.020, direction.y)) * 0.20);
            float downDarken = lerp(1.0, 0.35, saturate(-direction.y * 2.5));
            float3 ridgeColor = lerp(ridgeAlbedo * downDarken, env.SkyHorizonColor * downDarken, mistBlend);
            gradient = lerp(gradient, ridgeColor, ridgeMask);
        }
    }

    if (direction.y < 0.001)
    {
        float seaDist = clamp(1.0 / max(-direction.y, 0.002), 1.0, 260.0);
        float2 seaUV = direction.xz * seaDist;
        float waveFade = (1.0 - smoothstep(35.0, 180.0, seaDist)) * (1.0 - smoothstep(-0.014, -0.001, direction.y));
        float eps = 0.08;
        float2 windA = seaUV * 0.55 + float2(env.ElapsedSeconds * 0.06, -env.ElapsedSeconds * 0.04);
        float2 windB = seaUV * 1.45 + float2(-env.ElapsedSeconds * 0.08, env.ElapsedSeconds * 0.07);
        float h0 = FbmNoise2D(windA) + 0.45 * ValueNoise2D(windB);
        float hX = FbmNoise2D(windA + float2(eps, 0.0)) + 0.45 * ValueNoise2D(windB + float2(eps * 2.0, 0.0));
        float hZ = FbmNoise2D(windA + float2(0.0, eps)) + 0.45 * ValueNoise2D(windB + float2(0.0, eps * 2.0));
        float2 seaSlope = float2(hX - h0, hZ - h0) * ((0.095 / eps) * waveFade);
        float3 seaN = normalize(float3(-seaSlope.x, 1.0, -seaSlope.y));

        float3 V = -direction;
        float NdotV = saturate(dot(seaN, V));
        float seaFresnel = 0.02 + 0.98 * pow(1.0 - NdotV, 5.0);
        float3 seaRefl = EvaluateSkyAmbient(reflect(direction, seaN), env);

        float3 daySea = float3(0.012, 0.052, 0.115);
        float3 duskSea = float3(0.038, 0.032, 0.068);
        float3 nightSea = float3(0.002, 0.005, 0.014);
        float3 waterBody =
            env.IsLunarDisk ? nightSea : lerp(duskSea, daySea, saturate(env.SunAtmosphereFactor * 1.15));

        float seaRough = lerp(0.10, 0.26, smoothstep(6.0, 90.0, seaDist));
        float3 L = env.KeyLightDirection;
        float3 H = normalize(V + L);
        float NdotL = saturate(dot(seaN, L));
        float NdotH = saturate(dot(seaN, H));
        float alpha = seaRough * seaRough;
        float a2 = alpha * alpha;
        float denom = NdotH * NdotH * (a2 - 1.0) + 1.0;
        float glitterD = a2 / max(PI * denom * denom, 1e-5);
        float3 glitter = min(env.KeyLightIrradiance * (glitterD * seaFresnel * NdotL * 0.22), float3(4.5));

        float seaMist = smoothstep(22.0, 220.0, seaDist);
        float3 seaColor = lerp(lerp(waterBody, seaRefl, seaFresnel) + glitter, horizonHaze, seaMist * 0.62);
        gradient = lerp(gradient, seaColor, 1.0 - smoothstep(-0.0045, 0.001, direction.y));
    }

    return gradient;
}

float DistributionGGX(float NdotH, float roughness)
{
    float a = roughness * roughness;
    float a2 = a * a;
    float denom = NdotH * NdotH * (a2 - 1.0) + 1.0;

    return a2 / max(PI * denom * denom, 1e-6);
}

float VisibilitySmithGGX(float NdotV, float NdotL, float roughness)
{
    float a = max(roughness * roughness, 1e-4);
    float a2 = a * a;
    float visV = NdotL * sqrt(NdotV * NdotV * (1.0 - a2) + a2);
    float visL = NdotV * sqrt(NdotL * NdotL * (1.0 - a2) + a2);

    return 0.5 / max(visV + visL, 1e-5);
}

float3 FresnelSchlick(float cosTheta, float3 F0)
{
    return F0 + (1.0 - F0) * pow(saturate(1.0 - cosTheta), 5.0);
}

float DielectricFresnelSchlick(float cosTheta, float ior)
{
    float r0 = (1.0 - ior) / (1.0 + ior);
    r0 = r0 * r0;

    return r0 + (1.0 - r0) * pow(saturate(1.0 - cosTheta), 5.0);
}

float3 ComputeDielectricF0(float ior)
{
    float safeIor = max(ior, 1.0);
    float r0 = (1.0 - safeIor) / (1.0 + safeIor);

    return float3(r0 * r0);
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

float ComputeDominantReflectionRoughness(SceneMaterial material, float effectiveRoughness, out float clearcoatRoughness,
                                         out bool usesClearcoatLobe)
{
    float clearcoat = saturate(material.Clearcoat);
    clearcoatRoughness = max(material.ClearcoatRoughness, MinimumRoughness);
    if (clearcoat > 0.0)
    {
        float baseMatRough =
            max(material.Roughness, MinimumRoughness) + (material.PatternType == PatternStripes ? 0.06 : 0.0);
        float baseVar = effectiveRoughness * effectiveRoughness - baseMatRough * baseMatRough;
        float geoVar = (material.PatternType == PatternChecker || material.PatternType == PatternGrid)
                           ? 0.0
                           : min(0.010, max(0.0, baseVar));
        clearcoatRoughness = clamp(sqrt(clearcoatRoughness * clearcoatRoughness + geoVar), MinimumRoughness, 1.0);
    }

    usesClearcoatLobe = clearcoat >= 0.20 && saturate(material.Metallic) < 0.5;

    return usesClearcoatLobe ? clearcoatRoughness : effectiveRoughness;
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
    float3 msScale = 1.0 + F0 * (specRoughness * specRoughness * 0.45) * metallic;
    float3 specular = (D * Vis * F) * msScale;
    float orenNayar = EvaluateOrenNayar(NdotL, NdotV, dot(L, viewDir), diffuseRoughness);
    float3 diffuse = (1.0 - F) * (1.0 - metallic) * albedo * (InvPI * orenNayar);

    float3 coatSpec = 0.0;
    float Fc = 0.0;
    if (clearcoat > 0.0)
    {
        float Dc = DistributionGGX(NdotH, clearcoatRoughness);
        float Visc = VisibilitySmithGGX(NdotV, NdotL, clearcoatRoughness);
        Fc = (0.04 + 0.96 * pow(saturate(1.0 - HdotV), 5.0)) * clearcoat;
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
                              float clearcoatRoughness, float nightVis)
{
    if (env.NightLightIntensity <= 0.001)
    {
        return 0.0;
    }

    float3 accumLight = 0.0;
    if (nightVis > 0.001)
    {
        float NdotV = max(dot(shadingNormal, viewDir), 1e-3);
        float3 lanternColor = NightLanternFlux * env.NightLightIntensity;
        float3 lanternSum = 0.0;

        for (uint i = 0u; i < NightLanternCount; i++)
        {
            float3 L;
            float dist;
            float atten = ComputeLanternAttenuation(worldPos, NightLanternPositions[i], L, dist);
            if (atten <= 0.0)
            {
                continue;
            }

            float NdotL = saturate(dot(shadingNormal, L));
            if (NdotL <= 0.0)
            {
                continue;
            }

            float lightSinTheta = saturate(11.5 / dist);
            float effRough = clamp(sqrt(roughness * roughness + 0.5 * lightSinTheta), MinimumRoughness, 1.0);
            float effCoatRough =
                clamp(sqrt(clearcoatRoughness * clearcoatRoughness + 0.5 * lightSinTheta), MinimumRoughness, 1.0);
            float3 brdf = EvaluateDirectLightBrdf(L, NdotL, NdotV, shadingNormal, viewDir, F0, albedo, roughness,
                                                  effRough, metallic, clearcoat, effCoatRough);
            lanternSum += brdf * (NdotL * atten);
        }

        accumLight = lanternSum * (nightVis * lanternColor);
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

float3 BlendExteriorSkyFallback(float3 worldPos, float3 reflDir, float3 ddgiIrr, float skyScale, SceneEnvironment env)
{
    if (reflDir.y <= 0.03 || IsInsideSanctuaryShell(worldPos))
    {
        return ddgiIrr;
    }

    float skyRefLuma = max(Luminance(lerp(env.SkyHorizonColor, env.SkyZenithColor, 0.5)), 1e-4);
    float skyOpen = saturate(Luminance(ddgiIrr) / (skyRefLuma * 0.30));

    return max(ddgiIrr, EvaluateSkyAmbient(reflDir, env) * (skyOpen * skyScale));
}

float3 ShadeSecondaryHit(GeometryHit hit, float3 rayDir, float hitDistance, bool includeEmissiveSpecular,
                         SceneEnvironment env, RaytracingAccelerationStructure scene,
                         StructuredBuffer<SceneMaterial> materials, Texture2D<float4> irradianceAtlas,
                         Texture2D<float2> distanceAtlas, Texture2D<float4> probeOffsets, SamplerState linearSampler)
{
    SceneMaterial material = materials[hit.MaterialId];
    float3 albedo = material.Albedo;
    float roughness = max(material.Roughness, MinimumRoughness);

    float3 normal = dot(hit.Normal, rayDir) > 0.0 ? -hit.Normal : hit.Normal;
    float3 geoNormal = dot(hit.GeometricNormal, rayDir) > 0.0 ? -hit.GeometricNormal : hit.GeometricNormal;
    float cosInc = max(abs(dot(geoNormal, rayDir)), 0.22);
    float rayFootprint = hitDistance * 0.0020;
    float coneWidth = rayFootprint / cosInc;
    float detailFade = saturate(1.0 - coneWidth * 0.16);

    if (material.PatternType != PatternSolid)
    {
        float fw = clamp(coneWidth / max(material.PatternScale, 0.001), 1e-4, 0.5);
        EvaluateProceduralPattern(material, hit.ObjectPosition, hit.LocalNormal, float2(fw, fw), albedo, roughness);
    }
    else
    {
        EvaluateSolidMaterialDetail(hit.MaterialId, hit.ObjectPosition, hit.LocalNormal, detailFade, albedo, roughness);
    }

    normal = EvaluateProceduralNormal(hit.MaterialId, material, hit.Position, hit.ObjectPosition, normal,
                                      hit.LocalNormal, env.ElapsedSeconds, detailFade, coneWidth);

    float3 viewDir = -rayDir;
    float metallic = saturate(material.Metallic);
    float clearcoat = saturate(material.Clearcoat);
    float clearcoatRoughness = max(material.ClearcoatRoughness, MinimumRoughness);
    float3 F0 = lerp(ComputeDielectricF0(material.Ior), albedo, metallic);

    float3 keyDir = env.KeyLightDirection;
    float3 shadowOrigin = OffsetRayOrigin(hit.Position, geoNormal, keyDir);
    float sunVis =
        dot(normal, keyDir) > 0.0 ? (TraceVisibilityRay(scene, shadowOrigin, keyDir, RayMaxDistance) ? 1.0 : 0.0) : 0.0;

    float areaVis = 0.0;
    if (IsCeilingLightPotentiallyVisible(hit.Position))
    {
        float3 toCeiling = CeilingLightCenter - hit.Position;
        float dist = length(toCeiling);
        float3 dirToCeiling = toCeiling / max(dist, 1e-4);
        if (dot(normal, dirToCeiling) > -0.2)
        {
            float3 ceilOrigin = OffsetRayOrigin(hit.Position, geoNormal, dirToCeiling);
            areaVis = TraceVisibilityRay(scene, ceilOrigin, dirToCeiling, dist - 1.5) ? 1.0 : 0.0;
        }
    }

    float secNightVis = 1.0;
    if (env.NightLightIntensity > 0.001)
    {
        int bestIdx = -1;
        float bestScore = 0.0;
        for (uint i = 0u; i < NightLanternCount; i++)
        {
            float3 lanternDir;
            float lanternDist;
            float atten = ComputeLanternAttenuation(hit.Position, NightLanternPositions[i], lanternDir, lanternDist);
            float score = atten > 0.0 ? atten * saturate(dot(normal, lanternDir)) : 0.0;
            if (score > bestScore)
            {
                bestScore = score;
                bestIdx = int(i);
            }
        }

        if (bestIdx >= 0 && bestScore > 1e-8)
        {
            float3 toLantern = NightLanternPositions[uint(bestIdx)] - hit.Position;
            float lanternDist = length(toLantern);
            float3 lanternDir = toLantern / max(lanternDist, 1e-4);
            float3 lanternOrigin = OffsetRayOrigin(hit.Position, geoNormal, lanternDir);
            secNightVis =
                TraceVisibilityRay(scene, lanternOrigin, lanternDir, lanternDist - GetLanternShadowTrim(lanternDir))
                    ? 1.0
                    : 0.0;
        }
    }

    bool isWater = hit.MaterialId == WaterMaterialId;
    float3 surfaceAlbedo = isWater ? 0.0 : albedo;

    float3 sunDirect =
        sunVis > 0.0
            ? EvaluateDirectSunPBR(env, surfaceAlbedo, F0, roughness, metallic, clearcoat, clearcoatRoughness, normal,
                                   viewDir, 1.0) *
                  sunVis
            : 0.0;

    float NdotV = saturate(dot(normal, viewDir));
    float3 F = FresnelSchlick(NdotV, F0);
    float3 envSpec = EvaluateEnvBrdf(F0, roughness, metallic, NdotV);
    float coatSpec =
        clearcoat > 0.0 ? EvaluateEnvBrdf(float3(0.04), clearcoatRoughness, 0.0, NdotV).r * clearcoat : 0.0;
    float3 kd = saturate(1.0 - envSpec) * (1.0 - metallic) * (1.0 - coatSpec);
    float Fc = clearcoat > 0.0 ? (0.04 + 0.96 * pow(1.0 - NdotV, 5.0)) * clearcoat : 0.0;
    bool hasDiffuse = any(kd * surfaceAlbedo > 1e-4);

    float3 ceilingDirect = 0.0;
    if (areaVis > 0.0)
    {
        if (hasDiffuse)
        {
            ceilingDirect += kd * surfaceAlbedo * EvaluateClippedQuadIrradiance(env, hit.Position, normal) * areaVis;
        }

        ceilingDirect +=
            EvaluateAreaLightSpecular(env, hit.Position, normal, viewDir, roughness, F0) * ((1.0 - Fc) * areaVis);
        if (clearcoat > 0.0)
        {
            ceilingDirect +=
                EvaluateAreaLightSpecular(env, hit.Position, normal, viewDir, clearcoatRoughness, float3(0.04)) *
                (clearcoat * areaVis);
        }
    }

    float3 nightDirect = EvaluateNightLightsPBR(env, hit.Position, normal, viewDir, surfaceAlbedo, F0, roughness,
                                                metallic, clearcoat, clearcoatRoughness, secNightVis);

    float3 ddgiIrr = (hasDiffuse || isWater) ? SampleDDGIIrradiance(hit.Position, normal, viewDir, env, irradianceAtlas,
                                                                    distanceAtlas, probeOffsets, linearSampler)
                                             : 0.0;
    float3 indirectDiffuse = hasDiffuse ? kd * surfaceAlbedo * ddgiIrr : 0.0;
    float3 waterSubsurface =
        isWater ? (1.0 - F) * EvaluateWaterAnalyticalSubsurface(env, hit.Position, viewDir, sunVis, ddgiIrr) : 0.0;
    float3 emission =
        EvaluateMaterialEmission(hit.MaterialId, material, env, hit.Position, rayFootprint, viewDir);

    if (hit.MaterialId == RecessedStripMaterialId)
    {
        emission *= smoothstep(4.0, 22.0, hitDistance);
    }

    float3 color = max(sunDirect + ceilingDirect + indirectDiffuse, 0.0) + nightDirect + waterSubsurface + emission;

    if (includeEmissiveSpecular && (metallic > 0.15 || clearcoat > 0.20 || hit.MaterialId == WaterMaterialId))
    {
        float3 reflDir = reflect(rayDir, normal);
        float effEnvRough = clearcoat > 0.25 ? clearcoatRoughness : roughness;
        float3 envDir = normalize(lerp(reflDir, normal, effEnvRough * effEnvRough));
        float3 envIrr = SampleDDGIIrradiance(hit.Position, envDir, viewDir, env, irradianceAtlas, distanceAtlas,
                                             probeOffsets, linearSampler);
        float3 envRadiance = BlendExteriorSkyFallback(hit.Position, reflDir, envIrr, 0.72, env);

        float3 coatAlbedo = float3(coatSpec);
        float3 baseAlbedo = (metallic > 0.15 || hit.MaterialId == WaterMaterialId) ? envSpec : 0.0;
        float3 specScale = baseAlbedo * (1.0 - coatAlbedo.r) + coatAlbedo;
        color += envRadiance * specScale;
    }

    return ApplyAerialPerspective(color, hitDistance, env);
}

float3 TraceGlassRefraction(float3 entryPos, float3 frontNormal, float3 incidentDir, SceneMaterial glassMat,
                            SceneEnvironment env, RaytracingAccelerationStructure scene,
                            StructuredBuffer<SceneVertex> vertices, StructuredBuffer<uint> indices,
                            StructuredBuffer<SceneMaterial> materials, StructuredBuffer<SceneInstance> instances,
                            Texture2D<float4> irradianceAtlas, Texture2D<float2> distanceAtlas,
                            Texture2D<float4> probeOffsets, SamplerState linearSampler, out bool hitDynamic)
{
    hitDynamic = false;

    float3 absorbCoeff = max(1.0 - glassMat.Albedo, 0.01) * 0.014;
    float3 transmittance = 1.0;

    float ior = max(glassMat.Ior, 1.0);
    float3 currDir = incidentDir;
    bool insideGlass = true;
    float3 refrDir = refract(currDir, frontNormal, 1.0 / ior);
    if (dot(refrDir, refrDir) < 1e-6)
    {
        refrDir = reflect(currDir, frontNormal);
        insideGlass = false;
    }
    else
    {
        refrDir = normalize(refrDir);
    }

    currDir = refrDir;
    float3 stepOrigin = entryPos - frontNormal * RayOffset;
    float3 internalReflection = 0.0;
    bool hitOpaque = false;
    float opaqueDist = RayMaxDistance;
    GeometryHit opaqueHit = {};

    [loop]
    for (int step = 0; step < 6; step++)
    {
        uint hInst;
        uint hPrim;
        float2 hBary;
        float hDist;
        if (!TraceClosestHit(scene, stepOrigin, currDir, RayMaskAll, hInst, hPrim, hBary, hDist))
        {
            break;
        }

        if (insideGlass)
        {
            transmittance *= exp(-absorbCoeff * hDist);
        }

        GeometryHit hit = ReconstructGeometryHit(hInst, hPrim, hBary, vertices, indices, instances);
        SceneMaterial hitMat = materials[hit.MaterialId];

        if (hitMat.Transmission <= 0.5)
        {
            hitOpaque = true;
            opaqueDist = hDist;
            opaqueHit = hit;

            break;
        }

        if (dot(hit.Velocity, hit.Velocity) > 1e-7)
        {
            hitDynamic = true;
        }

        float3 exitNormal = dot(hit.Normal, currDir) > 0.0 ? -hit.Normal : hit.Normal;
        float3 exitGeo = dot(hit.GeometricNormal, currDir) > 0.0 ? -hit.GeometricNormal : hit.GeometricNormal;
        float nextEta = insideGlass ? max(hitMat.Ior, 1.0) : (1.0 / max(hitMat.Ior, 1.0));
        float3 nextDir = refract(currDir, exitNormal, nextEta);

        if (dot(nextDir, nextDir) < 1e-6)
        {
            currDir = normalize(reflect(currDir, exitNormal));
            stepOrigin = OffsetRayOrigin(hit.Position, exitGeo, currDir);
        }
        else
        {
            float3 refractedExit = normalize(nextDir);
            if (step == 0 && insideGlass)
            {
                float cosTransmitted = abs(dot(exitNormal, -refractedExit));
                float internalFresnel = DielectricFresnelSchlick(cosTransmitted, nextEta);
                float3 intReflDir = reflect(currDir, exitNormal);
                float3 intEnv = SampleDDGIIrradiance(hit.Position, intReflDir, -currDir, env, irradianceAtlas,
                                                     distanceAtlas, probeOffsets, linearSampler);
                intEnv = BlendExteriorSkyFallback(hit.Position, intReflDir, intEnv, 1.0, env);

                internalReflection = transmittance * internalFresnel * intEnv;
                transmittance *= 1.0 - internalFresnel;
            }

            currDir = refractedExit;
            insideGlass = !insideGlass;
            if (insideGlass)
            {
                absorbCoeff = max(1.0 - hitMat.Albedo, 0.01) * 0.014;
            }

            stepOrigin = hit.Position - exitGeo * RayOffset;
        }
    }

    if (!hitOpaque)
    {
        uint fallbackInst;
        uint fallbackPrim;
        float2 fallbackBary;
        float fallbackDist;
        if (TraceClosestHit(scene, stepOrigin, currDir, RayMaskOpaque, fallbackInst, fallbackPrim, fallbackBary,
                            fallbackDist))
        {
            hitOpaque = true;
            opaqueDist = fallbackDist;
            opaqueHit = ReconstructGeometryHit(fallbackInst, fallbackPrim, fallbackBary, vertices, indices, instances);
        }
    }

    if (hitOpaque)
    {
        if (dot(opaqueHit.Velocity, opaqueHit.Velocity) > 1e-7)
        {
            hitDynamic = true;
        }

        return internalReflection + transmittance * ShadeSecondaryHit(opaqueHit, currDir, opaqueDist, true, env, scene,
                                                                      materials, irradianceAtlas, distanceAtlas,
                                                                      probeOffsets, linearSampler);
    }

    return internalReflection + transmittance * EvaluateSky(currDir, env);
}
