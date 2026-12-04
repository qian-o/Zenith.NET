#include "Common/Shading.slang"

static const float AoRadius = 150.0;
static const uint FlagResetAll = 1u << 0;
static const uint FlagResetLight = 1u << 1;

struct ShadowConstants
{
    float4x4 InverseJitteredViewProjection;

    private float4 CameraPositionAndFrame;

    private float4 PreviousCameraPositionAndPadding;

    private float4 RayTopLeftAndNight;

    private float4 RayStepXAndSoftCos;

    private float4 RayStepYAndReset;

    private float4 SizeAndJitterDelta;

    private float4 KeyLightDirectionAndPadding;

    DescriptorHandle<RaytracingAccelerationStructure> Scene;

    DescriptorHandle<Texture2D<float4>> AlbedoAndMaterial;

    DescriptorHandle<Texture2D<float4>> NormalAndRoughness;

    DescriptorHandle<Texture2D<float>> Depth;

    DescriptorHandle<Texture2D<float2>> MotionVectors;

    DescriptorHandle<Texture2D<float>> PreviousLinearDepth;

    DescriptorHandle<WTexture2D<float>> CurrentLinearDepth;

    DescriptorHandle<Texture2D<float4>> PreviousHistory;

    DescriptorHandle<WTexture2D<float4>> CurrentHistory;

    DescriptorHandle<Texture2D<float2>> PreviousHistoryLength;

    DescriptorHandle<WTexture2D<float2>> CurrentHistoryLength;

    DescriptorHandle<Texture2D<float4>> FilterInput;

    DescriptorHandle<Texture2D<float>> FilterLinearDepth;

    DescriptorHandle<Texture2D<float2>> FilterHistoryLength;

    DescriptorHandle<WTexture2D<float4>> FilterOutput;

    property float3 CameraPosition
    {
        get {
            return CameraPositionAndFrame.xyz;
        }
    }

    property uint FrameIndex
    {
        get {
            return asuint(CameraPositionAndFrame.w);
        }
    }

    property float3 PreviousCameraPosition
    {
        get {
            return PreviousCameraPositionAndPadding.xyz;
        }
    }

    property float3 CameraRayTopLeft
    {
        get {
            return RayTopLeftAndNight.xyz;
        }
    }

    property float NightLightIntensity
    {
        get {
            return RayTopLeftAndNight.w;
        }
    }

    property float3 CameraRayStepX
    {
        get {
            return RayStepXAndSoftCos.xyz;
        }
    }

    property float SoftKeyCosRadius
    {
        get {
            return RayStepXAndSoftCos.w;
        }
    }

    property float3 CameraRayStepY
    {
        get {
            return RayStepYAndReset.xyz;
        }
    }

    property uint Reset
    {
        get {
            return asuint(RayStepYAndReset.w);
        }
    }

    property uint Width
    {
        get {
            return asuint(SizeAndJitterDelta.x);
        }
    }

    property uint Height
    {
        get {
            return asuint(SizeAndJitterDelta.y);
        }
    }

    property float2 JitterDelta
    {
        get {
            return SizeAndJitterDelta.zw;
        }
    }

    property float3 KeyLightDirection
    {
        get {
            return KeyLightDirectionAndPadding.xyz;
        }
    }
};

ConstantBuffer<ShadowConstants> shadow;

groupshared uint sharedShadowTileActive;
groupshared float4 sharedShadowVal[16][16];
groupshared float4 sharedShadowNormalDepth[16][16];
groupshared float2 sharedShadowHist[16][16];
groupshared float4 sharedShadowInterm[10][10];
groupshared float4 sharedTraceSignal[8][8];
groupshared float4 sharedTraceNormalDepth[8][8];

