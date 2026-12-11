#include "Common/Shading.slang"

static const uint FlagResetAll = 1u << 0;
static const uint FlagResetLight = 1u << 1;

struct ReflectionConstants
{
    float4x4 InverseJitteredViewProjection;

    float4x4 PreviousViewProjection;

    private float4 CameraPositionAndFrame;

    private float4 PreviousCameraPositionAndReset;

    private float4 RayTopLeftAndWidth;

    private float4 RayStepXAndHeight;

    private float4 RayStepYAndPadding;

    private float4 JitterDeltaAndPrevJitter;

    SceneEnvironment Environment;

    DescriptorHandle<RaytracingAccelerationStructure> Scene;

    DescriptorHandle<StructuredBuffer<SceneVertex>> Vertices;

    DescriptorHandle<StructuredBuffer<uint>> Indices;

    DescriptorHandle<StructuredBuffer<SceneMaterial>> Materials;

    DescriptorHandle<StructuredBuffer<SceneInstance>> Instances;

    DescriptorHandle<Texture2D<float4>> AlbedoAndMaterial;

    DescriptorHandle<Texture2D<float4>> NormalAndRoughness;

    DescriptorHandle<Texture2D<float>> Depth;

    DescriptorHandle<Texture2D<float2>> MotionVectors;

    DescriptorHandle<Texture2D<float4>> IrradianceAtlas;

    DescriptorHandle<Texture2D<float2>> DistanceAtlas;

    DescriptorHandle<Texture2D<float4>> ProbeOffsets;

    DescriptorHandle<SamplerState> LinearSampler;

    DescriptorHandle<Texture2D<float4>> SkyLut;

    DescriptorHandle<SamplerState> SkySampler;

    DescriptorHandle<Texture2D<float>> CurrentLinearDepth;

    DescriptorHandle<Texture2D<float>> PreviousLinearDepth;

    DescriptorHandle<Texture2D<float4>> PreviousHistory;

    DescriptorHandle<WTexture2D<float4>> CurrentHistory;

    DescriptorHandle<Texture2D<float2>> PreviousHistoryMetadata;

    DescriptorHandle<WTexture2D<float2>> CurrentHistoryMetadata;

    DescriptorHandle<Texture2D<float4>> FilterInput;

    DescriptorHandle<Texture2D<float2>> FilterMetadata;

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
            return PreviousCameraPositionAndReset.xyz;
        }
    }

    property uint Reset
    {
        get {
            return asuint(PreviousCameraPositionAndReset.w);
        }
    }

    property float3 CameraRayTopLeft
    {
        get {
            return RayTopLeftAndWidth.xyz;
        }
    }

    property uint Width
    {
        get {
            return asuint(RayTopLeftAndWidth.w);
        }
    }

    property float3 CameraRayStepX
    {
        get {
            return RayStepXAndHeight.xyz;
        }
    }

    property uint Height
    {
        get {
            return asuint(RayStepXAndHeight.w);
        }
    }

    property float3 CameraRayStepY
    {
        get {
            return RayStepYAndPadding.xyz;
        }
    }

    property float2 JitterDelta
    {
        get {
            return JitterDeltaAndPrevJitter.xy;
        }
    }

    property float2 PreviousJitterUV
    {
        get {
            return JitterDeltaAndPrevJitter.zw;
        }
    }
};

ConstantBuffer<ReflectionConstants> reflection;

groupshared uint sharedReflTileActive;
groupshared float3 sharedTraceYCoCg[8][8];
groupshared float4 sharedTraceNormalDepth[8][8];

groupshared float4 sharedReflVal[16][16];
groupshared float4 sharedReflNormalDepth[16][16];
groupshared float2 sharedReflRoughHist[16][16];
groupshared float4 sharedReflInterm[10][10];

float3 RGBToYCoCgTonemapped(float3 rgb)
{
    float3 c = max(rgb, 0.0) / (1.0 + Luminance(max(rgb, 0.0)) * 0.25);
    float Y = 0.25 * c.r + 0.5 * c.g + 0.25 * c.b;
    float Co = 0.5 * c.r - 0.5 * c.b;
    float Cg = -0.25 * c.r + 0.5 * c.g - 0.25 * c.b;

    return float3(Y, Co, Cg);
}

float3 YCoCgTonemappedToRGB(float3 ycocg)
{
    float r = ycocg.x + ycocg.y - ycocg.z;
    float g = ycocg.x + ycocg.z;
    float b = ycocg.x - ycocg.y - ycocg.z;
    float3 c = max(float3(r, g, b), 0.0);

    return c / max(1.0 - Luminance(c) * 0.25, 1e-3);
}

float3 KarisCompress(float3 rgb)
{
    float3 c = max(rgb, 0.0);

    return c / (1.0 + Luminance(c) * 0.20);
}

