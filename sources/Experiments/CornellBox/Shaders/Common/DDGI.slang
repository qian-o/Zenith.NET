#pragma once

#include "Sky.slang"

float2 ComputeDDGIAtlasUV(uint probeIndex, float3 dir, uint interiorSize, float2 atlasSize)
{
    uint2 tile = uint2(probeIndex % DDGIAtlasColumns, probeIndex / DDGIAtlasColumns);
    float tileSize = float(interiorSize + 2u);
    float2 octUV = OctEncode(dir) * 0.5 + 0.5;
    float2 pixelPos = float2(tile) * tileSize + 1.0 + octUV * float(interiorSize);

    return pixelPos / atlasSize;
}

float3 SampleDDGICascade(float3 worldPos, float3 normal, float3 viewDir, float3 origin, float3 spacing, int3 counts,
                         uint probeOffset, float maxDistance, Texture2D<float4> irradianceAtlas,
                         Texture2D<float2> distanceAtlas, Texture2D<float4> probeOffsets, SamplerState linearSampler,
                         out float confidence)
{
    float3 bias = (normal * 0.75 + viewDir * 0.25) * (min(spacing.x, min(spacing.y, spacing.z)) * 0.14);
    float3 biasedPos = worldPos + bias;

    float3 gridCoord = (biasedPos - origin) / spacing;
    float3 clampedCoord = clamp(gridCoord, float3(0.0, 0.0, 0.0), float3(counts - 1) - 1e-4);
    int3 baseIdx = int3(floor(clampedCoord));
    float3 alpha = clampedCoord - float3(baseIdx);

    float3 sumIrradiance = 0.0;
    float sumWeight = 0.0;

    for (int i = 0; i < 8; i++)
    {
        int3 offset = int3(i & 1, (i >> 1) & 1, (i >> 2) & 1);
        int3 probeCoord = clamp(baseIdx + offset, int3(0, 0, 0), counts - 1);
        uint probeIndex = probeOffset + uint((probeCoord.z * counts.y + probeCoord.y) * counts.x + probeCoord.x);
        uint2 probeTile = uint2(probeIndex % DDGIAtlasColumns, probeIndex / DDGIAtlasColumns);

        float3 probePos = origin + float3(probeCoord) * spacing + probeOffsets.Load(int3(probeTile, 0)).xyz;
        float3 toProbe = probePos - worldPos;
        float3 dirToProbe = toProbe * rsqrt(max(dot(toProbe, toProbe), 1e-8));
        float3 biasedToProbe = probePos - biasedPos;
        float distBiasedSq = max(dot(biasedToProbe, biasedToProbe), 1e-8);
        float invDistBiased = rsqrt(distBiasedSq);
        float distToBiased = distBiasedSq * invDistBiased;
        float3 dirFromProbe = -biasedToProbe * invDistBiased;

        float3 trilinearVec = select(offset == 0, 1.0 - alpha, alpha);
        float weight = trilinearVec.x * trilinearVec.y * trilinearVec.z;

        float rawNdotP = dot(dirToProbe, normal);
        float wrapCos = saturate((rawNdotP + 1.0) * 0.5);
        float frontGate = smoothstep(-0.28, 0.06, rawNdotP);
        weight *= max((wrapCos * wrapCos * wrapCos) * lerp(0.04, 1.0, frontGate), 1e-4);

        float normDist = distToBiased / maxDistance;
        float2 distUV = ComputeDDGIAtlasUV(probeIndex, dirFromProbe, 14u, DDGIDistanceAtlasSize);
        float2 meanStats = distanceAtlas.SampleLevel(linearSampler, distUV, 0).xy;
        float meanDist = meanStats.x;
        if (normDist > meanDist)
        {
            float clampedMean = max(meanDist, 0.0);
            float minVariance = 0.0020 + 0.012 * clampedMean * clampedMean;
            float variance = max(meanStats.y - meanDist * meanDist, minVariance);
            float diff = normDist - meanDist;
            float chebyshev = variance / (variance + diff * diff);
            weight *= max(chebyshev * chebyshev, 0.0);
        }

        if (weight > 1e-5)
        {
            float2 irrUV = ComputeDDGIAtlasUV(probeIndex, normal, 6u, DDGIIrradianceAtlasSize);
            float4 probeIrr = irradianceAtlas.SampleLevel(linearSampler, irrUV, 0);
            weight *= probeIrr.w;

            if (weight > 1e-5)
            {
                sumIrradiance += sqrt(max(probeIrr.rgb, 0.0)) * weight;
                sumWeight += weight;
            }
        }
    }

    confidence = saturate(sumWeight);
    if (sumWeight <= 1e-5)
    {
        return 0.0;
    }

    float3 result = sumIrradiance / sumWeight;

    return result * result;
}

float3 SampleDDGIIrradiance(float3 worldPos, float3 normal, float3 viewDir, SceneEnvironment env,
                            Texture2D<float4> irradianceAtlas, Texture2D<float2> distanceAtlas,
                            Texture2D<float4> probeOffsets, SamplerState linearSampler)
{
    bool insideSanctuary = abs(worldPos.x) <= 292.0 && worldPos.y >= -5.0 && worldPos.y <= 562.0 &&
                           worldPos.z >= -5.0 && worldPos.z <= 562.0;
    float2 marginMinXZ = worldPos.xz - DDGICascade0Origin.xz;
    float3 cascade0Max = DDGICascade0Origin + float3(DDGICascade0Counts - 1) * DDGICascade0Spacing;
    float3 marginMax = cascade0Max - worldPos;
    float minMargin = min(min(marginMinXZ.x, marginMax.x), min(marginMax.y, min(marginMinXZ.y, marginMax.z)));
    float blend0 = insideSanctuary ? 1.0 : smoothstep(-20.0, 72.0, minMargin);

    float3 irr0 = 0.0;
    float conf0 = 0.0;
    if (blend0 > 0.001)
    {
        irr0 = SampleDDGICascade(worldPos, normal, viewDir, DDGICascade0Origin, DDGICascade0Spacing, DDGICascade0Counts,
                                 0u, DDGICascade0MaxDistance, irradianceAtlas, distanceAtlas, probeOffsets,
                                 linearSampler, conf0);
        if ((insideSanctuary && conf0 > 0.02) || (blend0 >= 0.999 && conf0 > 0.05))
        {
            return irr0;
        }
    }

    float conf1 = 0.0;
    float3 irr1 = SampleDDGICascade(worldPos, normal, viewDir, DDGICascade1Origin, DDGICascade1Spacing,
                                    DDGICascade1Counts, DDGICascade0Probes, DDGICascade1MaxDistance, irradianceAtlas,
                                    distanceAtlas, probeOffsets, linearSampler, conf1);

    float w0 = blend0 * saturate(conf0 / 0.05);
    float3 irr = lerp(irr1, irr0, w0);
    float totalConf = lerp(conf1, conf0, w0);

    if (totalConf < 0.08)
    {
        irr = lerp(EvaluateSkyAmbient(normal, env) * 0.16, irr, saturate(totalConf / 0.08));
    }

    return irr;
}