float TraceAO(float3 origin, float3 normal, float u1, float u2)
{
    float phi = TwoPI * u1;
    float sinTheta = sqrt(u2);
    float cosTheta = sqrt(max(0.0, 1.0 - u2));

    float3 tangent;
    float3 bitangent;
    BuildOrthonormalBasis(normal, tangent, bitangent);
    float3 dir = normalize(tangent * (cos(phi) * sinTheta) + bitangent * (sin(phi) * sinTheta) + normal * cosTheta);

    RayDesc ray;
    ray.Origin = origin;
    ray.Direction = dir;
    ray.TMin = RayMinDistance;
    ray.TMax = AoRadius;

    RayQuery<RAY_FLAG_FORCE_OPAQUE | RAY_FLAG_SKIP_PROCEDURAL_PRIMITIVES> query;
    query.TraceRayInline(shadow.Scene, RAY_FLAG_NONE, RayMaskOpaque, ray);
    query.Proceed();

    if (query.CommittedStatus() == COMMITTED_NOTHING)
    {
        return 1.0;
    }

    float hitT = query.CommittedRayT();
    float contact = smoothstep(0.4, 18.0, hitT);
    float macro = saturate((hitT / AoRadius - 0.02) / 0.98);

    return lerp(0.18, 1.0, contact) * lerp(macro, sqrt(macro), 0.55);
}

float TraceNightLightSoftVis(uint lightIdx, float3 shadowOrigin, float u, float v)
{
    float3 lightPos = NightLightPosAndRange[lightIdx].xyz;
    float radius = NightLightFluxAndRadius[lightIdx].w;
    float4 shape = NightLightShapeAndTrim[lightIdx];
    float r = radius * sqrt(u);
    float a = TwoPI * v;

    float3 sampleTarget;
    if (shape.x > 0.5)
    {
        sampleTarget = lightPos + float3(cos(a) * r, 0.0, sin(a) * r);
    }
    else
    {
        float3 toCenter = lightPos - shadowOrigin;
        float3 lightT;
        float3 lightB;
        BuildOrthonormalBasis(normalize(toCenter), lightT, lightB);
        sampleTarget = lightPos + (lightT * cos(a) + lightB * sin(a)) * r;
    }

    float3 toSample = sampleTarget - shadowOrigin;
    float sampleDist = length(toSample);
    float3 sampleDir = toSample / max(sampleDist, 1e-4);

    return TraceVisibilityRay(shadow.Scene, shadowOrigin, sampleDir, sampleDist - shape.z) ? 1.0 : 0.0;
}

float3 SampleConeDirection(float3 axis, float cosRadius, float u, float v)
{
    float3 tangent;
    float3 bitangent;
    BuildOrthonormalBasis(axis, tangent, bitangent);
    float cosTheta = lerp(1.0, cosRadius, u);
    float sinTheta = sqrt(max(0.0, 1.0 - cosTheta * cosTheta));
    float phi = TwoPI * v;

    return normalize(axis * cosTheta + (tangent * cos(phi) + bitangent * sin(phi)) * sinTheta);
}

float TraceWaterFloorSunVis(float3 worldPos, float3 normal, float3 viewDir, float3 keyDir, float u, float v,
                            float uRange)
{
    if (keyDir.y <= 0.02)
    {
        return 0.0;
    }

    float3 refrDir;
    float2 minXZ;
    float2 maxXZ;
    float tCavity;
    float3 cavityPos;
    float3 cavityNormal;
    bool hitPier;
    IntersectPoolBasin(worldPos, normal, viewDir, -0.05, refrDir, minXZ, maxXZ, tCavity, cavityPos, cavityNormal,
                       hitPier);

    float3 waterSunDir = SampleConeDirection(keyDir, shadow.SoftKeyCosRadius, frac(u + 0.29), frac(v + 0.73));
    if (dot(cavityNormal, waterSunDir) <= 0.0)
    {
        return 0.0;
    }

    float rippleR = 2.2 * sqrt(uRange);
    float ripplePhi = TwoPI * frac(u + v);
    float3 jitteredCavityPos =
        cavityPos + float3(cos(ripplePhi) * rippleR, 0.0, sin(ripplePhi) * rippleR) * abs(cavityNormal.y);
    float3 entryPos = ComputePoolSunEntry(jitteredCavityPos, normal, waterSunDir);
    if (entryPos.x <= minXZ.x || entryPos.x >= maxXZ.x || entryPos.z <= minXZ.y || entryPos.z >= maxXZ.y ||
        IsOccludedByOuterPoolPier(jitteredCavityPos, entryPos))
    {
        return 0.0;
    }

    return TraceVisibilityRay(shadow.Scene, float3(entryPos.x, WaterSurfaceY + 0.08, entryPos.z), waterSunDir,
                              RayMaxDistance)
               ? 1.0
               : 0.0;
}