float3 KarisExpand(float3 c)
{
    float3 safeC = max(c, 0.0);

    return safeC / max(1.0 - Luminance(safeC) * 0.20, 1e-3);
}

float3 SampleGGXVNDF(float3 localView, float alpha, float u1, float u2)
{
    float3 vh = normalize(float3(alpha * localView.x, alpha * localView.y, localView.z));
    float lensq = vh.x * vh.x + vh.y * vh.y;
    float3 t1 = lensq > 1e-7 ? float3(-vh.y, vh.x, 0.0) * rsqrt(lensq) : float3(1.0, 0.0, 0.0);
    float3 t2 = cross(vh, t1);

    float r = sqrt(saturate(u1));
    float phi = TwoPI * u2;
    float x = r * cos(phi);
    float y = r * sin(phi);
    float s = 0.5 * (1.0 + vh.z);
    y = (1.0 - s) * sqrt(max(0.0, 1.0 - x * x)) + s * y;

    float3 nh = x * t1 + y * t2 + sqrt(max(0.0, 1.0 - x * x - y * y)) * vh;

    return normalize(float3(alpha * nh.x, alpha * nh.y, max(0.0, nh.z)));
}

bool TrySampleHistoryAtUv(float2 prevUv, float2 renderSize, int2 maxPixel, float expectedPrevDepth,
                          float depthThreshold, bool movingDynamic, out float4 prevHist, out float2 prevMeta)
{
    prevHist = 0.0;
    prevMeta = 0.0;

    if (any(prevUv < 0.0) || any(prevUv > 1.0))
    {
        return false;
    }

    float2 prevTexel = prevUv * renderSize - 0.5;
    int2 basePixel = int2(floor(prevTexel));
    float2 fracCoord = frac(prevTexel);

    float4 sumHist = 0.0;
    float2 sumMeta = 0.0;
    float weightSum = 0.0;
    float3 minHist = float3(1e9, 1e9, 1e9);
    float3 maxHist = float3(-1e9, -1e9, -1e9);
    uint validMask = 0u;

    for (int dy = 0; dy <= 1; dy++)
    {
        for (int dx = 0; dx <= 1; dx++)
        {
            int2 p = clamp(basePixel + int2(dx, dy), int2(0, 0), maxPixel);
            float rawPrevD = reflection.PreviousLinearDepth.Load(int3(p, 0));
            float prevD = abs(rawPrevD);
            bool prevDyn = rawPrevD < 0.0;
            if (prevD < SkyLinearDepthThreshold && prevDyn == movingDynamic &&
                abs(prevD - expectedPrevDepth) < depthThreshold)
            {
                float2 meta = reflection.PreviousHistoryMetadata.Load(int3(p, 0));
                if (meta.x > 0.5)
                {
                    float bilinear =
                        (dx == 0 ? 1.0 - fracCoord.x : fracCoord.x) * (dy == 0 ? 1.0 - fracCoord.y : fracCoord.y);
                    float4 hVal = reflection.PreviousHistory.Load(int3(p, 0));
                    sumHist += hVal * bilinear;
                    sumMeta += meta * bilinear;
                    weightSum += bilinear;
                    minHist = min(minHist, hVal.rgb);
                    maxHist = max(maxHist, hVal.rgb);
                    validMask |= (1u << uint(dy * 2 + dx));
                }
            }
        }
    }

    if (weightSum <= 0.05)
    {
        return false;
    }

    prevHist = sumHist / weightSum;
    prevMeta = sumMeta / weightSum;

    if (validMask == 0xFu)
    {
        float2 invTexSize = 1.0 / renderSize;
        float2 texPos1 = float2(basePixel) + 0.5;
        float2 f = fracCoord;
        float2 w0 = f * (-0.5 + f * (1.0 - 0.5 * f));
        float2 w1 = 1.0 + f * f * (-2.5 + 1.5 * f);
        float2 w2 = f * (0.5 + f * (2.0 - 1.5 * f));
        float2 w3 = f * f * (-0.5 + 0.5 * f);
        float2 w12 = w1 + w2;
        float2 offset12 = w2 / max(w12, 1e-5);
        float2 texPos0 = (texPos1 - 1.0) * invTexSize;
        float2 texPos3 = (texPos1 + 2.0) * invTexSize;
        float2 texPos12 = (texPos1 + offset12) * invTexSize;

        float3 s0 =
            reflection.PreviousHistory.SampleLevel(reflection.LinearSampler, float2(texPos12.x, texPos0.y), 0).rgb *
            (w12.x * w0.y);
        float3 s1 =
            reflection.PreviousHistory.SampleLevel(reflection.LinearSampler, float2(texPos0.x, texPos12.y), 0).rgb *
            (w0.x * w12.y);
        float3 s2 =
            reflection.PreviousHistory.SampleLevel(reflection.LinearSampler, float2(texPos12.x, texPos12.y), 0).rgb *
            (w12.x * w12.y);
        float3 s3 =
            reflection.PreviousHistory.SampleLevel(reflection.LinearSampler, float2(texPos3.x, texPos12.y), 0).rgb *
            (w3.x * w12.y);
        float3 s4 =
            reflection.PreviousHistory.SampleLevel(reflection.LinearSampler, float2(texPos12.x, texPos3.y), 0).rgb *
            (w12.x * w3.y);
        float wTotal = w12.x * (w0.y + w12.y + w3.y) + (w0.x + w3.x) * w12.y;
        prevHist.rgb = clamp((s0 + s1 + s2 + s3 + s4) / max(wTotal, 1e-5), minHist, maxHist);
    }

    return true;
}

