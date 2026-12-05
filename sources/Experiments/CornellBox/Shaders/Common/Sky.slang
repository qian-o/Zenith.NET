#pragma once

#include "Math.slang"

float EvaluateHenyeyGreenstein(float chordSq, float g)
{
    float oneMinusGSq = (1.0 - g) * (1.0 - g);
    float ratio = oneMinusGSq / max(oneMinusGSq + g * chordSq, 1e-6);

    return ratio * sqrt(ratio);
}

float3 EvaluateSkyAmbient(float3 direction, SceneEnvironment env)
{
    float3 keyDir = env.KeyLightDirection;
    float up = saturate(direction.y);
    float3 gradient = lerp(env.SkyHorizonColor, env.SkyZenithColor, pow(up, 0.60));

    float keyAlign = saturate(dot(direction, keyDir));

    if (env.SunAtmosphereFactor > 0.02 && env.SunAtmosphereFactor < 0.85)
    {
        float2 dirXZ = normalize(direction.xz + float2(1e-5, 0.0));
        float2 keyXZ = normalize(keyDir.xz + float2(1e-5, 0.0));
        float sunAzimuthDot = dot(dirXZ, keyXZ);
        float antiSun = saturate(-sunAzimuthDot);
        float duskWeight = sin(saturate((env.SunAtmosphereFactor - 0.02) / 0.83) * PI);
        float venusDelta = (direction.y - 0.11) * (1.0 / 0.14);
        float venusBand = exp(-venusDelta * venusDelta) * (0.45 + 0.55 * antiSun);
        gradient += float3(0.24, 0.10, 0.28) * (venusBand * duskWeight * 0.45);
        gradient += env.KeyLightIrradiance * (pow(saturate(sunAzimuthDot), 2.5) * exp(-abs(direction.y) * 5.5) * 0.11);
    }

    float3 rawDelta = direction - keyDir;
    float chordSq = dot(rawDelta, rawDelta);
    if (env.IsLunarDisk)
    {
        float lunarInner = EvaluateHenyeyGreenstein(chordSq, 0.90) * 0.72;
        float lunarOuter = EvaluateHenyeyGreenstein(chordSq, 0.72) * 0.20 + Pow5(keyAlign) * 0.05;
        gradient += float3(0.46, 0.64, 0.98) * ((lunarInner + lunarOuter) * 0.34);
    }
    else
    {
        float mieNarrow = EvaluateHenyeyGreenstein(chordSq, 0.86) * 0.64;
        float mieBroad = EvaluateHenyeyGreenstein(chordSq, 0.58) * 0.16 + (keyAlign * keyAlign * keyAlign) * 0.08;
        gradient += env.KeyLightIrradiance * ((mieNarrow + mieBroad) * 0.115);
    }

    if (direction.y < 0.0)
    {
        gradient *= lerp(1.0, 0.25, saturate(-direction.y * 3.2));
    }

    return gradient;
}

float2 DirectionToEquirectUV(float3 dir)
{
    return float2(atan2(dir.z, dir.x) * (1.0 / TwoPI) + 0.5, acos(clamp(dir.y, -1.0, 1.0)) * InvPI);
}

float3 EquirectUVToDirection(float2 uv)
{
    float phi = (uv.x - 0.5) * TwoPI;
    float theta = uv.y * PI;
    float sinTheta = sin(theta);

    return float3(sinTheta * cos(phi), cos(theta), sinTheta * sin(phi));
}

float3 SampleSkyEnvironment(Texture2D<float4> skyLut, SamplerState skySampler, float3 dir, float roughness)
{
    float normRough = saturate((roughness - 0.03) * (1.0 / 0.97));
    float mipLevel = pow(normRough, 0.78) * 5.0;

    return skyLut.SampleLevel(skySampler, DirectionToEquirectUV(dir), mipLevel).rgb;
}

float DistributionGGXAniso(float NdotH, float TdotH, float BdotH, float ax, float az)
{
    float a2 = ax * az;
    float3 v = float3(az * TdotH, ax * BdotH, a2 * NdotH);
    float v2 = dot(v, v);
    float w2 = a2 / max(v2, 1e-7);

    return a2 * w2 * w2 * InvPI;
}