void ApplyNeighborhoodShockClamp(float meanVal, float devMargin, float clampedVal, float shockScale,
                                 float blendStrength, float maxShockHist, inout float prevVal, inout float histLen)
{
    float dev = abs(prevVal - meanVal) - devMargin;
    if (dev > 0.0)
    {
        float shock = saturate(dev * shockScale);
        prevVal = lerp(prevVal, clampedVal, shock * blendStrength);
        histLen = min(histLen, lerp(maxShockHist, 3.0, shock));
    }
}

[shader("compute")]
[numthreads(8, 8, 1)]
void TraceShadowCS(uint3 groupId: SV_GroupID, uint3 localId: SV_GroupThreadID)
{
    uint2 pixel = groupId.xy * 8u + localId.xy;
    bool inBounds = pixel.x < shadow.Width && pixel.y < shadow.Height;

    bool isSurface = false;
    bool isWater = false;
    bool isDynamic = false;
    float linearDepth = SkyLinearDepth;
    float3 worldPos = 0.0;
    float3 viewDir = float3(0.0, 0.0, 1.0);
    float3 normal = float3(0.0, 1.0, 0.0);
    float2 uv = 0.0;
    float2 renderSize = float2(shadow.Width, shadow.Height);
    float4 currentSignal = float4(1.0, 1.0, 1.0, 1.0);

    if (inBounds)
    {
        float deviceDepth = shadow.Depth.Load(int3(pixel, 0));
        if (deviceDepth >= 0.999999)
        {
            shadow.CurrentLinearDepth.Store(pixel, SkyLinearDepth);
            shadow.CurrentHistory.Store(pixel, float4(1.0, 1.0, 1.0, 1.0));
            shadow.CurrentHistoryLength.Store(pixel, float2(0.0, 0.0));
        }
        else
        {
            isSurface = true;
            uv = (float2(pixel) + 0.5) / renderSize;
            worldPos = ReconstructWorldPosition(uv, deviceDepth, shadow.InverseJitteredViewProjection);
            linearDepth = length(worldPos - shadow.CameraPosition);
            viewDir = (shadow.CameraPosition - worldPos) / max(linearDepth, 1e-4);

            float4 albedoMat = shadow.AlbedoAndMaterial.Load(int3(pixel, 0));
            uint materialId = DecodeMaterialId(albedoMat.a);
            isWater = materialId == WaterMaterialId;

            float4 normalRough = shadow.NormalAndRoughness.Load(int3(pixel, 0));
            normal = normalize(normalRough.xyz);
            isDynamic = normalRough.w < 0.0;

            float3 blueNoise = SampleSpatiotemporalBlueNoise(pixel, shadow.FrameIndex);
            float u = blueNoise.x;
            float v = blueNoise.y;
            float uRange = blueNoise.z;

            float grazingScale = clamp(1.0 / max(abs(dot(normal, viewDir)), 0.20), 1.0, 3.0);
            float bias = max(0.05, (linearDepth * 0.00035 + (linearDepth * linearDepth) * 1.5e-7) * grazingScale);
            float3 shadowOrigin = worldPos + normal * bias;

            float sunVis = 0.0;
            float3 keyDir = shadow.KeyLightDirection;
            if (dot(normal, keyDir) > 0.0)
            {
                float3 sunDir = SampleConeDirection(keyDir, shadow.SoftKeyCosRadius, u, v);
                sunVis = TraceVisibilityRay(shadow.Scene, shadowOrigin + keyDir * (bias * 0.35), sunDir, RayMaxDistance)
                             ? 1.0
                             : 0.0;
            }

            float areaVis = 0.0;
            if (isWater)
            {
                areaVis = TraceWaterFloorSunVis(worldPos, normal, viewDir, keyDir, u, v, uRange);
            }
            else if (IsCeilingLightPotentiallyVisible(worldPos))
            {
                bool belowCoffer = worldPos.y < 552.0;
                float areaU = frac(u + 0.61803399);
                float areaV = frac(v + 0.38196601);
                float3 lightSample = float3(CeilingLightCenter.x + (areaU * 2.0 - 1.0) * CeilingLightHalfSize.x,
                                            belowCoffer ? CeilingLightShadowY : CeilingLightCenter.y,
                                            CeilingLightCenter.z + (areaV * 2.0 - 1.0) * CeilingLightHalfSize.y);
                float3 toLight = lightSample - worldPos;
                float dist = length(toLight);
                float3 dirToLight = toLight / max(dist, 1e-4);
                if (dot(normal, dirToLight) > -0.15)
                {
                    areaVis =
                        TraceVisibilityRay(shadow.Scene, shadowOrigin, dirToLight, dist - (belowCoffer ? 1.5 : 0.15))
                            ? 1.0
                            : 0.0;
                }
            }

            float2 aoNoise = SampleSpatiotemporalBlueNoise(pixel ^ uint2(29u, 47u), shadow.FrameIndex + 17u).xy;
            float ao = TraceAO(shadowOrigin, normal, aoNoise.x, aoNoise.y);

            float nightVis = 1.0;
            if (shadow.NightLightIntensity > 0.001)
            {
                float totalScore = 0.0;
                uint selectedIdx = 0u;
                float rng = uRange;
                for (uint i = 0u; i < NightLightCount; i++)
                {
                    float3 L;
                    float dist;
                    float att = ComputeNightLightAttenuation(i, worldPos, L, dist);
                    float s =
                        att > 0.0 ? att * Luminance(NightLightFluxAndRadius[i].xyz) * saturate(dot(normal, L)) : 0.0;
                    if (s > 0.0)
                    {
                        totalScore += s;
                        float p = s / totalScore;
                        if (rng < p)
                        {
                            selectedIdx = i;
                            rng /= max(p, 1e-6);
                        }
                        else
                        {
                            rng = (rng - p) / max(1.0 - p, 1e-6);
                        }
                    }
                }

                if (totalScore > 1e-9)
                {
                    float nightU = frac(u + 0.32471796);
                    float nightV = frac(v + 0.75487767);
                    nightVis = TraceNightLightSoftVis(selectedIdx, shadowOrigin, nightU, nightV);
                }
            }

            currentSignal = float4(sunVis, areaVis, ao, nightVis);
        }
    }

    sharedTraceSignal[localId.y][localId.x] = currentSignal;
    sharedTraceNormalDepth[localId.y][localId.x] = float4(normal, isSurface ? linearDepth : -1.0);
    GroupMemoryBarrierWithGroupSync();

    if (!isSurface)
    {
        return;
    }

    float2 motionVector = shadow.MotionVectors.Load(int3(pixel, 0));
    float2 mvPixels = motionVector * renderSize;
    bool movingDynamic = isDynamic && dot(mvPixels, mvPixels) > 0.0025;

    float4 accumSignal = currentSignal;
    float geoHistoryLen = 1.0;
    float lightHistoryLen = 1.0;

    if ((shadow.Reset & FlagResetAll) == 0u)
    {
        float2 prevUv = uv + motionVector + shadow.JitterDelta;
        if (all(prevUv >= 0.0) && all(prevUv <= 1.0))
        {
            float2 prevTexel = prevUv * renderSize - 0.5;
            int2 basePixel = int2(floor(prevTexel));
            float2 fracCoord = frac(prevTexel);
            int2 maxPixel = int2(shadow.Width - 1u, shadow.Height - 1u);

            float4 sumHist = 0.0;
            float2 sumHistLen = 0.0;
            float weightSum = 0.0;
            float weightSqSum = 0.0;
            float expectedPrevDepth;
            float depthThreshold = ComputeTemporalDepthThreshold(worldPos, shadow.PreviousCameraPosition, normal,
                                                                 viewDir, movingDynamic, expectedPrevDepth);

            for (int dy = 0; dy <= 1; dy++)
            {
                for (int dx = 0; dx <= 1; dx++)
                {
                    int2 p = clamp(basePixel + int2(dx, dy), int2(0, 0), maxPixel);
                    float rawPrevD = shadow.PreviousLinearDepth.Load(int3(p, 0));
                    float prevD = abs(rawPrevD);
                    bool prevDyn = rawPrevD < 0.0;
                    if (prevD < SkyLinearDepthThreshold && prevDyn == movingDynamic &&
                        abs(prevD - expectedPrevDepth) < depthThreshold)
                    {
                        float bilinear =
                            (dx == 0 ? 1.0 - fracCoord.x : fracCoord.x) * (dy == 0 ? 1.0 - fracCoord.y : fracCoord.y);
                        sumHist += shadow.PreviousHistory.Load(int3(p, 0)) * bilinear;
                        sumHistLen += shadow.PreviousHistoryLength.Load(int3(p, 0)) * bilinear;
                        weightSum += bilinear;
                        weightSqSum += bilinear * bilinear;
                    }
                }
            }

            if (weightSum > 0.05)
            {
                float4 prevHist = sumHist / weightSum;
                float2 prevHistLen = sumHistLen / weightSum;
                float pixelSpeed = length(mvPixels);
                float normWeightSq = weightSqSum / (weightSum * weightSum);
                float subpixelBalance =
                    lerp(1.0, lerp(0.55, 1.0, saturate((normWeightSq - 0.25) / 0.75)), saturate(pixelSpeed * 1.5));
                float maxHist = movingDynamic ? 6.0 : lerp(32.0, 10.0, saturate(pixelSpeed * 0.22)) * subpixelBalance;
                geoHistoryLen = min(prevHistLen.x + 1.0, maxHist);

                float3 m1 = currentSignal.rga;
                float3 m2 = m1 * m1;
                float validN = 1.0;
                float nDepthTol = max(1.8, linearDepth * 0.035);
                int2 lPos = int2(localId.xy);
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0)
                        {
                            continue;
                        }

                        int2 nLocal = lPos + int2(dx, dy);
                        if (any(nLocal < 0) || any(nLocal > 7))
                        {
                            continue;
                        }

                        float4 nND = sharedTraceNormalDepth[nLocal.y][nLocal.x];
                        if (nND.w > 0.0 && abs(nND.w - linearDepth) < nDepthTol && dot(nND.xyz, normal) > 0.82)
                        {
                            float3 nSig = sharedTraceSignal[nLocal.y][nLocal.x].rga;
                            m1 += nSig;
                            m2 += nSig * nSig;
                            validN += 1.0;
                        }
                    }
                }

                float3 meanSig = m1 / validN;
                float3 sigmaSig = sqrt(max(m2 / validN - meanSig * meanSig, 0.0));
                float3 devMargin = max(sigmaSig * 1.45, float3(0.20, 0.20, 0.22));
                float3 clampedPrev = clamp(prevHist.rga, meanSig - devMargin, meanSig + devMargin);
                bool hasNeighborhood = validN >= 5.0;

                bool resetLight = (shadow.Reset & FlagResetLight) != 0u;
                lightHistoryLen = resetLight ? 1.0 : min(prevHistLen.y + 1.0, maxHist);
                if (!resetLight && hasNeighborhood)
                {
                    ApplyNeighborhoodShockClamp(meanSig.x, devMargin.x, clampedPrev.x, 3.0, 0.72, 12.0, prevHist.r,
                                                lightHistoryLen);
                }

                float areaHistoryLen = isWater ? min(lightHistoryLen, 5.0) : geoHistoryLen;
                if (hasNeighborhood && !(isWater && resetLight))
                {
                    ApplyNeighborhoodShockClamp(meanSig.y, devMargin.y, clampedPrev.y, 3.2, 0.78, 10.0, prevHist.g,
                                                areaHistoryLen);
                }

                float nightHistoryLen = lightHistoryLen;
                if (!resetLight && hasNeighborhood)
                {
                    ApplyNeighborhoodShockClamp(meanSig.z, devMargin.z, clampedPrev.z, 3.0, 0.72, 12.0, prevHist.a,
                                                nightHistoryLen);
                }

                accumSignal.r = resetLight ? currentSignal.r : lerp(prevHist.r, currentSignal.r, 1.0 / lightHistoryLen);
                accumSignal.g = lerp(prevHist.g, currentSignal.g, 1.0 / areaHistoryLen);
                accumSignal.b = lerp(prevHist.b, currentSignal.b, 1.0 / geoHistoryLen);
                accumSignal.a = resetLight ? currentSignal.a : lerp(prevHist.a, currentSignal.a, 1.0 / nightHistoryLen);
            }
        }
    }

    shadow.CurrentLinearDepth.Store(pixel, movingDynamic ? -linearDepth : linearDepth);
    shadow.CurrentHistory.Store(pixel, accumSignal);
    shadow.CurrentHistoryLength.Store(pixel, float2(geoHistoryLen, lightHistoryLen));
}