[shader("compute")]
[numthreads(8, 8, 1)]
void TraceReflectionCS(uint3 groupId: SV_GroupID, uint3 localId: SV_GroupThreadID)
{
    uint2 pixel = groupId.xy * 8u + localId.xy;
    uint tid = localId.y * 8u + localId.x;
    bool inBounds = pixel.x < reflection.Width && pixel.y < reflection.Height;

    bool isActive = false;
    bool isWater = false;
    bool isDynamic = false;
    uint materialId = 0u;
    float traceRoughness = 1.0;
    float linearDepth = SkyLinearDepth;
    float3 worldPos = 0.0;
    float3 viewDir = float3(0.0, 0.0, 1.0);
    float3 normal = float3(0.0, 1.0, 0.0);
    float2 uv = 0.0;
    float2 renderSize = float2(reflection.Width, reflection.Height);

    if (inBounds)
    {
        float deviceDepth = reflection.Depth.Load(int3(pixel, 0));
        if (deviceDepth >= 0.999999)
        {
            reflection.CurrentHistory.Store(pixel, float4(0.0, 0.0, 0.0, 8192.0));
            reflection.CurrentHistoryMetadata.Store(pixel, float2(0.0, 0.0));
        }
        else
        {
            float4 albedoMat = reflection.AlbedoAndMaterial.Load(int3(pixel, 0));
            materialId = DecodeMaterialId(albedoMat.a);
            SceneMaterial material = reflection.Materials[materialId];

            if (material.Transmission > 0.5)
            {
                reflection.CurrentHistory.Store(pixel, float4(0.0, 0.0, 0.0, 0.0));
                reflection.CurrentHistoryMetadata.Store(pixel, float2(0.0, 0.0));
            }
            else
            {
                float4 normalRough = reflection.NormalAndRoughness.Load(int3(pixel, 0));
                normal = normalize(normalRough.xyz);
                isDynamic = normalRough.w < 0.0;
                float effectiveRoughness = max(abs(normalRough.w), MinimumRoughness);

                uv = (float2(pixel) + 0.5) / renderSize;
                worldPos = ReconstructWorldPosition(uv, deviceDepth, reflection.InverseJitteredViewProjection);
                float3 toCamera = reflection.CameraPosition - worldPos;
                linearDepth = length(toCamera);
                viewDir = toCamera / max(linearDepth, 1e-4);

                float3 albedo = albedoMat.rgb * albedoMat.rgb;
                float NdotV = saturate(dot(normal, viewDir));
                float3 F0;
                float3 envBaseSpec;
                float envCoatSpec;
                float clearcoatRoughness;
                bool usesClearcoatLobe;
                float maxSpecAlbedo;
                float rayWeight;
                EvaluateSurfaceSpecularFactors(material, albedo, effectiveRoughness, NdotV, F0, envBaseSpec,
                                               envCoatSpec, clearcoatRoughness, usesClearcoatLobe, traceRoughness,
                                               maxSpecAlbedo, rayWeight);

                if (rayWeight > 1e-3)
                {
                    isActive = true;
                    isWater = materialId == WaterMaterialId;
                }
                else
                {
                    reflection.CurrentHistory.Store(pixel, float4(0.0, 0.0, 0.0, 0.0));
                    reflection.CurrentHistoryMetadata.Store(pixel, float2(0.0, 0.0));
                }
            }
        }
    }

    if (tid == 0u)
    {
        sharedReflTileActive = 0u;
    }

    GroupMemoryBarrierWithGroupSync();

    if (isActive)
    {
        InterlockedOr(sharedReflTileActive, 1u);
    }

    GroupMemoryBarrierWithGroupSync();

    if (sharedReflTileActive == 0u)
    {
        return;
    }

    float3 tracedRadiance = 0.0;
    float hitDist = 8192.0;
    float3 hitVelocity = 0.0;
    bool hitDynamic = false;

    if (isActive)
    {
        float3 reflDir = reflect(-viewDir, normal);
        float lobeScale = smoothstep(MirrorRoughnessThreshold, MirrorRoughnessThreshold + 0.055, traceRoughness);
        float sampledAlpha = traceRoughness * traceRoughness * lobeScale;

        if (lobeScale > 0.0 && !isWater)
        {
            float2 blueNoise = SampleSpatiotemporalBlueNoise(pixel, reflection.FrameIndex).xy;
            float trim = lerp(0.68, 0.48, saturate(traceRoughness * 2.5));
            float3 tangent;
            float3 bitangent;
            BuildOrthonormalBasis(normal, tangent, bitangent);
            float3 localView = float3(dot(viewDir, tangent), dot(viewDir, bitangent), max(dot(viewDir, normal), 1e-3));
            float3 localHalf = SampleGGXVNDF(localView, sampledAlpha, blueNoise.x * trim, blueNoise.y);
            float3 halfVec = normalize(tangent * localHalf.x + bitangent * localHalf.y + normal * localHalf.z);
            float3 sampledDir = reflect(-viewDir, halfVec);
            if (dot(sampledDir, normal) > 1e-3)
            {
                reflDir = normalize(sampledDir);
            }
        }

        float baseRayOffset = max(RayOffset, linearDepth * 0.0004);
        float3 reflOrigin = worldPos + normal * baseRayOffset;
        float extraConeSpread = traceRoughness * traceRoughness * 2.0;

        uint rInst;
        uint rPrim;
        float2 rBary;
        float rDist;
        bool hasOpaqueHit = false;
        GeometryHit opaqueHit = {};
        float opaqueDist = 8192.0;
        float3 finalDir = reflDir;
        float3 throughput = 1.0;
        float3 additive = 0.0;

        if (TraceClosestHit(reflection.Scene, reflOrigin, reflDir, RayMaskAll, rInst, rPrim, rBary, rDist))
        {
            hitDist = min(rDist, 8192.0);
            GeometryHit rHit = ReconstructGeometryHit(rInst, rPrim, rBary, reflection.Vertices, reflection.Indices,
                                                      reflection.Instances);
            SceneMaterial rMat = reflection.Materials[rHit.MaterialId];
            hitVelocity = rHit.Velocity;
            hitDynamic = dot(hitVelocity, hitVelocity) > 1e-7;

            if (rMat.Transmission > 0.5)
            {
                float3 rNormal = dot(rHit.Normal, reflDir) > 0.0 ? -rHit.Normal : rHit.Normal;
                float rFresnel = DielectricFresnelSchlick(abs(dot(rNormal, -reflDir)), max(rMat.Ior, 1.0));
                float3 glassReflDir = reflect(reflDir, rNormal);
                float3 glassReflEnv = SampleSkyEnvironment(reflection.SkyLut, reflection.SkySampler, glassReflDir,
                                                           max(traceRoughness, 0.08));
                additive = glassReflEnv * rFresnel;

                float3 exitOrigin;
                float3 exitDir;
                float3 glassThroughput;
                float3 glassAdditive;
                float3 unusedDisp;
                bool glassHitDyn;
                AdvanceThroughGlass(rHit.Position, rNormal, reflDir, rMat, reflection.Environment, reflection.Scene,
                                    reflection.Vertices, reflection.Indices, reflection.Materials, reflection.Instances,
                                    reflection.IrradianceAtlas, reflection.DistanceAtlas, reflection.ProbeOffsets,
                                    reflection.LinearSampler, reflection.SkyLut, reflection.SkySampler, exitOrigin,
                                    exitDir, glassThroughput, glassAdditive, unusedDisp, glassHitDyn, hasOpaqueHit,
                                    opaqueHit, opaqueDist);

                hitDynamic = hitDynamic || glassHitDyn;
                additive += glassAdditive * (1.0 - rFresnel);
                throughput = glassThroughput * (1.0 - rFresnel);
                finalDir = exitDir;
            }
            else
            {
                hasOpaqueHit = true;
                opaqueHit = rHit;
                opaqueDist = rDist;
            }
        }

        float3 shadeColor;
        if (hasOpaqueHit)
        {
            shadeColor = ShadeSecondaryHit(opaqueHit, finalDir, opaqueDist, reflection.Environment, reflection.Scene,
                                           reflection.Materials, reflection.IrradianceAtlas, reflection.DistanceAtlas,
                                           reflection.ProbeOffsets, reflection.LinearSampler, reflection.SkyLut,
                                           reflection.SkySampler, extraConeSpread);
        }
        else
        {
            shadeColor = SampleSkyEnvironment(reflection.SkyLut, reflection.SkySampler, finalDir, traceRoughness);
        }

        tracedRadiance = additive + throughput * shadeColor;

        float maxPeak = lerp(36.0, 18.0, saturate((traceRoughness - 0.04) * 3.0));
        float peak = max(tracedRadiance.r, max(tracedRadiance.g, tracedRadiance.b));
        if (peak > maxPeak)
        {
            tracedRadiance *= maxPeak / peak;
        }
    }

    float3 currYCoCg = isActive ? RGBToYCoCgTonemapped(tracedRadiance) : 0.0;
    sharedTraceYCoCg[localId.y][localId.x] = currYCoCg;
    sharedTraceNormalDepth[localId.y][localId.x] = float4(normal, isActive ? linearDepth : -1.0);

    GroupMemoryBarrierWithGroupSync();

    if (!isActive)
    {
        return;
    }

    float reflDynamicReactivity = 0.0;
    float2 motionVector = reflection.MotionVectors.Load(int3(pixel, 0));
    float2 mvPixels = motionVector * renderSize;
    float pixelSpeed = length(mvPixels);
    bool movingDynamic = isDynamic && pixelSpeed > 0.05;
    float3 virtualVelocity = hitDynamic ? reflect(hitVelocity, normal) : 0.0;

    if (hitDynamic)
    {
        reflDynamicReactivity = 0.65;
        float3 virtualNow = worldPos - viewDir * hitDist;
        float4 clipNow = mul(float4(virtualNow, 1.0), reflection.PreviousViewProjection);
        float4 clipPrev = mul(float4(virtualNow - virtualVelocity, 1.0), reflection.PreviousViewProjection);
        if (clipNow.w > 1e-4 && clipPrev.w > 1e-4)
        {
            float2 ndcDelta = (clipPrev.xy / clipPrev.w) - (clipNow.xy / clipNow.w);
            float reflSpeed = length(ndcDelta * float2(0.5, -0.5) * renderSize);
            reflDynamicReactivity = max(0.55, saturate(reflSpeed * 1.8));
        }
    }

    if (pixelSpeed > 0.15)
    {
        float reflParallax = saturate(hitDist / max(linearDepth + hitDist, 1.0));
        reflDynamicReactivity = max(reflDynamicReactivity, saturate(pixelSpeed * 0.45) * reflParallax);
    }

    float3 accumRadiance = tracedRadiance;
    float accumHitDist = hitDist;
    float histLen = 1.0;

    if ((reflection.Reset & (FlagResetAll | FlagResetLight)) == 0u)
    {
        int2 maxPixel = int2(reflection.Width - 1u, reflection.Height - 1u);
        float expectedPrevDepth;
        float depthThreshold = ComputeTemporalDepthThreshold(worldPos, reflection.PreviousCameraPosition, normal,
                                                             viewDir, movingDynamic, expectedPrevDepth);

        float2 surfacePrevUv = uv + motionVector + reflection.JitterDelta;
        float4 prevHist = 0.0;
        float2 prevMeta = 0.0;
        bool hasHistory = false;

        if (!movingDynamic && traceRoughness < 0.28)
        {
            float3 virtualPos = worldPos - viewDir * hitDist - virtualVelocity;
            float4 prevVirtualClip = mul(float4(virtualPos, 1.0), reflection.PreviousViewProjection);
            if (prevVirtualClip.w > 1e-4)
            {
                float2 virtualNdc = prevVirtualClip.xy / prevVirtualClip.w;
                float2 virtualPrevUv =
                    float2(virtualNdc.x * 0.5 + 0.5, 0.5 - virtualNdc.y * 0.5) - reflection.PreviousJitterUV;
                float3 prevVirtualVec = virtualPos - reflection.PreviousCameraPosition;
                float prevVirtualDist = length(prevVirtualVec);
                float3 prevRayDir = prevVirtualVec / max(prevVirtualDist, 1e-4);
                float prevNdotR = dot(normal, -prevRayDir);
                if (prevNdotR > 0.05)
                {
                    float prevPlaneDist = dot(reflection.PreviousCameraPosition - worldPos, normal) / prevNdotR;
                    if (prevPlaneDist > 0.0 && prevPlaneDist < prevVirtualDist)
                    {
                        float virtualSlope = clamp(1.0 / max(prevNdotR, 0.16), 1.0, 5.0);
                        float virtualDepthThreshold = max(2.5, prevPlaneDist * 0.015 * virtualSlope);
                        hasHistory = TrySampleHistoryAtUv(virtualPrevUv, renderSize, maxPixel, prevPlaneDist,
                                                          virtualDepthThreshold, movingDynamic, prevHist, prevMeta);
                    }
                }
            }
        }

        bool usedVirtualHistory = hasHistory;
        if (!hasHistory)
        {
            hasHistory = TrySampleHistoryAtUv(surfacePrevUv, renderSize, maxPixel, expectedPrevDepth, depthThreshold,
                                              movingDynamic, prevHist, prevMeta);
        }

        if (hasHistory)
        {
            float3 m1 = currYCoCg;
            float3 m2 = currYCoCg * currYCoCg;
            float validCount = 1.0;
            float neighborDepthTol = max(1.8, linearDepth * 0.035);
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
                    if (nND.w > 0.0 && abs(nND.w - linearDepth) < neighborDepthTol && dot(nND.xyz, normal) > 0.78)
                    {
                        float3 nYCoCg = sharedTraceYCoCg[nLocal.y][nLocal.x];
                        m1 += nYCoCg;
                        m2 += nYCoCg * nYCoCg;
                        validCount += 1.0;
                    }
                }
            }

            float3 prevYCoCg = RGBToYCoCgTonemapped(prevHist.rgb);
            if (validCount >= 4.0)
            {
                float3 mean = m1 / validCount;
                float3 variance = max(m2 / validCount - mean * mean, 0.0);
                float3 sigma = max(sqrt(variance), abs(mean) * 0.06 + 0.012);
                bool responsive = isWater || movingDynamic || hitDynamic || traceRoughness < 0.07;
                float gamma = responsive ? 1.55 : lerp(1.8, 4.2, saturate((traceRoughness - 0.07) * 5.0));
                float3 clampedPrev = clamp(prevYCoCg, mean - sigma * gamma, mean + sigma * gamma);
                float clampBlend = responsive ? 1.0 : lerp(0.85, 0.55, saturate((traceRoughness - 0.07) * 4.0));
                prevYCoCg = lerp(prevYCoCg, clampedPrev, clampBlend);
            }

            float waterMaxHist = reflection.Environment.IsPaused ? 20.0 : 8.0;
            float maxHist = isWater ? waterMaxHist : lerp(14.0, 24.0, saturate((traceRoughness - 0.04) * 4.0));

            float hitDistRef = max(max(hitDist, prevHist.a), 1.0);
            float relHitDistDiff = abs(hitDist - prevHist.a) / hitDistRef;
            float hitDistTolerance = lerp(0.18, 0.75, saturate((traceRoughness - 0.04) * 4.5));
            if (relHitDistDiff > hitDistTolerance)
            {
                float disocclWeight = saturate((relHitDistDiff - hitDistTolerance) / max(hitDistTolerance, 0.12));
                maxHist = lerp(maxHist, 2.0, disocclWeight);
            }

            if (movingDynamic || hitDynamic)
            {
                maxHist = min(maxHist, 5.0);
            }

            if (!usedVirtualHistory)
            {
                maxHist = lerp(maxHist, min(maxHist, 4.0), saturate(pixelSpeed * 0.45));
            }

            maxHist = min(maxHist, lerp(24.0, 3.0, saturate(prevMeta.y * 1.25)));
            reflDynamicReactivity = max(reflDynamicReactivity, prevMeta.y * 0.68);

            histLen = min(prevMeta.x + 1.0, maxHist);
            float alpha = 1.0 / histLen;
            float3 blendedYCoCg = lerp(prevYCoCg, currYCoCg, alpha);
            accumRadiance = YCoCgTonemappedToRGB(blendedYCoCg);
            accumHitDist = lerp(prevHist.a, hitDist, alpha);
        }
    }

    reflection.CurrentHistory.Store(pixel, float4(accumRadiance, accumHitDist));
    reflection.CurrentHistoryMetadata.Store(pixel, float2(histLen, reflDynamicReactivity));
}

