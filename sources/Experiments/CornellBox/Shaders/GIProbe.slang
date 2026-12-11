#include "Common/Shading.slang"

static const uint RayCountPerProbe = 32u;
static const float GoldenRatio = 1.61803398875;

struct GIProbeConstants
{
    private uint4 Config0;

    private uint4 Config1;

    SceneEnvironment Environment;

    DescriptorHandle<RaytracingAccelerationStructure> Scene;

    DescriptorHandle<StructuredBuffer<SceneVertex>> Vertices;

    DescriptorHandle<StructuredBuffer<uint>> Indices;

    DescriptorHandle<StructuredBuffer<SceneMaterial>> Materials;

    DescriptorHandle<StructuredBuffer<SceneInstance>> Instances;

    DescriptorHandle<Texture2D<float4>> PreviousIrradianceAtlas;

    DescriptorHandle<Texture2D<float2>> PreviousDistanceAtlas;

    DescriptorHandle<Texture2D<float4>> PreviousProbeOffsets;

    DescriptorHandle<WTexture2D<float4>> CurrentIrradianceAtlas;

    DescriptorHandle<WTexture2D<float2>> CurrentDistanceAtlas;

    DescriptorHandle<WTexture2D<float4>> CurrentProbeOffsets;

    DescriptorHandle<SamplerState> LinearSampler;

    DescriptorHandle<Texture2D<float4>> SkyLut;

    DescriptorHandle<SamplerState> SkySampler;

    property uint FrameIndex
    {
        get {
            return Config0.x;
        }
    }

    property float IrradianceHysteresis
    {
        get {
            return asfloat(Config0.y);
        }
    }

    property float DistanceHysteresis
    {
        get {
            return asfloat(Config0.z);
        }
    }

    property uint ProbeStride
    {
        get {
            return Config0.w;
        }
    }

    property uint ProbePhase
    {
        get {
            return Config1.x;
        }
    }
};

ConstantBuffer<GIProbeConstants> giProbe;

groupshared float3 sharedRayDir[RayCountPerProbe];
groupshared float3 sharedRayRadiance[RayCountPerProbe];
groupshared float sharedRayDistance[RayCountPerProbe];
groupshared float sharedSignedHitDist[RayCountPerProbe];
groupshared float3 sharedProbeOffset;
groupshared uint sharedBackfaceCount;
groupshared float3 sharedBasisTangent;
groupshared float3 sharedBasisBitangent;
groupshared float3 sharedBasisAxis;
groupshared float3 sharedIrrTile[6][6];
groupshared float2 sharedDistTile[14][14];

float3 GetProbeWorldPosition(uint probeIndex)
{
    if (probeIndex < DDGICascade0Probes)
    {
        int x = int(probeIndex % uint(DDGICascade0Counts.x));
        int y = int((probeIndex / uint(DDGICascade0Counts.x)) % uint(DDGICascade0Counts.y));
        int z = int(probeIndex / uint(DDGICascade0Counts.x * DDGICascade0Counts.y));

        return DDGICascade0Origin + float3(x, y, z) * DDGICascade0Spacing;
    }

    uint idx = probeIndex - DDGICascade0Probes;
    int x = int(idx % uint(DDGICascade1Counts.x));
    int y = int((idx / uint(DDGICascade1Counts.x)) % uint(DDGICascade1Counts.y));
    int z = int(idx / uint(DDGICascade1Counts.x * DDGICascade1Counts.y));

    return DDGICascade1Origin + float3(x, y, z) * DDGICascade1Spacing;
}

void ComputeProbeRotationBasis(uint frameIndex, uint probeIndex, out float3 tangent, out float3 bitangent,
                               out float3 axis)
{
    uint seed = PCGHash(probeIndex * 1973u + 26699u);
    uint seed2 = PCGHash(seed);
    uint seed3 = PCGHash(seed2);
    float frame = float(frameIndex & 1023u);
    float u1 = frac(float(seed >> 8u) * (1.0 / 16777216.0) + 0.7548776662 * frame);
    float u2 = frac(float(seed2 >> 8u) * (1.0 / 16777216.0) + 0.5698402910 * frame);
    float u3 = frac(float(seed3 >> 8u) * (1.0 / 16777216.0) + 0.6180339887 * frame);

    float cosA = cos(TwoPI * u1);
    float sinA = sin(TwoPI * u1);
    float cosB = cos(TwoPI * u2);
    float sinB = sin(TwoPI * u2);
    float cosC = 1.0 - 2.0 * u3;
    float sinC = sqrt(max(0.0, 1.0 - cosC * cosC));

    tangent = float3(cosA * cosB - sinA * sinB * cosC, sinA * cosB + cosA * sinB * cosC, sinB * sinC);
    bitangent = float3(-cosA * sinB - sinA * cosB * cosC, -sinA * sinB + cosA * cosB * cosC, cosB * sinC);
    axis = float3(sinA * sinC, -cosA * sinC, cosC);
}