void AccumulateShadowFilterTap(int2 sSp, float4 sND, float4 sVal, float cDepth, float3 cNormal, float cNdotR,
                               bool isCenterWater, float geoHist, float lightHist, float geoDepthScale,
                               float lightDepthScale, float wKernel, float wideGeo, float wideLight,
                               inout float sumArea, inout float sumWeightArea, inout float sumAo,
                               inout float sumWeightAo, inout float2 sumLight, inout float sumWeightLight)
{
    float sDepth = abs(sND.w);
    if (sDepth >= SkyLinearDepthThreshold || (sND.w < 0.0) != isCenterWater)
    {
        return;
    }

    float geomDiff = ComputeLinearTangentDepthDiff(sSp, sDepth, cDepth, cNormal, cNdotR, shadow.CameraRayTopLeft,
                                                   shadow.CameraRayStepX, shadow.CameraRayStepY);
    float nd = saturate(dot(cNormal, sND.xyz));
    float nd2 = nd * nd;
    float nd4 = nd2 * nd2;
    float nd8 = nd4 * nd4;
    float nd16 = nd8 * nd8;

    float wGeo = wKernel * exp(-geomDiff / geoDepthScale) * (geoHist < 6.0 ? (nd8 * nd4) : (nd16 * nd16)) * wideGeo;
    if (wGeo > 1e-4)
    {
        sumAo += sVal.b * wGeo;
        sumWeightAo += wGeo;
    }

    float wLight =
        wKernel * exp(-geomDiff / lightDepthScale) * (lightHist < 6.0 ? (nd4 * nd2) : (nd16 * nd16)) * wideLight;
    if (wLight > 1e-4)
    {
        sumLight += sVal.ra * wLight;
        sumWeightLight += wLight;
    }

    float wArea = isCenterWater ? wLight : wGeo;
    if (wArea > 1e-4)
    {
        sumArea += sVal.g * wArea;
        sumWeightArea += wArea;
    }
}

