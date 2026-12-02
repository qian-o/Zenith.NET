#include "Common.slang"

static const float MaxReflectionRoughness = 0.58;
static const float MirrorRoughnessThreshold = 0.036;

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
    float falloff = 1.0 - smoothstep(0.0, sizeFactor, dist);
    falloff = falloff * falloff;

    float mag = pow(float((seed2 >> 24u) & 0xFFu) * (1.0 / 255.0), 4.0);
    float twinkle = 0.86 + 0.14 * sin(elapsedSeconds * lerp(1.2, 2.8, presence) + float(seed & 255u));
    float temp = float((seed >> 16u) & 0xFFu) * (1.0 / 255.0);
    float3 starColor = lerp(float3(1.00, 0.78, 0.58), float3(0.74, 0.86, 1.05), temp);

    return starColor * (falloff * (0.20 + 2.40 * mag) * twinkle * intensityScale);
}

void EvaluateOceanWaveField(float2 seaXZ, float elapsedSeconds, float footprint, out float2 slope,
                            out float crestHeight, out float3 unresolvedSlopeCov)
{
    static const float2 SwellDirs[6] = {
        float2(0.3420, 0.9397),
        float2(-0.8192, 0.5736),
        float2(0.8660, 0.5000),
        float2(-0.4226, 0.9063),
        float2(0.6428, 0.7660),
        float2(-0.9397, 0.3420)
    };
    static const float SwellK[6] = { 0.0024, 0.0050, 0.0105, 0.0220, 0.0460, 0.0960 };
    static const float SwellAmp[6] = { 0.046, 0.044, 0.041, 0.036, 0.030, 0.023 };
    static const float SwellSpeed[6] = { 0.36, -0.52, 0.74, -0.98, 1.32, 1.72 };

    float warpScale = 0.0018;
    float warpAmp = 28.0;
    float2 warpFlow = float2(elapsedSeconds * 0.014, -elapsedSeconds * 0.011);
    float3 warp = QuinticNoiseValAndGrad2D(seaXZ * warpScale + warpFlow);
    float2 p = seaXZ + float2(warp.x - 0.5, 0.5 - warp.x) * warpAmp;

    slope = 0.0;
    float swellSum = 0.0;
    unresolvedSlopeCov = 0.0;

    [unroll]
    for (int i = 0; i < 6; i++)
    {
        float k = SwellK[i];
        float kf = k * footprint;
        float bandFade = 1.0 / (1.0 + kf * kf);
        float2 dir = SwellDirs[i];
        float phase = dot(p, dir) * k + elapsedSeconds * SwellSpeed[i] + float(i) * 1.9;
        float s = sin(phase);
        float c = cos(phase);
        float dw = c + 0.34 * s * c;
        float amp = SwellAmp[i];
        slope += dir * (amp * bandFade * dw);
        swellSum += (s + 0.17 * s * s) * bandFade * (0.26 - float(i) * 0.03);

        float lostVar = (0.5 * amp * amp) * (1.0 - bandFade * bandFade);
        unresolvedSlopeCov += float3(dir.x * dir.x, dir.y * dir.y, dir.x * dir.y) * lostVar;
    }

    float chopKA = 0.21;
    float chopFadeA = 1.0 / (1.0 + (chopKA * footprint) * (chopKA * footprint));
    if (chopFadeA > 0.01)
    {
        slope += SampleRotatedNoiseGrad2D(seaXZ, float2(0.8660, 0.5000), chopKA,
                                          float2(elapsedSeconds * 0.26, -elapsedSeconds * 0.20)) *
                 (0.040 * chopFadeA);
    }

    unresolvedSlopeCov.xy += (0.5 * 0.040 * 0.040) * (1.0 - chopFadeA * chopFadeA);

    float chopKB = 0.48;
    float chopFadeB = 1.0 / (1.0 + (chopKB * footprint) * (chopKB * footprint));
    if (chopFadeB > 0.01)
    {
        slope += SampleRotatedNoiseGrad2D(seaXZ, float2(0.2588, 0.9659), chopKB,
                                          float2(-elapsedSeconds * 0.34, elapsedSeconds * 0.29) + float2(11.3, -7.7)) *
                 (0.028 * chopFadeB);
    }

    unresolvedSlopeCov.xy += (0.5 * 0.028 * 0.028) * (1.0 - chopFadeB * chopFadeB);

    crestHeight = saturate(swellSum * 0.65 + 0.42);
}

float DistributionGGXAniso(float NdotH, float TdotH, float BdotH, float ax, float az)
{
    float a2 = ax * az;
    float3 v = float3(az * TdotH, ax * BdotH, a2 * NdotH);
    float v2 = dot(v, v);
    float w2 = a2 / max(v2, 1e-7);

    return a2 * w2 * w2 * InvPI;
}