float3 EvaluateStarLayer(float3 dir, float gridScale, float densityThreshold, float intensityScale,
                         float elapsedSeconds, bool isLutBake)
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
    float sizeRand = float((seed2 >> 16u) & 0xFFu) * (1.0 / 255.0);
    float sizeFactor = isLutBake ? lerp(0.13, 0.22, sizeRand) : lerp(0.09, 0.18, sizeRand);
    float falloff = 1.0 - smoothstep(0.0, sizeFactor, dist);
    falloff = falloff * falloff;

    float magBase = float((seed2 >> 24u) & 0xFFu) * (1.0 / 255.0);
    float magSq = magBase * magBase;
    float mag = magSq * magSq;
    float twinkle = 0.86 + 0.14 * sin(elapsedSeconds * lerp(1.2, 2.8, presence) + float(seed & 255u));
    float temp = float((seed >> 16u) & 0xFFu) * (1.0 / 255.0);
    float3 starColor = lerp(float3(1.00, 0.78, 0.58), float3(0.74, 0.86, 1.05), temp);

    return starColor * (falloff * (0.20 + 2.40 * mag) * twinkle * intensityScale);
}

void EvaluateOceanWaveField(float2 seaXZ, float elapsedSeconds, float footprint, float shoreWaveFade, out float2 slope,
                            out float crestHeight, out float3 unresolvedSlopeCov)
{
    static const float2 SwellDirs[6] = { float2(0.3420, 0.9397),  float2(-0.8192, 0.5736), float2(0.8660, 0.5000),
                                         float2(-0.4226, 0.9063), float2(0.6428, 0.7660),  float2(-0.9397, 0.3420) };

    static const float SwellK[6] = { 0.0024, 0.0050, 0.0105, 0.0220, 0.0460, 0.0960 };
    static const float SwellAmp[6] = { 0.046, 0.044, 0.041, 0.036, 0.030, 0.023 };
    static const float SwellSpeed[6] = { 0.36, -0.52, 0.74, -0.98, 1.32, 1.72 };

    const float WarpScale = 0.0018;
    const float WarpAmp = 28.0;
    float2 warpFlow = float2(elapsedSeconds * 0.014, -elapsedSeconds * 0.011);
    float3 warp = QuinticNoiseValAndGrad2D(seaXZ * WarpScale + warpFlow);
    float2 p = seaXZ + float2(warp.x - 0.5, 0.5 - warp.x) * WarpAmp;

    slope = 0.0;
    float swellSum = 0.0;
    unresolvedSlopeCov = 0.0;

    [unroll]
    for (int i = 0; i < 6; i++)
    {
        float k = SwellK[i];
        float kf = k * footprint;
        float bandFade = shoreWaveFade / (1.0 + kf * kf);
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

    const float ChopKA = 0.21;
    float chopRatioA = ChopKA * footprint;
    float chopFadeA = shoreWaveFade / (1.0 + chopRatioA * chopRatioA);
    if (chopFadeA > 0.01)
    {
        slope += SampleRotatedNoiseGrad2D(seaXZ, float2(0.8660, 0.5000), ChopKA,
                                          float2(elapsedSeconds * 0.26, -elapsedSeconds * 0.20)) *
                 (0.040 * chopFadeA);
    }

    unresolvedSlopeCov.xy += (0.5 * 0.040 * 0.040) * (1.0 - chopFadeA * chopFadeA);

    const float ChopKB = 0.48;
    float chopRatioB = ChopKB * footprint;
    float chopFadeB = shoreWaveFade / (1.0 + chopRatioB * chopRatioB);
    if (chopFadeB > 0.01)
    {
        slope += SampleRotatedNoiseGrad2D(seaXZ, float2(0.2588, 0.9659), ChopKB,
                                          float2(-elapsedSeconds * 0.34, elapsedSeconds * 0.29) + float2(11.3, -7.7)) *
                 (0.028 * chopFadeB);
    }

    unresolvedSlopeCov.xy += (0.5 * 0.028 * 0.028) * (1.0 - chopFadeB * chopFadeB);

    crestHeight = saturate(swellSum * 0.65 + 0.42);
}

float3 EvaluateSky(float3 direction, SceneEnvironment env, float3 cameraForward, bool isLutBake)
{
    const float InvFbmNorm = 1.0 / 0.875;
    float starQuality = isLutBake ? 0.78 : 1.0;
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
            float stretchFactor = rawCosPsi >= 0.45 ? 1.0 / (cosPsi * (1.0 + cosPsi))
                                                    : (1.0 / cosPsi - 1.0) / max(1.0 - rawCosPsi * rawCosPsi, 1e-4);
            tangentDelta += projForward * (dot(tangentDelta, projForward) * stretchFactor);
            tangentDelta *= pow(cosPsi, -0.65);
        }
    }

    float rNorm = dot(direction, keyDir) > 0.0 ? length(tangentDelta) / sinRadius : 1e4;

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
            float neb = FbmNoise3D(galDir * float3(3.6, 3.6, 7.5) + float3(1.7, -2.3, 0.9)) * InvFbmNorm;
            float rift = smoothstep(0.42, 0.72,
                                    FbmNoise3D(galDir * float3(7.4, 7.4, 14.0) + float3(-4.1, 3.3, 2.6)) * InvFbmNorm);
            gradient +=
                band * neb * (1.0 - 0.55 * rift) * float3(0.034, 0.048, 0.092) * (env.StarIntensity * horizonVis);
        }

        float effectiveStarVis = starQuality * smoothstep(0.95, 2.6, rNorm);
        if (effectiveStarVis > 0.001)
        {
            float3 stars = EvaluateStarLayer(direction, 138.0, 0.945, 1.35, env.ElapsedSeconds, isLutBake) +
                           EvaluateStarLayer(direction, 275.0, 0.920, 0.65, env.ElapsedSeconds + 13.7, isLutBake);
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
        float diskAlpha = 1.0 - (isLutBake ? smoothstep(0.88, 1.10, rNorm) : smoothstep(0.95, 1.04, rNorm));

        if (env.IsLunarDisk)
        {
            float3 lunarGlow = float3(0.72, 0.85, 1.12) * (innerSkirt * 0.62 + ciliaryHalo * 0.30 + wideAureole * 0.11);
            gradient += lunarGlow;

            if (diskAlpha > 0.0)
            {
                float3 diskRight;
                float3 diskUp;
                BuildOrthonormalBasis(keyDir, diskRight, diskUp);
                float2 diskUV = float2(dot(tangentDelta, diskRight), dot(tangentDelta, diskUp)) / sinRadius;
                float r2 = saturate(rNorm * rNorm);
                float z = sqrt(max(1.0 - r2, 0.0));
                float maria = FbmNoise2D(diskUV * 2.0 + float2(1.4, -0.8)) * InvFbmNorm;
                float crater = FbmNoise2D(diskUV * 5.8 + float2(-2.1, 3.2)) * InvFbmNorm;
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
            gradient += solarGlow;

            if (diskAlpha > 0.0)
            {
                float mu = sqrt(max(1.0 - saturate(rNorm * rNorm), 0.0));
                float limbProfile = pow(max(mu, 0.06), 0.42);
                float3 coreRadiance = lerp(float3(42.0, 36.5, 28.0), float3(36.0, 18.5, 6.4), duskT);
                float3 limbRadiance = lerp(float3(17.5, 13.0, 7.8), float3(13.5, 4.6, 1.05), duskT);
                float3 sunDisk = lerp(limbRadiance, coreRadiance, limbProfile);
                if (isLutBake)
                {
                    sunDisk = min(sunDisk, float3(28.0));
                }

                gradient += sunDisk * diskAlpha;
            }
        }
    }

    if (env.CloudCoverage > 0.01 && direction.y > 0.014)
    {
        float2 wind = env.ElapsedSeconds * float2(0.0085, 0.0042);
        float2 cloudUV = direction.xz / (direction.y + 0.13);
        float n1 = FbmNoise2D(cloudUV * 0.45 + wind) * InvFbmNorm;
        float n2 = FbmNoise2D(cloudUV * 1.25 - wind * 0.55) * InvFbmNorm;
        float cloudField = n1 * 0.68 + n2 * 0.32;
        float threshold = lerp(0.58, 0.30, env.CloudCoverage);
        float cumulus = smoothstep(threshold, threshold + 0.24, cloudField);
        float cirrusNoise =
            FbmNoise2D(float2(cloudUV.x * 0.26 + env.ElapsedSeconds * 0.004, cloudUV.y * 0.95)) * InvFbmNorm;
        float cirrus = smoothstep(0.56, 0.84, cirrusNoise);
        float horizFade = smoothstep(0.018, 0.085, direction.y);
        float cloudAlpha = saturate((cumulus * 0.86 + cirrus * 0.28) * horizFade * (env.IsLunarDisk ? 0.42 : 0.88));

        if (cloudAlpha > 0.005)
        {
            float diskBurnThrough = 1.0 - 0.82 * (1.0 - smoothstep(0.75, 1.85, rNorm));
            float nearDiskScatter = exp(-max(rNorm - 0.9, 0.0) * 0.55) * (1.0 - smoothstep(7.0, 11.0, rNorm));
            cloudAlpha *= diskBurnThrough;

            float cloudTop = saturate((n1 - 0.35) * 1.6 - (n2 - 0.5) * 0.3 + 0.48);
            float keyAlign2 = keyAlign * keyAlign;
            float keyAlign4 = keyAlign2 * keyAlign2;
            float silver = (keyAlign4 * keyAlign4) * 0.65 + keyAlign2 * 0.18;
            float3 cloudLit;
            if (env.IsLunarDisk)
            {
                cloudLit = lerp(float3(0.014, 0.022, 0.044), float3(0.062, 0.092, 0.155), cloudTop) +
                           float3(0.11, 0.16, 0.28) * silver + float3(0.20, 0.30, 0.52) * nearDiskScatter;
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

    if (direction.y < 0.085)
    {
        float3 horizonHaze = EvaluateSkyAmbient(normalize(float3(direction.x, 0.002, direction.z)), env);
        float2 horizDir = normalize(direction.xz + float2(1e-6, 0.0));
        float dayFactor = saturate(env.SunAtmosphereFactor * 1.15);

        float ridgeHeight = 0.0;
        float coastY = 0.0;
        float3 ridgeColor = horizonHaze;
        if (direction.y > -0.18)
        {
            float distantRidge = 0.018 + 0.048 * (FbmNoise2D(horizDir * 2.4 + float2(-1.9, 0.9)) * InvFbmNorm);
            float farRidge = 0.008 + 0.040 * (FbmNoise2D(horizDir * 4.4 + float2(1.1, 2.7)) * InvFbmNorm);
            float nearRidge = 0.001 + 0.024 * (FbmNoise2D(horizDir * 8.6 + float2(6.4, 8.3)) * InvFbmNorm);
            ridgeHeight = max(distantRidge, max(farRidge, nearRidge));
            coastY = (-0.0002 - saturate((nearRidge - 0.005) * 55.0) * 0.0020) * smoothstep(-0.14, -0.05, direction.y);

            float evalY = max(direction.y, 0.0);
            float nearMask = 1.0 - smoothstep(nearRidge - 0.0025, nearRidge + 0.0025, evalY);
            float midMask = 1.0 - smoothstep(farRidge - 0.0025, farRidge + 0.0025, evalY);

            float3 ridgeAlbedo;
            if (env.IsLunarDisk)
            {
                ridgeAlbedo = lerp(lerp(float3(0.019, 0.030, 0.058), float3(0.014, 0.022, 0.044), midMask),
                                   float3(0.008, 0.013, 0.028), nearMask);
            }
            else
            {
                float3 dayRidge = lerp(lerp(float3(0.24, 0.36, 0.54), float3(0.16, 0.26, 0.42), midMask),
                                       float3(0.09, 0.17, 0.30), nearMask);
                float3 duskRidge = lerp(lerp(float3(0.36, 0.21, 0.27), float3(0.25, 0.15, 0.23), midMask),
                                        float3(0.15, 0.085, 0.16), nearMask);
                ridgeAlbedo = lerp(duskRidge, dayRidge, dayFactor);
            }

            float mistBlend = lerp(lerp(0.72, 0.50, midMask), 0.28, nearMask);
            ridgeColor = lerp(ridgeAlbedo, horizonHaze, mistBlend);

            if (direction.y > coastY - 0.0026 && direction.y < ridgeHeight + 0.002)
            {
                float ridgeMask = 1.0 - smoothstep(ridgeHeight - 0.0025, ridgeHeight + 0.0018, direction.y);
                gradient = lerp(gradient, ridgeColor, ridgeMask);
            }
        }

        float shoreTop = coastY + 0.0018;
        if (direction.y < shoreTop)
        {
            const float OceanEyeHeight = 42.0;
            const float HorizonCurvature = 0.0055;
            const float ShoreDistance = OceanEyeHeight / HorizonCurvature;
            float rawDownY = max(coastY - direction.y, 0.0);
            float effDownY = rawDownY + HorizonCurvature;
            float seaDist = OceanEyeHeight / effDownY;
            float2 seaXZ = direction.xz * seaDist;
            float footprint = (seaDist / effDownY) * 0.00052 / starQuality;
            float shoreWaveFade = smoothstep(0.0, 0.011, rawDownY);

            float2 seaSlope;
            float crestHeight;
            float3 unresolvedSlopeCov;
            EvaluateOceanWaveField(seaXZ, env.ElapsedSeconds, footprint, shoreWaveFade, seaSlope, crestHeight,
                                   unresolvedSlopeCov);
            float3 seaN = normalize(float3(-seaSlope.x, 1.0, -seaSlope.y));

            float3 horizT = float3(horizDir.x, 0.0, horizDir.y);
            float2 u = horizDir;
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
            float seaFresnel = lerp(0.02, grazingMax, Pow5(1.0 - NdotV));

            float3 reflDir = reflect(direction, seaN);
            reflDir.y = max(reflDir.y, 0.004) + max(-reflDir.y, 0.0) * 0.30;
            reflDir = normalize(reflDir);
            float3 seaRefl = EvaluateSkyAmbient(reflDir, env);

            if (env.CloudCoverage > 0.01 && reflDir.y > 0.02)
            {
                float2 wind = env.ElapsedSeconds * float2(0.0085, 0.0042);
                float2 cloudUV = reflDir.xz / (reflDir.y + 0.16);
                float cn = FbmNoise2D(cloudUV * 0.45 + wind) * InvFbmNorm;
                float cAlpha = smoothstep(lerp(0.58, 0.32, env.CloudCoverage), 0.84, cn) *
                               smoothstep(0.02, 0.14, reflDir.y) * (env.IsLunarDisk ? 0.24 : 0.42);
                float3 cloudTint = env.IsLunarDisk ? float3(0.045, 0.068, 0.115)
                                                   : lerp(env.SkyHorizonColor * 0.85, float3(0.96, 0.96, 0.94),
                                                          saturate(env.SunAtmosphereFactor * 0.85));
                seaRefl = lerp(seaRefl, cloudTint, cAlpha);
            }

            if (ridgeHeight > 0.001)
            {
                float occluderHeight =
                    (OceanEyeHeight + ShoreDistance * ridgeHeight) / max(ShoreDistance - seaDist + 320.0, 320.0);
                float mountainRefl = 1.0 - smoothstep(occluderHeight * 0.65, occluderHeight + 0.012, reflDir.y);
                seaRefl = lerp(seaRefl, ridgeColor * 0.92, mountainRefl * 0.98);
            }

            float depthGrad = saturate(rawDownY * 5.0);
            float3 waterBody;
            if (env.IsLunarDisk)
            {
                waterBody = lerp(float3(0.0028, 0.0062, 0.0155), float3(0.0012, 0.0032, 0.0092), depthGrad);
            }
            else
            {
                float3 daySea = lerp(float3(0.016, 0.064, 0.125), float3(0.007, 0.032, 0.074), depthGrad);
                float3 duskSea = lerp(float3(0.034, 0.030, 0.062), float3(0.016, 0.018, 0.040), depthGrad);
                waterBody = lerp(duskSea, daySea, dayFactor);
            }

            float seaTransmittance = exp(-seaDist * 0.00026);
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

                float shoreCalm = ridgeHeight > 0.001 ? smoothstep(0.0, ridgeHeight * 0.55, rawDownY) : 1.0;
                float glitterExtinction =
                    seaTransmittance * smoothstep(0.0, 0.0045, rawDownY) * lerp(0.32, 1.0, shoreCalm);
                float specTerm = dSpec * visSpec * NdotL * seaFresnel * glitterExtinction;
                float keyGain = env.IsLunarDisk ? 0.72 : 0.78;
                float peakClamp = env.IsLunarDisk ? lerp(1.1, 1.95, starQuality) : lerp(2.2, 5.0, starQuality);
                glitter = min(env.KeyLightIrradiance * (specTerm * keyGain), float3(peakClamp));

                float distFade = saturate(1.0 - exp(-seaDist * 0.00055));
                float backLit = pow(saturate(dot(float2(L.x, L.z), direction.xz) * 0.5 + 0.5), 2.2);
                float crestScatter =
                    crestHeight * (1.0 - seaFresnel) * (0.28 + 0.72 * backLit) * (1.0 - distFade * 0.65);
                float3 sssColor = env.IsLunarDisk
                                      ? float3(0.004, 0.015, 0.032)
                                      : lerp(float3(0.065, 0.075, 0.068), float3(0.018, 0.145, 0.165), dayFactor);
                waterBody += sssColor * (crestScatter * saturate(L.y * 2.5 + 0.25));
            }

            float shoreContact = exp(-rawDownY * 180.0);
            float ridgeHorizonFade = smoothstep(-0.18, -0.10, direction.y);
            float seaMist = lerp(1.0 - seaTransmittance, 1.0, shoreContact * 0.85);
            float mistRidgeWeight = lerp(0.96 * ridgeHorizonFade, 1.0, shoreContact);
            float3 mistTarget = lerp(horizonHaze, ridgeColor, mistRidgeWeight);
            float3 seaColor = lerp(lerp(waterBody, seaRefl, seaFresnel) + glitter, mistTarget, seaMist);
            gradient = lerp(gradient, seaColor, 1.0 - smoothstep(coastY - 0.0022, shoreTop, direction.y));
        }
    }

    return gradient;
}