float ComputeConePixels(float traceRoughness, float hitDist, float centerDepth)
{
    float lobeFade = smoothstep(MirrorRoughnessThreshold, MirrorRoughnessThreshold + 0.04, traceRoughness);
    float effectiveAlpha = traceRoughness * traceRoughness * lobeFade;

    return clamp((hitDist / max(centerDepth + hitDist, 1.0)) * (2.5 * effectiveAlpha) * float(reflection.Height) * 1.2,
                 0.0, 18.0);
}

float ComputeReflectionBilateralWeight(int2 sSp, float4 sND, float sRough, float3 sRgb, float cDepth, float3 cNormal,
                                       float cNdotR, bool cWater, float cRough, float invNormalSigmaSq,
                                       float depthScale, float centerLuma, float lumaPhi, float wKernel,
                                       float stepWeight)
{
    if (sRough < 0.0 || (sND.w < 0.0) != cWater)
    {
        return 0.0;
    }

    float sDepth = abs(sND.w);
    float geomDiff = ComputeLinearTangentDepthDiff(sSp, sDepth, cDepth, cNormal, cNdotR, reflection.CameraRayTopLeft,
                                                   reflection.CameraRayStepX, reflection.CameraRayStepY);
    float normalAngleSq = max(0.0, 2.0 - 2.0 * saturate(dot(cNormal, sND.xyz)));
    float wNormal = exp(-normalAngleSq * invNormalSigmaSq);
    float wDepth = exp(-geomDiff / depthScale);
    float wRough = exp(-abs(sRough - cRough) * 14.0);
    float wLuma = exp(-abs(Luminance(sRgb) - centerLuma) / lumaPhi);

    return wKernel * wNormal * wDepth * wRough * wLuma * stepWeight;
}