float3 EvaluateSky(float3 direction, SceneEnvironment env, float starVisibility = 1.0, bool includeSolarDisk = true,
                   float3 cameraForward = float3(0.0, 0.0, 0.0))
{
    float3 keyDir = env.KeyLightDirection;
    float keyAlign = saturate(dot(direction, keyDir));
    float3 gradient = EvaluateSkyAmbient(direction, env);

    float diskCos = env.KeyLightCosRadius;
    float sinRadius = sqrt(max(1.0 - diskCos * diskCos, 1e-7));
    float3 rawDelta = direction - keyDir;
    float3 tangentDelta = rawDelta - keyDir * dot(rawDelta, keyDir);
    if (dot(cameraForward, cameraForward) > 0.5)
    {
        float rawCosPsi = dot(keyDir, cameraForward);
        if (rawCosPsi > 0.15)
        {
            float3 projForward = cameraForward - keyDir * rawCosPsi;
            float cosPsi = clamp(rawCosPsi, 0.45, 1.0);
            float stretchFactor = rawCosPsi >= 0.45
                                      ? 1.0 / (cosPsi * (1.0 + cosPsi))
                                      : (1.0 / cosPsi - 1.0) / max(1.0 - rawCosPsi * rawCosPsi, 1e-4);
            tangentDelta += projForward * (dot(tangentDelta, projForward) * stretchFactor);
            tangentDelta *= pow(cosPsi, -0.65);
        }
    }

    float3 diskRight;
    float3 diskUp;
    BuildOrthonormalBasis(keyDir, diskRight, diskUp);
    float2 diskUV = float2(dot(tangentDelta, diskRight), dot(tangentDelta, diskUp)) / sinRadius;
    float rNorm = dot(direction, keyDir) > 0.0 ? length(diskUV) : 1e4;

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

        float effectiveStarVis = saturate(starVisibility) * (includeSolarDisk ? smoothstep(0.95, 2.6, rNorm) : 1.0);
        if (effectiveStarVis > 0.001)
        {
            float3 stars = EvaluateStarLayer(direction, 138.0, 0.945, 1.35, env.ElapsedSeconds) +
                           EvaluateStarLayer(direction, 275.0, 0.920, 0.65, env.ElapsedSeconds + 13.7);
            gradient += stars * (env.StarIntensity * horizonVis * effectiveStarVis);
        }
    }

    if (rNorm < 12.0)
    {
        float outerWindow = 1.0 - smoothstep(8.5, 12.0, rNorm);
        float dRim = max(rNorm - 0.92, 0.0);
        float innerSkirt = exp(-dRim * 2.75) * outerWindow;
        float ciliaryHalo = (1.0 / pow(1.0 + dRim * dRim * 1.75, 1.35)) * outerWindow;
        float wideAureole = exp(-max(rNorm - 1.0, 0.0) * 0.42) * outerWindow;
        float diskAlpha = includeSolarDisk ? (1.0 - smoothstep(0.95, 1.04, rNorm)) : 0.0;

        if (env.IsLunarDisk)
        {
            float3 lunarGlow =
                float3(0.72, 0.85, 1.12) * (innerSkirt * 0.62 + ciliaryHalo * 0.30 + wideAureole * 0.11);
            gradient += includeSolarDisk ? lunarGlow : lunarGlow * 0.75;

            if (diskAlpha > 0.0)
            {
                float r2 = saturate(dot(diskUV, diskUV));
                float z = sqrt(max(1.0 - r2, 0.0));
                float maria = FbmNoise2D(diskUV * 2.0 + float2(1.4, -0.8)) / 0.875;
                float crater = FbmNoise2D(diskUV * 5.8 + float2(-2.1, 3.2)) / 0.875;
                float surfaceVar = lerp(0.60, 1.06, smoothstep(0.32, 0.64, maria)) * lerp(0.90, 1.08, crater);
                float detailFade = 1.0 - 0.52 * smoothstep(0.72, 0.98, rNorm);
                float albedoTex = lerp(1.0, surfaceVar, detailFade);
                float limb = lerp(1.0, pow(max(z, 0.15), 0.16), 0.32);
                float3 moonDisk = float3(0.90, 0.95, 1.05) * (2.95 * albedoTex * limb);
                gradient = lerp(gradient, moonDisk + lunarGlow * 0.35, diskAlpha);
            }
        }
        else
        {
            float duskT = saturate((0.85 - env.SunAtmosphereFactor) / 0.62);
            float3 skirtTint = lerp(float3(7.4, 6.2, 4.5), float3(6.8, 2.55, 0.62), duskT);
            float3 haloTint = lerp(float3(2.8, 2.3, 1.65), float3(2.65, 0.95, 0.25), duskT);
            float3 aureoleTint = env.KeyLightIrradiance * lerp(0.11, 0.15, duskT);
            float3 solarGlow = skirtTint * innerSkirt + haloTint * ciliaryHalo + aureoleTint * wideAureole;
            gradient += includeSolarDisk ? solarGlow : min(solarGlow * 0.65, float3(6.5));

            if (diskAlpha > 0.0)
            {
                float mu = sqrt(max(1.0 - saturate(dot(diskUV, diskUV)), 0.0));
                float limbProfile = pow(max(mu, 0.06), 0.42);
                float3 coreRadiance = lerp(float3(42.0, 36.5, 28.0), float3(36.0, 18.5, 6.4), duskT);
                float3 limbRadiance = lerp(float3(17.5, 13.0, 7.8), float3(13.5, 4.6, 1.05), duskT);
                float3 sunDisk = lerp(limbRadiance, coreRadiance, limbProfile);
                gradient += sunDisk * diskAlpha;
            }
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
            float diskBurnThrough = includeSolarDisk ? (1.0 - 0.82 * (1.0 - smoothstep(0.75, 1.85, rNorm))) : 1.0;
            float nearDiskScatter = exp(-max(rNorm - 0.9, 0.0) * 0.55) * (1.0 - smoothstep(7.0, 11.0, rNorm));
            cloudAlpha *= diskBurnThrough;

            float cloudTop = saturate((n1 - 0.35) * 1.6 - (n2 - 0.5) * 0.3 + 0.48);
            float silver = pow(keyAlign, 8.0) * 0.65 + pow(keyAlign, 2.0) * 0.18;
            float3 cloudLit;
            if (env.IsLunarDisk)
            {
                cloudLit = lerp(float3(0.016, 0.025, 0.048), float3(0.075, 0.108, 0.175), cloudTop) +
                           float3(0.18, 0.26, 0.42) * silver + float3(0.42, 0.58, 0.92) * nearDiskScatter;
            }
            else if (env.SunAtmosphereFactor > 0.7)
            {
                float3 cloudBase = float3(1.12, 1.12, 1.10);
                float3 cloudShadow = float3(0.16, 0.28, 0.52);
                cloudLit = lerp(cloudShadow, cloudBase + env.KeyLightIrradiance * (0.05 + 0.12 * silver), cloudTop) +
                           env.KeyLightIrradiance * (0.28 * nearDiskScatter);
            }
            else
            {
                float3 cloudBase =
                    lerp(env.SkyHorizonColor * 0.75, float3(1.15, 1.12, 1.08), env.SunAtmosphereFactor * 0.72 + 0.24);
                float3 cloudShadow =
                    lerp(env.SkyZenithColor * 0.72 + float3(0.10, 0.15, 0.24), env.SkyHorizonColor * 0.52, 0.40);
                cloudLit = lerp(cloudShadow, cloudBase + env.KeyLightIrradiance * (0.12 + 0.20 * silver), cloudTop) +
                           env.KeyLightIrradiance * (0.36 * nearDiskScatter);
            }

            gradient = lerp(gradient, cloudLit, cloudAlpha);
        }
    }

    float3 horizonHaze = EvaluateSkyAmbient(normalize(float3(direction.x, 0.002, direction.z)), env);

    float ridgeHeight = 0.0;
    float3 ridgeColor = horizonHaze;
    if (direction.y > -0.18 && direction.y < 0.085)
    {
        float2 horizDir = normalize(direction.xz + float2(1e-6, 0.0));
        float distantRidge = 0.018 + 0.048 * (FbmNoise2D(horizDir * 2.4 + float2(-1.9, 0.9)) / 0.875);
        float farRidge = 0.008 + 0.040 * (FbmNoise2D(horizDir * 4.4 + float2(1.1, 2.7)) / 0.875);
        float nearRidge = 0.001 + 0.024 * (FbmNoise2D(horizDir * 8.6 + float2(6.4, 8.3)) / 0.875);
        ridgeHeight = max(distantRidge, max(farRidge, nearRidge));

        float evalY = max(direction.y, 0.0);
        float nearMask = 1.0 - smoothstep(nearRidge - 0.0025, nearRidge + 0.0025, evalY);
        float midMask = 1.0 - smoothstep(farRidge - 0.0025, farRidge + 0.0025, evalY);

        float3 dayRidge = lerp(lerp(float3(0.24, 0.36, 0.54), float3(0.16, 0.26, 0.42), midMask),
                               float3(0.09, 0.17, 0.30), nearMask);
        float3 duskRidge = lerp(lerp(float3(0.36, 0.21, 0.27), float3(0.25, 0.15, 0.23), midMask),
                                float3(0.15, 0.085, 0.16), nearMask);
        float3 nightRidge = lerp(lerp(float3(0.019, 0.030, 0.058), float3(0.014, 0.022, 0.044), midMask),
                                 float3(0.008, 0.013, 0.028), nearMask);
        float3 ridgeAlbedo =
            env.IsLunarDisk ? nightRidge : lerp(duskRidge, dayRidge, saturate(env.SunAtmosphereFactor * 1.15));

        float mistBlend = lerp(lerp(0.66, 0.44, midMask), 0.22, nearMask);
        mistBlend = saturate(mistBlend + (1.0 - smoothstep(0.0, 0.022, evalY)) * 0.16);
        ridgeColor = lerp(ridgeAlbedo, horizonHaze, mistBlend);

        if (direction.y > -0.001 && direction.y < ridgeHeight + 0.002)
        {
            float ridgeMask = (1.0 - smoothstep(ridgeHeight - 0.0025, ridgeHeight + 0.0018, direction.y)) *
                              smoothstep(-0.0008, 0.0006, direction.y);
            gradient = lerp(gradient, ridgeColor, ridgeMask);
        }
    }

    if (direction.y < 0.0008)
    {
        const float OceanEyeHeight = 42.0;
        const float HorizonCurvature = 0.0055;
        float rawDownY = max(-direction.y, 0.0);
        float effDownY = rawDownY + HorizonCurvature;
        float seaDist = OceanEyeHeight / effDownY;
        float2 seaXZ = direction.xz * seaDist;
        float detailQuality = max(saturate(starVisibility), 0.20);
        float footprint = (seaDist / effDownY) * 0.00052 / detailQuality;

        float2 seaSlope;
        float crestHeight;
        float3 unresolvedSlopeCov;
        EvaluateOceanWaveField(seaXZ, env.ElapsedSeconds, footprint, seaSlope, crestHeight, unresolvedSlopeCov);
        float3 seaN = normalize(float3(-seaSlope.x, 1.0, -seaSlope.y));

        float3 horizT = normalize(float3(direction.x, 0.0, direction.z) + float3(1e-6, 0.0, 0.0));
        float2 u = horizT.xz;
        float2 b = float2(-u.y, u.x);
        float varT = u.x * u.x * unresolvedSlopeCov.x + u.y * u.y * unresolvedSlopeCov.y +
                     2.0 * u.x * u.y * unresolvedSlopeCov.z;
        float varB = b.x * b.x * unresolvedSlopeCov.x + b.y * b.y * unresolvedSlopeCov.y +
                     2.0 * b.x * b.y * unresolvedSlopeCov.z;
        float ax = clamp(sqrt(0.026 * 0.026 + 2.0 * max(varT, 0.0)) * 1.15, 0.026, 0.22);
        float az = clamp(sqrt(0.018 * 0.018 + 2.0 * max(varB, 0.0)) * 0.85, 0.018, 0.11);
        float unresolvedRough = sqrt(ax * az);

        float3 V = -direction;
        float NdotV = saturate(dot(seaN, V));
        float grazingMax = lerp(0.96, 0.72, saturate(unresolvedRough * 3.5));
        float seaFresnel = lerp(0.02, grazingMax, pow(1.0 - NdotV, 5.0));

        float3 reflDir = reflect(direction, seaN);
        reflDir.y = max(reflDir.y, 0.004) + max(-reflDir.y, 0.0) * 0.30;
        reflDir = normalize(reflDir);
        float3 seaRefl = EvaluateSkyAmbient(reflDir, env);

        if (env.CloudCoverage > 0.01 && reflDir.y > 0.02)
        {
            float2 wind = env.ElapsedSeconds * float2(0.0085, 0.0042);
            float2 cloudUV = reflDir.xz / (reflDir.y + 0.16);
            float cn = FbmNoise2D(cloudUV * 0.45 + wind) / 0.875;
            float cAlpha = smoothstep(lerp(0.58, 0.32, env.CloudCoverage), 0.84, cn) *
                           smoothstep(0.02, 0.14, reflDir.y) * (env.IsLunarDisk ? 0.24 : 0.42);
            float3 cloudTint = env.IsLunarDisk
                                   ? float3(0.045, 0.068, 0.115)
                                   : lerp(env.SkyHorizonColor * 0.85, float3(0.96, 0.96, 0.94),
                                          saturate(env.SunAtmosphereFactor * 0.85));
            seaRefl = lerp(seaRefl, cloudTint, cAlpha);
        }

        if (ridgeHeight > 0.001)
        {
            float mountainRefl =
                (1.0 - smoothstep(ridgeHeight * 0.40, ridgeHeight + 0.012, reflDir.y)) * saturate(ridgeHeight / 0.010);
            seaRefl = lerp(seaRefl, ridgeColor * 0.90, mountainRefl * 0.88);
        }

        float depthGrad = saturate(rawDownY * 5.0);
        float3 daySea = lerp(float3(0.016, 0.064, 0.125), float3(0.007, 0.032, 0.074), depthGrad);
        float3 duskSea = lerp(float3(0.034, 0.030, 0.062), float3(0.016, 0.018, 0.040), depthGrad);
        float3 nightSea = lerp(float3(0.0028, 0.0062, 0.0155), float3(0.0012, 0.0032, 0.0092), depthGrad);
        float3 waterBody =
            env.IsLunarDisk ? nightSea : lerp(duskSea, daySea, saturate(env.SunAtmosphereFactor * 1.15));

        float3 L = env.KeyLightDirection;
        float3 glitter = 0.0;
        if (L.y > 0.0)
        {
            float3 H = normalize(V + L);
            float NdotL = saturate(dot(seaN, L));
            float NdotH = max(dot(seaN, H), 0.0);

            float3 seaB = normalize(cross(seaN, horizT));
            float3 seaT = cross(seaB, seaN);

            float dSpec = DistributionGGXAniso(NdotH, dot(seaT, H), dot(seaB, H), ax, az);
            float visSpec = VisibilitySmithGGX(max(NdotV, 0.04), NdotL, unresolvedRough);

            float shoreCalm =
                ridgeHeight > 0.002 ? smoothstep(0.0, max(ridgeHeight * 0.55, 0.008), rawDownY + 0.001) : 1.0;
            float glitterExtinction = exp(-seaDist * 0.00026) * lerp(0.28, 1.0, shoreCalm);
            float specTerm = dSpec * visSpec * NdotL * seaFresnel * glitterExtinction;
            float keyGain = env.IsLunarDisk ? 0.72 : 0.78;
            float peakClamp =
                env.IsLunarDisk ? lerp(1.1, 1.95, saturate(starVisibility)) : lerp(2.2, 5.0, saturate(starVisibility));
            glitter = min(env.KeyLightIrradiance * (specTerm * keyGain), float3(peakClamp));

            float distFade = saturate(1.0 - exp(-seaDist * 0.00055));
            float backLit = pow(saturate(dot(float2(L.x, L.z), direction.xz) * 0.5 + 0.5), 2.2);
            float crestScatter = crestHeight * (1.0 - seaFresnel) * (0.28 + 0.72 * backLit) * (1.0 - distFade * 0.65);
            float3 sssColor = env.IsLunarDisk
                                  ? float3(0.004, 0.015, 0.032)
                                  : lerp(float3(0.065, 0.075, 0.068), float3(0.018, 0.145, 0.165),
                                         saturate(env.SunAtmosphereFactor * 1.15));
            waterBody += sssColor * (crestScatter * saturate(L.y * 2.5 + 0.25));
        }

        float seaMist = 1.0 - exp(-seaDist * 0.00026);
        float3 mistTarget = lerp(horizonHaze, ridgeColor, saturate(ridgeHeight / 0.012) * 0.88);
        float3 seaColor = lerp(lerp(waterBody, seaRefl, seaFresnel) + glitter, mistTarget, seaMist);
        gradient = lerp(gradient, seaColor, 1.0 - smoothstep(-0.0016, 0.0008, direction.y));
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

static const float3 EmeraldUrnCapsuleA = float3(-548.0, 125.2, 425.0);
static const float3 EmeraldUrnCapsuleB = float3(-548.0, 207.6, 425.0);
static const float EmeraldUrnCapsuleRadius = 38.0;

static const float AstrolabeCrystalRadius = 20.5;

static const float3 EastPrismCapsuleA = float3(548.0, 54.8, -364.0);
static const float3 EastPrismCapsuleB = float3(548.0, 124.0, -364.0);
static const float3 WestPrismCapsuleA = float3(-548.0, 54.8, -364.0);
static const float3 WestPrismCapsuleB = float3(-548.0, 124.0, -364.0);
static const float ForecourtPrismRadius = 21.0;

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
    transmittance = min(
        transmittance,
        EvaluateCapsuleSunTransmittance(lightDir, worldPos, GlassSphereCenter, GlassSphereCenter, GlassSphereRadius));
    transmittance = min(
        transmittance,
        EvaluateCapsuleSunTransmittance(lightDir, worldPos, EmeraldUrnCapsuleA, EmeraldUrnCapsuleB,
                                        EmeraldUrnCapsuleRadius));
    transmittance = min(
        transmittance,
        EvaluateCapsuleSunTransmittance(lightDir, worldPos, eastCrystalA, eastCrystalB, AstrolabeCrystalRadius));
    transmittance = min(
        transmittance,
        EvaluateCapsuleSunTransmittance(lightDir, worldPos, westCrystalA, westCrystalB, AstrolabeCrystalRadius));
    transmittance = min(
        transmittance,
        EvaluateCapsuleSunTransmittance(lightDir, worldPos, EastPrismCapsuleA, EastPrismCapsuleB,
                                        ForecourtPrismRadius));
    transmittance = min(
        transmittance,
        EvaluateCapsuleSunTransmittance(lightDir, worldPos, WestPrismCapsuleA, WestPrismCapsuleB,
                                        ForecourtPrismRadius));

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
    float petals = symmetry == 6u
                       ? (0.60 * pow(0.5 + 0.5 * cos(6.0 * phi + twist), 2.6) +
                          0.40 * pow(0.5 + 0.5 * cos(5.0 * phi - twist * 0.6), 3.0))
                       : pow(0.5 + 0.5 * cos(float(symmetry) * phi + twist), 3.0);
    float ring = exp(-pow((t - 0.24) / 0.14, 2.0));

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

float3 ShadeSecondaryHit(GeometryHit hit, float3 rayDir, float hitDistance, SceneEnvironment env,
                         RaytracingAccelerationStructure scene, StructuredBuffer<SceneMaterial> materials,
                         Texture2D<float4> irradianceAtlas, Texture2D<float2> distanceAtlas,
                         Texture2D<float4> probeOffsets, SamplerState linearSampler, float extraConeSpread = 0.0)
{
    SceneMaterial material = materials[hit.MaterialId];
    float3 albedo = material.Albedo;
    float roughness = max(material.Roughness, MinimumRoughness);

    float3 normal = dot(hit.Normal, rayDir) > 0.0 ? -hit.Normal : hit.Normal;
    float3 geoNormal = dot(hit.GeometricNormal, rayDir) > 0.0 ? -hit.GeometricNormal : hit.GeometricNormal;
    float cosInc = max(abs(dot(geoNormal, rayDir)), 0.22);
    float rayFootprint = hitDistance * max(0.0020, extraConeSpread);
    float coneWidth = rayFootprint / cosInc;
    float detailFade = saturate(1.0 - coneWidth * 0.16);

    if (material.PatternType != PatternSolid)
    {
        float fw = clamp(coneWidth / max(material.PatternScale, 0.001), 1e-4, 2.0);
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
    float3 F0 = ComputeMaterialF0(material, albedo);

    float3 keyDir = env.KeyLightDirection;
    float3 shadowOrigin = OffsetRayOrigin(hit.Position, geoNormal, keyDir);
    float sunVis =
        dot(normal, keyDir) > 0.0 ? (TraceVisibilityRay(scene, shadowOrigin, keyDir, RayMaxDistance) ? 1.0 : 0.0) : 0.0;

    float areaVis = IsCeilingLightPotentiallyVisible(hit.Position) &&
                            TraceCeilingPointVisibility(scene, hit.Position, geoNormal, normal, -0.2)
                        ? 1.0
                        : 0.0;

    float secNightVis = 1.0;
    if (env.NightLightIntensity > 0.001)
    {
        uint bestIdx = 0u;
        float bestScore = 0.0;
        float3 bestDir = 0.0;
        float bestDist = 0.0;
        for (uint i = 0u; i < NightLightCount; i++)
        {
            float3 lightDir;
            float lightDist;
            float atten = ComputeNightLightAttenuation(i, hit.Position, lightDir, lightDist);
            float score =
                atten > 0.0 ? atten * Luminance(NightLightFluxAndRadius[i].xyz) * saturate(dot(normal, lightDir)) : 0.0;
            if (score > bestScore)
            {
                bestScore = score;
                bestIdx = i;
                bestDir = lightDir;
                bestDist = lightDist;
            }
        }

        if (bestScore > 1e-8)
        {
            float3 lightOrigin = OffsetRayOrigin(hit.Position, geoNormal, bestDir);
            secNightVis = TraceVisibilityRay(scene, lightOrigin, bestDir, bestDist - NightLightShapeAndTrim[bestIdx].z)
                              ? 1.0
                              : 0.0;
        }
    }

    bool isWater = hit.MaterialId == WaterMaterialId;
    float3 surfaceAlbedo = isWater ? 0.0 : albedo;

    float3 sunDirect = 0.0;
    if (sunVis > 0.0)
    {
        float sunSpecScale = ComputeRefractiveSunTransmittance(keyDir, hit.Position, env.ElapsedSeconds);
        sunDirect = EvaluateDirectSunPBR(env, surfaceAlbedo, F0, roughness, metallic, clearcoat, clearcoatRoughness,
                                         normal, viewDir, sunSpecScale) *
                    sunVis;
    }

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
    float3 caustics =
        hasDiffuse ? EvaluateGlassCaustics(env, hit.Position, normal, sunVis, areaVis, secNightVis, kd * surfaceAlbedo)
                   : 0.0;
    float3 waterSubsurface =
        isWater ? (1.0 - F) * EvaluateWaterAnalyticalSubsurface(env, hit.Position, viewDir, sunVis, ddgiIrr) : 0.0;
    float3 emission =
        EvaluateMaterialEmission(hit.MaterialId, material, env, hit.Position, rayFootprint, viewDir);

    if (hit.MaterialId == WarmAccentStripMaterialId)
    {
        emission *= smoothstep(4.0, 22.0, hitDistance);
    }

    float3 color =
        max(sunDirect + ceilingDirect + indirectDiffuse + caustics, 0.0) + nightDirect + waterSubsurface + emission;

    if (metallic > 0.15 || clearcoat > 0.20 || isWater)
    {
        float3 reflDir = reflect(rayDir, normal);
        float effEnvRough = clearcoat > 0.25 ? clearcoatRoughness : roughness;
        float3 envDir = normalize(lerp(reflDir, normal, effEnvRough * effEnvRough));
        float3 envIrr = SampleDDGIIrradiance(hit.Position, envDir, viewDir, env, irradianceAtlas, distanceAtlas,
                                             probeOffsets, linearSampler);
        float3 envRadiance = BlendExteriorSkyFallback(hit.Position, reflDir, envIrr, 0.72, env);

        float3 baseAlbedo = (metallic > 0.15 || isWater) ? envSpec : 0.0;
        float3 specScale = baseAlbedo * (1.0 - coatSpec) + coatSpec;
        color += envRadiance * specScale;
    }

    return ApplyAerialPerspective(color, hitDistance, env);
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

float3 TraceExitingGlassRay(float3 origin, float3 rayDir, SceneEnvironment env, RaytracingAccelerationStructure scene,
                            StructuredBuffer<SceneVertex> vertices, StructuredBuffer<uint> indices,
                            StructuredBuffer<SceneMaterial> materials, StructuredBuffer<SceneInstance> instances,
                            Texture2D<float4> irradianceAtlas, Texture2D<float2> distanceAtlas,
                            Texture2D<float4> probeOffsets, SamplerState linearSampler, float extraConeSpread,
                            inout bool hitDynamic)
{
    uint hInst;
    uint hPrim;
    float2 hBary;
    float hDist;
    if (TraceClosestHit(scene, origin, rayDir, RayMaskOpaque, hInst, hPrim, hBary, hDist))
    {
        GeometryHit hit = ReconstructGeometryHit(hInst, hPrim, hBary, vertices, indices, instances);
        if (dot(hit.Velocity, hit.Velocity) > 1e-7)
        {
            hitDynamic = true;
        }

        return ShadeSecondaryHit(hit, rayDir, hDist, env, scene, materials, irradianceAtlas, distanceAtlas,
                                 probeOffsets, linearSampler, extraConeSpread);
    }

    return min(EvaluateSky(rayDir, env), float3(24.0));
}

float3 TraceGlassRefraction(float3 entryPos, float3 frontNormal, float3 incidentDir, SceneMaterial glassMat,
                            SceneEnvironment env, RaytracingAccelerationStructure scene,
                            StructuredBuffer<SceneVertex> vertices, StructuredBuffer<uint> indices,
                            StructuredBuffer<SceneMaterial> materials, StructuredBuffer<SceneInstance> instances,
                            Texture2D<float4> irradianceAtlas, Texture2D<float2> distanceAtlas,
                            Texture2D<float4> probeOffsets, SamplerState linearSampler, out bool hitDynamic,
                            float extraConeSpread = 0.0, bool allowSceneDispersion = false)
{
    hitDynamic = false;

    float3 absorbCoeff = max(1.0 - glassMat.Albedo, 0.01) * 0.014;
    float3 transmittance = 1.0;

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
    float3 internalReflection = 0.0;
    float3 dispersionDelta = 0.0;
    bool hitOpaque = false;
    bool exitedToSky = false;
    float opaqueDist = RayMaxDistance;
    GeometryHit opaqueHit = {};

    [loop]
    for (int step = 0; step < 8; step++)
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

        if (insideGlass)
        {
            float3 midPos = 0.5 * (stepOrigin + hit.Position);
            internalReflection +=
                transmittance * EvaluateCrystalInternalUplight(midPos, exitNormal, currDir, hDist, hitMat, env);
        }

        float nextEta = insideGlass ? max(hitMat.Ior, 1.0) : (1.0 / max(hitMat.Ior, 1.0));
        float3 nextDir = refract(currDir, exitNormal, nextEta);

        if (dot(nextDir, nextDir) < 1e-6)
        {
            if (insideGlass && env.NightLightIntensity > 0.001)
            {
                float3 uplight =
                    EvaluateCrystalInternalUplight(hit.Position, exitNormal, currDir, hDist, hitMat, env);
                internalReflection += transmittance * uplight * 0.45;
            }

            currDir = normalize(reflect(currDir, exitNormal));
            stepOrigin = OffsetRayOrigin(hit.Position, exitGeo, currDir);
        }
        else
        {
            float3 refractedExit = normalize(nextDir);
            if (insideGlass)
            {
                float dispStrength = hitMat.Albedo.g > hitMat.Albedo.r * 1.35 ? 0.011 : 0.018;
                dispersionDelta = (refractedExit - currDir) * dispStrength;
                float dispLenSq = dot(dispersionDelta, dispersionDelta);
                if (dispLenSq > 0.012 * 0.012)
                {
                    dispersionDelta *= 0.012 * rsqrt(dispLenSq);
                }

                if (step <= 2)
                {
                    float cosTransmitted = abs(dot(exitNormal, -refractedExit));
                    float internalFresnel = DielectricFresnelSchlick(cosTransmitted, nextEta);
                    float3 intReflDir = reflect(currDir, exitNormal);
                    float3 intEnv = SampleDDGIIrradiance(hit.Position, intReflDir, -currDir, env, irradianceAtlas,
                                                         distanceAtlas, probeOffsets, linearSampler);
                    intEnv = BlendExteriorSkyFallback(hit.Position, intReflDir, intEnv, 1.0, env);
                    float intScale = step == 0 ? 1.0 : 0.55;

                    internalReflection += transmittance * (internalFresnel * intScale) * intEnv;
                    transmittance *= 1.0 - internalFresnel;
                }
            }

            currDir = refractedExit;
            insideGlass = !insideGlass;
            if (insideGlass)
            {
                absorbCoeff = max(1.0 - hitMat.Albedo, 0.01) * 0.014;
                dispersionDelta = 0.0;
            }

            stepOrigin = hit.Position - exitGeo * RayOffset;
        }
    }

    if (!hitOpaque && !exitedToSky)
    {
        float3 fallbackRadiance = TraceExitingGlassRay(stepOrigin, currDir, env, scene, vertices, indices, materials,
                                                       instances, irradianceAtlas, distanceAtlas, probeOffsets,
                                                       linearSampler, extraConeSpread, hitDynamic);

        return internalReflection + transmittance * fallbackRadiance;
    }

    float dispLenSq = !insideGlass ? dot(dispersionDelta, dispersionDelta) : 0.0;
    if (hitOpaque)
    {
        if (dot(opaqueHit.Velocity, opaqueHit.Velocity) > 1e-7)
        {
            hitDynamic = true;
        }

        float3 centerRadiance = ShadeSecondaryHit(opaqueHit, currDir, opaqueDist, env, scene, materials,
                                                  irradianceAtlas, distanceAtlas, probeOffsets, linearSampler,
                                                  extraConeSpread);
        if (allowSceneDispersion && dispLenSq > 1.2e-5)
        {
            float radR = TraceExitingGlassRay(stepOrigin, normalize(currDir - dispersionDelta), env, scene, vertices,
                                              indices, materials, instances, irradianceAtlas, distanceAtlas,
                                              probeOffsets, linearSampler, extraConeSpread, hitDynamic)
                             .r;
            float radB = TraceExitingGlassRay(stepOrigin, normalize(currDir + dispersionDelta), env, scene, vertices,
                                              indices, materials, instances, irradianceAtlas, distanceAtlas,
                                              probeOffsets, linearSampler, extraConeSpread, hitDynamic)
                             .b;

            return internalReflection + transmittance * float3(radR, centerRadiance.g, radB);
        }

        return internalReflection + transmittance * centerRadiance;
    }

    if (dispLenSq > 1e-7)
    {
        float skyR = min(EvaluateSky(normalize(currDir - dispersionDelta), env).r, 24.0);
        float skyG = min(EvaluateSky(currDir, env).g, 24.0);
        float skyB = min(EvaluateSky(normalize(currDir + dispersionDelta), env).b, 24.0);

        return internalReflection + transmittance * float3(skyR, skyG, skyB);
    }

    return internalReflection + transmittance * min(EvaluateSky(currDir, env), float3(24.0));
}

float3 ShadeSecondaryGlassHit(GeometryHit rHit, float3 reflDir, SceneEnvironment env,
                              RaytracingAccelerationStructure scene, StructuredBuffer<SceneVertex> vertices,
                              StructuredBuffer<uint> indices, StructuredBuffer<SceneMaterial> materials,
                              StructuredBuffer<SceneInstance> instances, Texture2D<float4> irradianceAtlas,
                              Texture2D<float2> distanceAtlas, Texture2D<float4> probeOffsets,
                              SamplerState linearSampler, float extraConeSpread, out bool hitDynamic)
{
    SceneMaterial rMat = materials[rHit.MaterialId];
    float3 rNormal = dot(rHit.Normal, reflDir) > 0.0 ? -rHit.Normal : rHit.Normal;
    float3 rGeoNormal = dot(rHit.GeometricNormal, reflDir) > 0.0 ? -rHit.GeometricNormal : rHit.GeometricNormal;
    float3 viewDir = -reflDir;
    float rIor = max(rMat.Ior, 1.0);
    float rFresnel = DielectricFresnelSchlick(abs(dot(rNormal, viewDir)), rIor);

    float3 refractedGlass =
        TraceGlassRefraction(rHit.Position, rNormal, reflDir, rMat, env, scene, vertices, indices, materials, instances,
                             irradianceAtlas, distanceAtlas, probeOffsets, linearSampler, hitDynamic, extraConeSpread,
                             false);

    float3 secondaryRefl = reflect(reflDir, rNormal);
    float3 reflectedGlass = SampleDDGIIrradiance(rHit.Position, secondaryRefl, viewDir, env, irradianceAtlas,
                                                 distanceAtlas, probeOffsets, linearSampler);
    reflectedGlass = BlendExteriorSkyFallback(rHit.Position, secondaryRefl, reflectedGlass, 1.0, env);

    float glassRough = clamp(sqrt(rMat.Roughness * rMat.Roughness + extraConeSpread * extraConeSpread), 0.06, 1.0);
    float3 glassF0 = ComputeDielectricF0(rIor);
    float3 specGlint = 0.0;
    float3 keyDir = env.KeyLightDirection;
    if (dot(rNormal, keyDir) > 0.0)
    {
        float3 shadowOrigin = OffsetRayOrigin(rHit.Position, rGeoNormal, keyDir);
        if (TraceVisibilityRay(scene, shadowOrigin, keyDir, RayMaxDistance))
        {
            specGlint +=
                EvaluateDielectricSpecular(keyDir, rNormal, viewDir, glassRough, glassF0) * env.KeyLightIrradiance;
        }
    }

    if (IsCeilingLightPotentiallyVisible(rHit.Position) &&
        TraceCeilingPointVisibility(scene, rHit.Position, rGeoNormal, rNormal, 0.0))
    {
        specGlint += EvaluateAreaLightSpecular(env, rHit.Position, rNormal, viewDir, glassRough, glassF0) * 0.35;
    }

    specGlint = min(specGlint, float3(16.0));

    return lerp(refractedGlass, reflectedGlass, rFresnel) + specGlint;
}