[shader("compute")]
[numthreads(8, 8, 1)]
void FilterShadowCS(uint3 groupId: SV_GroupID, uint3 localId: SV_GroupThreadID)
{
    uint2 pixel = groupId.xy * 8u + localId.xy;
    uint tid = localId.y * 8u + localId.x;
    bool inBounds = pixel.x < shadow.Width && pixel.y < shadow.Height;

    float centerDepth = inBounds ? abs(shadow.FilterLinearDepth.Load(int3(pixel, 0))) : SkyLinearDepth;

    if (tid == 0u)
    {
        sharedShadowTileActive = 0u;
    }

    GroupMemoryBarrierWithGroupSync();

    if (inBounds && centerDepth < SkyLinearDepthThreshold)
    {
        InterlockedOr(sharedShadowTileActive, 1u);
    }

    GroupMemoryBarrierWithGroupSync();

    if (sharedShadowTileActive == 0u)
    {
        if (inBounds)
        {
            shadow.FilterOutput.Store(pixel, float4(1.0, 1.0, 1.0, 1.0));
        }

        return;
    }

    int2 tileOrigin = int2(groupId.xy * 8u) - int2(4, 4);
    int2 maxPixel = int2(shadow.Width - 1u, shadow.Height - 1u);

    for (uint idx = tid; idx < 256u; idx += 64u)
    {
        int2 local = int2(idx & 15u, idx >> 4u);
        int2 sp = clamp(tileOrigin + local, int2(0, 0), maxPixel);
        float d = abs(shadow.FilterLinearDepth.Load(int3(sp, 0)));
        if (d >= SkyLinearDepthThreshold)
        {
            sharedShadowVal[local.y][local.x] = float4(1.0, 1.0, 1.0, 1.0);
            sharedShadowNormalDepth[local.y][local.x] = float4(0.0, 0.0, 1.0, SkyLinearDepth);
            sharedShadowHist[local.y][local.x] = float2(0.0, 0.0);
        }
        else
        {
            uint matId = DecodeMaterialId(shadow.AlbedoAndMaterial.Load(int3(sp, 0)).a);
            float3 n = normalize(shadow.NormalAndRoughness.Load(int3(sp, 0)).xyz);
            sharedShadowVal[local.y][local.x] = shadow.FilterInput.Load(int3(sp, 0));
            sharedShadowNormalDepth[local.y][local.x] = float4(n, matId == WaterMaterialId ? -d : d);
            sharedShadowHist[local.y][local.x] = shadow.FilterHistoryLength.Load(int3(sp, 0));
        }
    }

    GroupMemoryBarrierWithGroupSync();

    static const float Kernel[2] = { 1.0, 0.5 };

    for (uint i = tid; i < 100u; i += 64u)
    {
        int2 inter = int2(i % 10u, i / 10u);
        int2 c = inter + int2(3, 3);
        float4 cVal = sharedShadowVal[c.y][c.x];
        float4 cND = sharedShadowNormalDepth[c.y][c.x];
        float cDepth = abs(cND.w);

        if (cDepth >= SkyLinearDepthThreshold)
        {
            sharedShadowInterm[inter.y][inter.x] = float4(1.0, 1.0, 1.0, 1.0);

            continue;
        }

        float2 histLens = sharedShadowHist[c.y][c.x];
        float geoHist = histLens.x;
        float lightHist = histLens.y;
        float wideGeo = 1.0 - smoothstep(8.0, 20.0, geoHist) * 0.65;
        float wideLight = 1.0 - smoothstep(8.0, 20.0, lightHist) * 0.65;
        bool isCenterWater = cND.w < 0.0;
        float3 cNormal = cND.xyz;
        int2 cSp = clamp(tileOrigin + c, int2(0, 0), maxPixel);
        float3 cRayDir = EvaluatePixelRayDirection(float2(cSp), shadow.CameraRayTopLeft, shadow.CameraRayStepX,
                                                   shadow.CameraRayStepY);
        float cNdotR = dot(cNormal, cRayDir);

        float baseScale = 1.4 + cDepth * 0.0096;
        float geoDepthScale = max(baseScale * (geoHist < 6.0 ? 1.8 : 1.0), 0.85);
        float lightDepthScale = max(baseScale * (lightHist < 6.0 ? 2.0 : 1.0), 0.85);

        float sumArea = cVal.g;
        float sumWeightArea = 1.0;
        float sumAo = cVal.b;
        float sumWeightAo = 1.0;
        float2 sumLight = cVal.ra;
        float sumWeightLight = 1.0;

        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0)
                {
                    continue;
                }

                int2 sLocal = c + int2(dx, dy) * 3;
                int2 sSp = clamp(tileOrigin + sLocal, int2(0, 0), maxPixel);
                float wKernel = Kernel[abs(dx)] * Kernel[abs(dy)];
                AccumulateShadowFilterTap(
                    sSp, sharedShadowNormalDepth[sLocal.y][sLocal.x], sharedShadowVal[sLocal.y][sLocal.x], cDepth,
                    cNormal, cNdotR, isCenterWater, geoHist, lightHist, geoDepthScale, lightDepthScale, wKernel,
                    wideGeo, wideLight, sumArea, sumWeightArea, sumAo, sumWeightAo, sumLight, sumWeightLight);
            }
        }

        float2 outLight = sumLight / sumWeightLight;
        sharedShadowInterm[inter.y][inter.x] =
            float4(outLight.x, sumArea / sumWeightArea, sumAo / sumWeightAo, outLight.y);
    }

    GroupMemoryBarrierWithGroupSync();

    if (!inBounds)
    {
        return;
    }

    if (centerDepth >= SkyLinearDepthThreshold)
    {
        shadow.FilterOutput.Store(pixel, float4(1.0, 1.0, 1.0, 1.0));

        return;
    }

    int2 interC = int2(localId.xy) + int2(1, 1);
    int2 tileC = int2(localId.xy) + int2(4, 4);
    float4 cVal = sharedShadowInterm[interC.y][interC.x];
    float4 cND = sharedShadowNormalDepth[tileC.y][tileC.x];
    float2 histLens = sharedShadowHist[tileC.y][tileC.x];
    float geoHist = histLens.x;
    float lightHist = histLens.y;
    bool isCenterWater = cND.w < 0.0;
    float3 cNormal = cND.xyz;
    float3 cRayDir =
        EvaluatePixelRayDirection(float2(pixel), shadow.CameraRayTopLeft, shadow.CameraRayStepX, shadow.CameraRayStepY);
    float cNdotR = dot(cNormal, cRayDir);

    float baseScale = 1.4 + centerDepth * 0.0032;
    float geoDepthScale = max(baseScale * (geoHist < 6.0 ? 1.8 : 1.0), 0.85);
    float lightDepthScale = max(baseScale * (lightHist < 6.0 ? 2.0 : 1.0), 0.85);

    float sumArea = cVal.g;
    float sumWeightArea = 1.0;
    float sumAo = cVal.b;
    float sumWeightAo = 1.0;
    float2 sumLight = cVal.ra;
    float sumWeightLight = 1.0;

    for (int dy = -1; dy <= 1; dy++)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            if (dx == 0 && dy == 0)
            {
                continue;
            }

            int2 sTile = tileC + int2(dx, dy);
            int2 sSp = clamp(tileOrigin + sTile, int2(0, 0), maxPixel);
            float wKernel = Kernel[abs(dx)] * Kernel[abs(dy)];
            AccumulateShadowFilterTap(sSp, sharedShadowNormalDepth[sTile.y][sTile.x],
                                      sharedShadowInterm[interC.y + dy][interC.x + dx], centerDepth, cNormal, cNdotR,
                                      isCenterWater, geoHist, lightHist, geoDepthScale, lightDepthScale, wKernel, 1.0,
                                      1.0, sumArea, sumWeightArea, sumAo, sumWeightAo, sumLight, sumWeightLight);
        }
    }

    float2 outLight = sumLight / sumWeightLight;
    shadow.FilterOutput.Store(pixel,
                              saturate(float4(outLight.x, sumArea / sumWeightArea, sumAo / sumWeightAo, outLight.y)));
}