[shader("compute")]
[numthreads(8, 8, 1)]
void FilterReflectionCS(uint3 groupId: SV_GroupID, uint3 localId: SV_GroupThreadID)
{
    uint2 pixel = groupId.xy * 8u + localId.xy;
    uint tid = localId.y * 8u + localId.x;
    bool inBounds = pixel.x < reflection.Width && pixel.y < reflection.Height;

    float4 centerValue = inBounds ? reflection.FilterInput.Load(int3(pixel, 0)) : 0.0;
    float centerDepth = inBounds ? abs(reflection.CurrentLinearDepth.Load(int3(pixel, 0))) : SkyLinearDepth;
    bool centerNeedsFilter = false;

    if (inBounds)
    {
        float2 meta = reflection.FilterMetadata.Load(int3(pixel, 0));
        if (meta.x > 0.5)
        {
            uint matId = DecodeMaterialId(reflection.AlbedoAndMaterial.Load(int3(pixel, 0)).a);
            SceneMaterial mat = reflection.Materials[matId];
            float4 nr = reflection.NormalAndRoughness.Load(int3(pixel, 0));
            float traceRough = ComputeDominantReflectionRoughness(mat, max(abs(nr.w), MinimumRoughness));
            float conePx = ComputeConePixels(traceRough, centerValue.a, centerDepth);
            if (conePx > 0.08 || meta.x < 4.0)
            {
                centerNeedsFilter = true;
            }
        }
    }

    if (tid == 0u)
    {
        sharedReflTileActive = 0u;
    }

    GroupMemoryBarrierWithGroupSync();

    if (centerNeedsFilter)
    {
        InterlockedOr(sharedReflTileActive, 1u);
    }

    GroupMemoryBarrierWithGroupSync();

    if (sharedReflTileActive == 0u)
    {
        if (inBounds)
        {
            reflection.FilterOutput.Store(pixel, centerValue);
        }

        return;
    }

    int2 tileOrigin = int2(groupId.xy * 8u) - int2(4, 4);
    int2 maxPixel = int2(reflection.Width - 1u, reflection.Height - 1u);

    for (uint idx = tid; idx < 256u; idx += 64u)
    {
        int2 local = int2(idx & 15u, idx >> 4u);
        int2 sp = clamp(tileOrigin + local, int2(0, 0), maxPixel);
        float2 meta = reflection.FilterMetadata.Load(int3(sp, 0));
        if (meta.x <= 0.5)
        {
            sharedReflVal[local.y][local.x] = 0.0;
            sharedReflNormalDepth[local.y][local.x] = float4(0.0, 0.0, 1.0, SkyLinearDepth);
            sharedReflRoughHist[local.y][local.x] = float2(-1.0, 0.0);
        }
        else
        {
            float d = abs(reflection.CurrentLinearDepth.Load(int3(sp, 0)));
            uint matId = DecodeMaterialId(reflection.AlbedoAndMaterial.Load(int3(sp, 0)).a);
            SceneMaterial mat = reflection.Materials[matId];
            float4 nr = reflection.NormalAndRoughness.Load(int3(sp, 0));
            float traceRough = ComputeDominantReflectionRoughness(mat, max(abs(nr.w), MinimumRoughness));
            float4 val = reflection.FilterInput.Load(int3(sp, 0));
            sharedReflVal[local.y][local.x] = float4(KarisCompress(val.rgb), val.a);
            sharedReflNormalDepth[local.y][local.x] = float4(normalize(nr.xyz), matId == WaterMaterialId ? -d : d);
            sharedReflRoughHist[local.y][local.x] = float2(traceRough, meta.x);
        }
    }

    GroupMemoryBarrierWithGroupSync();

    static const float Kernel[2] = { 1.0, 0.5 };

    for (uint i = tid; i < 100u; i += 64u)
    {
        int2 inter = int2(i % 10u, i / 10u);
        int2 c = inter + int2(3, 3);
        float4 cVal = sharedReflVal[c.y][c.x];
        float2 cRH = sharedReflRoughHist[c.y][c.x];
        if (cRH.x < 0.0)
        {
            sharedReflInterm[inter.y][inter.x] = cVal;

            continue;
        }

        float4 cND = sharedReflNormalDepth[c.y][c.x];
        float cDepth = abs(cND.w);
        bool cWater = cND.w < 0.0;
        float conePx = ComputeConePixels(cRH.x, cVal.a, cDepth);
        float stepWeight = saturate((conePx - 0.85) / 1.8);
        if (stepWeight <= 0.001)
        {
            sharedReflInterm[inter.y][inter.x] = cVal;

            continue;
        }

        int2 cSp = clamp(tileOrigin + c, int2(0, 0), maxPixel);
        float3 cRayDir = EvaluatePixelRayDirection(float2(cSp), reflection.CameraRayTopLeft, reflection.CameraRayStepX,
                                                   reflection.CameraRayStepY);
        float cNdotR = dot(cND.xyz, cRayDir);
        float effAlpha = cRH.x * cRH.x;
        float normalSigma = clamp(effAlpha * 3.6 + 0.032, 0.032, 0.28);
        float invNormalSigmaSq = 1.0 / (normalSigma * normalSigma);
        float depthScale = max(1.4 + cDepth * 0.0105, 1.0);
        float centerLuma = Luminance(cVal.rgb);
        float lumaPhi = lerp(0.85, 0.28, saturate((cRH.y - 4.0) / 10.0));

        float3 sumRad = cVal.rgb;
        float sumDist = cVal.a;
        float sumW = 1.0;

        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0)
                {
                    continue;
                }

                int2 sLocal = c + int2(dx, dy) * 3;
                float4 sVal = sharedReflVal[sLocal.y][sLocal.x];
                int2 sSp = clamp(tileOrigin + sLocal, int2(0, 0), maxPixel);
                float wKernel = Kernel[abs(dx)] * Kernel[abs(dy)];
                float w = ComputeReflectionBilateralWeight(sSp, sharedReflNormalDepth[sLocal.y][sLocal.x],
                                                           sharedReflRoughHist[sLocal.y][sLocal.x].x, sVal.rgb, cDepth,
                                                           cND.xyz, cNdotR, cWater, cRH.x, invNormalSigmaSq, depthScale,
                                                           centerLuma, lumaPhi, wKernel, stepWeight);

                if (w > 1e-4)
                {
                    sumRad += sVal.rgb * w;
                    sumDist += sVal.a * w;
                    sumW += w;
                }
            }
        }

        sharedReflInterm[inter.y][inter.x] = float4(sumRad / sumW, sumDist / sumW);
    }

    GroupMemoryBarrierWithGroupSync();

    if (!inBounds)
    {
        return;
    }

    if (!centerNeedsFilter)
    {
        reflection.FilterOutput.Store(pixel, centerValue);

        return;
    }

    int2 interC = int2(localId.xy) + int2(1, 1);
    int2 tileC = int2(localId.xy) + int2(4, 4);
    float4 cVal = sharedReflInterm[interC.y][interC.x];
    float2 cRH = sharedReflRoughHist[tileC.y][tileC.x];
    float4 cND = sharedReflNormalDepth[tileC.y][tileC.x];
    bool cWater = cND.w < 0.0;
    float conePx = ComputeConePixels(cRH.x, cVal.a, centerDepth);
    float disocclBoost = (1.0 - saturate((cRH.y - 1.0) / 3.0)) * 0.45;
    float stepWeight = max(saturate(conePx / 0.65), disocclBoost);

    float3 cRayDir = EvaluatePixelRayDirection(float2(pixel), reflection.CameraRayTopLeft, reflection.CameraRayStepX,
                                               reflection.CameraRayStepY);
    float cNdotR = dot(cND.xyz, cRayDir);
    float effAlpha = cRH.x * cRH.x;
    float normalSigma = clamp(effAlpha * 3.6 + 0.032, 0.032, 0.28);
    float invNormalSigmaSq = 1.0 / (normalSigma * normalSigma);
    float depthScale = max(1.4 + centerDepth * 0.0035, 1.0);
    float centerLuma = Luminance(cVal.rgb);
    float lumaPhi = lerp(0.85, 0.25, saturate((cRH.y - 4.0) / 10.0));

    float3 sumRad = cVal.rgb;
    float sumDist = cVal.a;
    float sumW = 1.0;

    for (int dy = -1; dy <= 1; dy++)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            if (dx == 0 && dy == 0)
            {
                continue;
            }

            int2 sTile = tileC + int2(dx, dy);
            float4 sVal = sharedReflInterm[interC.y + dy][interC.x + dx];
            int2 sSp = clamp(tileOrigin + sTile, int2(0, 0), maxPixel);
            float wKernel = Kernel[abs(dx)] * Kernel[abs(dy)];
            float w = ComputeReflectionBilateralWeight(sSp, sharedReflNormalDepth[sTile.y][sTile.x],
                                                       sharedReflRoughHist[sTile.y][sTile.x].x, sVal.rgb, centerDepth,
                                                       cND.xyz, cNdotR, cWater, cRH.x, invNormalSigmaSq, depthScale,
                                                       centerLuma, lumaPhi, wKernel, stepWeight);

            if (w > 1e-4)
            {
                sumRad += sVal.rgb * w;
                sumDist += sVal.a * w;
                sumW += w;
            }
        }
    }

    reflection.FilterOutput.Store(pixel, float4(KarisExpand(sumRad / sumW), sumDist / sumW));
}