float3 SphericalFibonacciDirection(uint rayIndex, uint rayCount)
{
    float fracIndex = (float(rayIndex) + 0.5) / float(rayCount);
    float z = 1.0 - 2.0 * fracIndex;
    float r = sqrt(max(0.0, 1.0 - z * z));
    float phi = TwoPI * frac(float(rayIndex) * GoldenRatio);

    return float3(r * cos(phi), r * sin(phi), z);
}

[shader("compute")]
[numthreads(32, 1, 1)]
void UpdateProbesCS(uint3 groupId: SV_GroupID, uint3 localId: SV_GroupThreadID)
{
    uint probeIndex = groupId.x * giProbe.ProbeStride + giProbe.ProbePhase;
    if (probeIndex >= DDGITotalProbes)
    {
        return;
    }

    uint tid = localId.x;
    uint2 tile = uint2(probeIndex % DDGIAtlasColumns, probeIndex / DDGIAtlasColumns);
    bool hasIrradianceHistory = giProbe.IrradianceHysteresis > 0.0;
    bool hasDistanceHistory = giProbe.DistanceHysteresis > 0.0;
    if (tid == 0u)
    {
        float3 basisTangent;
        float3 basisBitangent;
        float3 basisAxis;
        ComputeProbeRotationBasis(giProbe.FrameIndex, probeIndex, basisTangent, basisBitangent, basisAxis);

        sharedProbeOffset = hasDistanceHistory ? giProbe.PreviousProbeOffsets.Load(int3(tile, 0)).xyz : 0.0;
        sharedBackfaceCount = 0u;
        sharedBasisTangent = basisTangent;
        sharedBasisBitangent = basisBitangent;
        sharedBasisAxis = basisAxis;
    }

    GroupMemoryBarrierWithGroupSync();

    float3 probePos = GetProbeWorldPosition(probeIndex) + sharedProbeOffset;
    float3 baseDir = SphericalFibonacciDirection(tid, RayCountPerProbe);
    float3 rayDir =
        normalize(sharedBasisTangent * baseDir.x + sharedBasisBitangent * baseDir.y + sharedBasisAxis * baseDir.z);
    float maxDistance = (probeIndex < DDGICascade0Probes) ? DDGICascade0MaxDistance : DDGICascade1MaxDistance;

    uint instanceIndex;
    uint primitiveIndex;
    float2 barycentrics;
    float hitDistance;

    float3 rayRadiance = 0.0;
    float effectiveDistance = maxDistance;
    float signedHitDist = maxDistance;

    if (!TraceClosestHit(giProbe.Scene, probePos, rayDir, RayMaskOpaque, instanceIndex, primitiveIndex, barycentrics,
                         hitDistance))
    {
        rayRadiance = SampleSkyEnvironment(giProbe.SkyLut, giProbe.SkySampler, rayDir, 0.55);
    }
    else
    {
        GeometryHit hit = ReconstructGeometryHit(instanceIndex, primitiveIndex, barycentrics, giProbe.Vertices,
                                                 giProbe.Indices, giProbe.Instances);
        if (dot(hit.GeometricNormal, rayDir) > 0.0)
        {
            InterlockedAdd(sharedBackfaceCount, 1u);
            effectiveDistance = -0.2 * min(hitDistance, maxDistance);
            signedHitDist = -hitDistance;
        }
        else
        {
            effectiveDistance = min(hitDistance, maxDistance);
            signedHitDist = hitDistance;

            SceneMaterial material = giProbe.Materials[hit.MaterialId];
            float3 albedo = material.Albedo;
            float roughness = max(material.Roughness, MinimumRoughness);
            EvaluateSecondaryMaterial(material, hit.ObjectPosition, hit.LocalNormal, hitDistance * 0.03, albedo,
                                      roughness);

            float3 hitNormal = dot(hit.Normal, hit.GeometricNormal) < 0.0 ? -hit.Normal : hit.Normal;
            float3 keyDir = giProbe.Environment.KeyLightDirection;
            float3 shadowOrigin = OffsetRayOrigin(hit.Position, hit.GeometricNormal, keyDir);

            float sunNdotL = saturate(dot(hitNormal, keyDir));
            float sunVis = (sunNdotL > 0.0 && any(giProbe.Environment.KeyLightIrradiance > 1e-3) &&
                            TraceVisibilityRay(giProbe.Scene, shadowOrigin, keyDir, RayMaxDistance))
                               ? 1.0
                               : 0.0;

            float3 indirect = 0.0;
            if (hasIrradianceHistory)
            {
                indirect = SampleDDGIIrradiance(hit.Position, hitNormal, -rayDir, giProbe.Environment,
                                                giProbe.PreviousIrradianceAtlas, giProbe.PreviousDistanceAtlas,
                                                giProbe.PreviousProbeOffsets, giProbe.LinearSampler);
            }

            float3 rawRadiance;
            if (hit.MaterialId == WaterMaterialId)
            {
                float3 waterSub =
                    EvaluateWaterAnalyticalSubsurface(giProbe.Environment, hit.Position, -rayDir, sunVis, indirect);
                float3 waterRefl =
                    SampleSkyEnvironment(giProbe.SkyLut, giProbe.SkySampler, reflect(rayDir, hitNormal), 0.35) * 0.02;
                rawRadiance = waterSub + waterRefl;
            }
            else
            {
                float metallic = saturate(material.Metallic);
                float3 diffuseAlbedo = albedo * (1.0 - metallic);
                float3 directSun =
                    sunVis > 0.0 ? diffuseAlbedo * (InvPI * sunNdotL) * giProbe.Environment.KeyLightIrradiance : 0.0;

                float3 directCeiling = 0.0;
                if (IsCeilingLightPotentiallyVisible(hit.Position))
                {
                    float3 ceilIrradiance = EvaluateClippedQuadIrradiance(giProbe.Environment, hit.Position, hitNormal);
                    if (dot(ceilIrradiance, ceilIrradiance) > 1e-6 &&
                        TraceCeilingPointVisibility(giProbe.Scene, hit.Position, hit.GeometricNormal, hitNormal, -1.0))
                    {
                        directCeiling = diffuseAlbedo * ceilIrradiance;
                    }
                }

                float3 directNight =
                    EvaluateNightLightsSecondary(giProbe.Environment, hit.Position, hitNormal, diffuseAlbedo);
                float3 bounceGI = diffuseAlbedo * indirect;
                float3 metalSun =
                    sunVis > 0.0 ? (sunNdotL * InvPI * 0.35) * giProbe.Environment.KeyLightIrradiance : 0.0;
                float3 metalBounce = metallic > 0.05 ? albedo * (metallic * (indirect * 0.42 + metalSun)) : 0.0;

                bool isAnalyticalLight =
                    hit.MaterialId == CeilingLightMaterialId || hit.MaterialId == CrystalUplightMaterialId ||
                    hit.MaterialId == CofferLightMaterialId || hit.MaterialId == WarmAccentStripMaterialId;
                float3 emission = isAnalyticalLight ? 0.0
                                                    : EvaluateMaterialEmission(hit.MaterialId, material,
                                                                               giProbe.Environment, hit.Position);
                rawRadiance = directSun + directCeiling + directNight + bounceGI + metalBounce + emission;
            }

            rayRadiance = min(rawRadiance / (1.0 + Luminance(rawRadiance) * 0.032), float3(24.0));
        }
    }

    sharedRayDir[tid] = rayDir;
    sharedRayRadiance[tid] = rayRadiance;
    sharedRayDistance[tid] = effectiveDistance;
    sharedSignedHitDist[tid] = signedHitDist;
    GroupMemoryBarrierWithGroupSync();

    if (tid == 0u)
    {
        int closestBackIdx = -1;
        float closestBackDist = 1e9;
        int closestFrontIdx = -1;
        float closestFrontDist = 1e9;
        for (uint r = 0u; r < RayCountPerProbe; r++)
        {
            float d = sharedSignedHitDist[r];
            if (d < 0.0)
            {
                float absD = -d;
                if (absD < closestBackDist)
                {
                    closestBackDist = absD;
                    closestBackIdx = int(r);
                }
            }
            else if (d < closestFrontDist)
            {
                closestFrontDist = d;
                closestFrontIdx = int(r);
            }
        }

        float3 spacing = (probeIndex < DDGICascade0Probes) ? DDGICascade0Spacing : DDGICascade1Spacing;
        float minClearance = (probeIndex < DDGICascade0Probes) ? 12.0 : 20.0;
        float3 targetOffset = sharedProbeOffset * 0.98;
        if (sharedBackfaceCount > 1u && closestBackIdx >= 0)
        {
            targetOffset = sharedProbeOffset + sharedRayDir[closestBackIdx] * (closestBackDist + 5.0);
        }
        else if (sharedBackfaceCount == 0u && closestFrontIdx >= 0 && closestFrontDist < minClearance)
        {
            targetOffset =
                sharedProbeOffset - sharedRayDir[closestFrontIdx] * ((minClearance - closestFrontDist) * 0.35);
        }

        float3 maxOffset = spacing * 0.42;
        float3 rel = targetOffset / maxOffset;
        float relLen = length(rel);
        if (relLen > 1.0)
        {
            targetOffset /= relLen;
        }

        float3 nextOffset = lerp(sharedProbeOffset, targetOffset, hasDistanceHistory ? 0.12 : 0.70);
        giProbe.CurrentProbeOffsets.Store(tile, float4(nextOffset, 1.0));
    }

    float currValidity = 1.0 - smoothstep(3.0, 8.0, float(sharedBackfaceCount));

    for (uint k = tid; k < 36u; k += RayCountPerProbe)
    {
        int2 innerIrr = int2(k % 6u, k / 6u);
        float2 oct = ((float2(innerIrr) + 0.5) / 6.0) * 2.0 - 1.0;
        float3 texelDir = OctDecode(oct);

        float3 irrSum = 0.0;
        float wSum = 0.0;
        for (uint r = 0u; r < RayCountPerProbe; r++)
        {
            float w = max(0.0, dot(sharedRayDir[r], texelDir));
            if (w > 1e-4)
            {
                irrSum += sharedRayRadiance[r] * w;
                wSum += w;
            }
        }

        sharedIrrTile[innerIrr.y][innerIrr.x] = wSum > 1e-4 ? (irrSum / wSum) : 0.0;
    }

    GroupMemoryBarrierWithGroupSync();

    for (uint k = tid; k < 64u; k += RayCountPerProbe)
    {
        int2 localIrr = int2(k & 7u, k >> 3u);
        int2 wrappedIrr = OctBorderToInterior(localIrr, 6);
        float3 currIrr = sharedIrrTile[wrappedIrr.y][wrappedIrr.x];
        uint2 irrPixel = tile * 8u + uint2(localIrr);
        float3 blendedIrr = currIrr;
        float blendedValidity = currValidity;
        if (hasIrradianceHistory)
        {
            float4 prevIrr = giProbe.PreviousIrradianceAtlas.Load(int3(irrPixel, 0));
            blendedIrr = lerp(currIrr, prevIrr.rgb, giProbe.IrradianceHysteresis);
            blendedValidity = lerp(currValidity, prevIrr.w, giProbe.IrradianceHysteresis);
        }

        giProbe.CurrentIrradianceAtlas.Store(irrPixel, float4(blendedIrr, blendedValidity));
    }

    for (uint i = tid; i < 196u; i += RayCountPerProbe)
    {
        int2 innerDist = int2(i % 14u, i / 14u);
        float2 oct = ((float2(innerDist) + 0.5) / 14.0) * 2.0 - 1.0;
        float3 texelDir = OctDecode(oct);

        float2 distSum = 0.0;
        float wSum = 0.0;
        for (uint r = 0u; r < RayCountPerProbe; r++)
        {
            float cosW = max(0.0, dot(sharedRayDir[r], texelDir));
            if (cosW > 0.35)
            {
                float c2 = cosW * cosW;
                float c4 = c2 * c2;
                float w = c4 * c4 * c4 * c2;
                if (w > 1e-5)
                {
                    float normD = clamp(sharedRayDistance[r] / maxDistance, -0.25, 1.0);
                    distSum += float2(normD, normD * normD) * w;
                    wSum += w;
                }
            }
        }

        sharedDistTile[innerDist.y][innerDist.x] = wSum > 1e-5 ? (distSum / wSum) : float2(1.0, 1.0);
    }

    GroupMemoryBarrierWithGroupSync();

    for (uint j = tid; j < 256u; j += RayCountPerProbe)
    {
        int2 localDist = int2(j & 15u, j >> 4u);
        int2 wrappedDist = OctBorderToInterior(localDist, 14);
        float2 currDist = sharedDistTile[wrappedDist.y][wrappedDist.x];
        uint2 distPixel = tile * 16u + uint2(localDist);
        float2 blendedDist = currDist;
        if (hasDistanceHistory)
        {
            float2 prevDist = giProbe.PreviousDistanceAtlas.Load(int3(distPixel, 0)).xy;
            blendedDist = lerp(currDist, prevDist, giProbe.DistanceHysteresis);
        }

        giProbe.CurrentDistanceAtlas.Store(distPixel, blendedDist);
    }
}
