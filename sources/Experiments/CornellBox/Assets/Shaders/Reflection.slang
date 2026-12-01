#include "Shading.slang"

static const uint FlagResetAll = 1u << 0;
static const uint FlagResetLight = 1u << 1;

struct ReflectionConstants
{
    float4x4 InverseJitteredViewProjection;

    float4x4 PreviousViewProjection;

    private float4 CameraPositionAndFrame;

    private float4 PreviousCameraPositionAndReset;

    private uint4 RenderConfig;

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

    DescriptorHandle<Texture2D<float>> CurrentLinearDepth;

    DescriptorHandle<Texture2D<float>> PreviousLinearDepth;

    DescriptorHandle<Texture2D<float4>> PreviousHistory;

    DescriptorHandle<WTexture2D<float4>> CurrentHistory;

    DescriptorHandle<Texture2D<float4>> FilterInput;

    DescriptorHandle<WTexture2D<float4>> FilterOutput;

    DescriptorHandle<Texture2D<float2>> PreviousHistoryMetadata;

    DescriptorHandle<WTexture2D<float2>> CurrentHistoryMetadata;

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

    property uint Width
    {
        get {
            return RenderConfig.x;
        }
    }

    property uint Height
    {
        get {
            return RenderConfig.y;
        }
    }

    property uint StepSize
    {
        get {
            return RenderConfig.z;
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

    for (int dy = 0; dy <= 1; dy++)
    {
        for (int dx = 0; dx <= 1; dx++)
        {
            int2 p = clamp(basePixel + int2(dx, dy), int2(0, 0), maxPixel);
            float rawPrevD = reflection.PreviousLinearDepth.Load(int3(p, 0));
            float prevD = abs(rawPrevD);
            bool prevDyn = rawPrevD < 0.0;
            if (prevD < 60000.0 && prevDyn == movingDynamic && abs(prevD - expectedPrevDepth) < depthThreshold)
            {
                float2 meta = reflection.PreviousHistoryMetadata.Load(int3(p, 0));
                if (meta.x > 0.5)
                {
                    float bilinear =
                        (dx == 0 ? 1.0 - fracCoord.x : fracCoord.x) * (dy == 0 ? 1.0 - fracCoord.y : fracCoord.y);
                    sumHist += reflection.PreviousHistory.Load(int3(p, 0)) * bilinear;
                    sumMeta += meta * bilinear;
                    weightSum += bilinear;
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

    return true;
}

float EvaluateDirectionalCurvature(uint2 nPixel, float3 worldPos, float3 normal, float linearDepth, float2 renderSize)
{
    float nDepth = abs(reflection.CurrentLinearDepth.Load(int3(nPixel, 0)));
    if (nDepth >= 60000.0 || abs(nDepth - linearDepth) >= max(2.0, linearDepth * 0.04))
    {
        return 0.0;
    }

    float nDeviceDepth = reflection.Depth.Load(int3(nPixel, 0));
    float2 nUv = (float2(nPixel) + 0.5) / renderSize;
    float3 nWorldPos = ReconstructWorldPosition(nUv, nDeviceDepth, reflection.InverseJitteredViewProjection);
    float3 nNormal = normalize(reflection.NormalAndRoughness.Load(int3(nPixel, 0)).xyz);
    float3 deltaPos = nWorldPos - worldPos;
    float distPos = length(deltaPos);
    if (distPos <= 1e-3)
    {
        return 0.0;
    }

    return max(0.0, dot(nNormal - normal, deltaPos / distPos)) / distPos;
}

float EstimateConvexCurvature(uint2 pixel, float3 worldPos, float3 normal, float linearDepth, float2 renderSize)
{
    uint2 nxPixel = pixel.x + 1u < reflection.Width ? uint2(pixel.x + 1u, pixel.y)
                                                    : uint2(max(pixel.x, 1u) - 1u, pixel.y);
    uint2 nyPixel = pixel.y + 1u < reflection.Height ? uint2(pixel.x, pixel.y + 1u)
                                                     : uint2(pixel.x, max(pixel.y, 1u) - 1u);
    float rawKappa = max(EvaluateDirectionalCurvature(nxPixel, worldPos, normal, linearDepth, renderSize),
                         EvaluateDirectionalCurvature(nyPixel, worldPos, normal, linearDepth, renderSize));

    return max(0.0, rawKappa - 0.008);
}

[shader("compute")]
[numthreads(8, 8, 1)]
void TraceReflectionCS(uint3 dispatchThreadId: SV_DispatchThreadID)
{
    uint2 pixel = dispatchThreadId.xy;
    if (pixel.x >= reflection.Width || pixel.y >= reflection.Height)
    {
        return;
    }

    float deviceDepth = reflection.Depth.Load(int3(pixel, 0));
    if (deviceDepth >= 0.999999)
    {
        reflection.CurrentHistory.Store(pixel, float4(0.0, 0.0, 0.0, 8192.0));
        reflection.CurrentHistoryMetadata.Store(pixel, float2(0.0, 0.0));

        return;
    }

    float4 albedoMat = reflection.AlbedoAndMaterial.Load(int3(pixel, 0));
    uint materialId = DecodeMaterialId(albedoMat.a);
    SceneMaterial material = reflection.Materials[materialId];

    if (material.Transmission > 0.5)
    {
        reflection.CurrentHistory.Store(pixel, float4(0.0, 0.0, 0.0, 0.0));
        reflection.CurrentHistoryMetadata.Store(pixel, float2(0.0, 0.0));

        return;
    }

    float4 normalRough = reflection.NormalAndRoughness.Load(int3(pixel, 0));
    float3 normal = normalize(normalRough.xyz);
    bool isDynamic = normalRough.w < 0.0;
    float effectiveRoughness = max(abs(normalRough.w), MinimumRoughness);

    float clearcoatRoughness;
    bool usesClearcoatLobe;
    float traceRoughness =
        ComputeDominantReflectionRoughness(material, effectiveRoughness, clearcoatRoughness, usesClearcoatLobe);

    if (traceRoughness >= MaxReflectionRoughness)
    {
        reflection.CurrentHistory.Store(pixel, float4(0.0, 0.0, 0.0, 0.0));
        reflection.CurrentHistoryMetadata.Store(pixel, float2(0.0, 0.0));

        return;
    }

    float2 renderSize = float2(reflection.Width, reflection.Height);
    float2 uv = (float2(pixel) + 0.5) / renderSize;
    float3 worldPos = ReconstructWorldPosition(uv, deviceDepth, reflection.InverseJitteredViewProjection);
    float3 toCamera = reflection.CameraPosition - worldPos;
    float linearDepth = length(toCamera);
    float3 viewDir = toCamera / max(linearDepth, 1e-4);

    float3 mirrorDir = reflect(-viewDir, normal);
    float3 reflDir = mirrorDir;

    if (traceRoughness > MirrorRoughnessThreshold && materialId != WaterMaterialId)
    {
        float u;
        float v;
        float unusedW;
        SampleSpatiotemporalBlueNoise(pixel, reflection.FrameIndex, u, v, unusedW);
        float trim = lerp(0.82, 0.58, saturate(traceRoughness * 2.0));
        float u1 = u * trim;
        float u2 = v;

        float3 tangent;
        float3 bitangent;
        BuildOrthonormalBasis(normal, tangent, bitangent);
        float3 localView = float3(dot(viewDir, tangent), dot(viewDir, bitangent), max(dot(viewDir, normal), 1e-3));
        float3 localHalf = SampleGGXVNDF(localView, traceRoughness * traceRoughness, u1, u2);
        float3 halfVec = normalize(tangent * localHalf.x + bitangent * localHalf.y + normal * localHalf.z);
        float3 sampledDir = reflect(-viewDir, halfVec);
        if (dot(sampledDir, normal) > 1e-3)
        {
            reflDir = normalize(sampledDir);
        }
    }

    float3 reflOrigin = worldPos + normal * max(RayOffset, linearDepth * 0.0004);
    float3 tracedRadiance = 0.0;
    float hitDist = 8192.0;
    float3 hitVelocity = 0.0;
    bool hitDynamic = false;

    uint rInst;
    uint rPrim;
    float2 rBary;
    float rDist;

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
            float rIor = max(rMat.Ior, 1.0);
            float rFresnel = DielectricFresnelSchlick(abs(dot(rNormal, -reflDir)), rIor);
            bool glassHitDynamic;
            float3 refractedGlass = TraceGlassRefraction(
                rHit.Position, rNormal, reflDir, rMat, reflection.Environment, reflection.Scene, reflection.Vertices,
                reflection.Indices, reflection.Materials, reflection.Instances, reflection.IrradianceAtlas,
                reflection.DistanceAtlas, reflection.ProbeOffsets, reflection.LinearSampler, glassHitDynamic);
            hitDynamic = hitDynamic || glassHitDynamic;

            float3 secondaryRefl = reflect(reflDir, rNormal);
            float3 reflectedGlass = SampleDDGIIrradiance(
                rHit.Position, secondaryRefl, -reflDir, reflection.Environment, reflection.IrradianceAtlas,
                reflection.DistanceAtlas, reflection.ProbeOffsets, reflection.LinearSampler);
            reflectedGlass = BlendExteriorSkyFallback(rHit.Position, secondaryRefl, reflectedGlass, 1.0,
                                                      reflection.Environment);

            tracedRadiance = lerp(refractedGlass, reflectedGlass, rFresnel);
        }
        else
        {
            tracedRadiance = ShadeSecondaryHit(rHit, reflDir, rDist, true, reflection.Environment, reflection.Scene,
                                               reflection.Materials, reflection.IrradianceAtlas,
                                               reflection.DistanceAtlas, reflection.ProbeOffsets,
                                               reflection.LinearSampler);
        }
    }
    else
    {
        float starVis = saturate(1.0 - traceRoughness * 8.0);
        tracedRadiance = EvaluateSky(reflDir, reflection.Environment, starVis, reflection.Environment.IsLunarDisk);
    }

    if (traceRoughness > 0.06)
    {
        float maxPeak = lerp(64.0, 22.0, saturate((traceRoughness - 0.06) * 2.8));
        float peak = max(tracedRadiance.r, max(tracedRadiance.g, tracedRadiance.b));
        if (peak > maxPeak)
        {
            tracedRadiance *= maxPeak / peak;
        }
    }

    float reflDynamicReactivity = 0.0;
    float2 motionVector = reflection.MotionVectors.Load(int3(pixel, 0));
    float2 mvPixels = motionVector * renderSize;
    bool movingDynamic = isDynamic && dot(mvPixels, mvPixels) > 0.0025;
    float3 virtualVelocity = hitDynamic ? reflect(hitVelocity, normal) : 0.0;

    if (hitDynamic)
    {
        float3 virtualNow = worldPos - viewDir * hitDist;
        float4 clipNow = mul(float4(virtualNow, 1.0), reflection.PreviousViewProjection);
        float4 clipPrev = mul(float4(virtualNow - virtualVelocity, 1.0), reflection.PreviousViewProjection);
        if (clipNow.w > 1e-4 && clipPrev.w > 1e-4)
        {
            float2 ndcDelta = (clipPrev.xy / clipPrev.w) - (clipNow.xy / clipNow.w);
            float reflSpeed = length(ndcDelta * float2(0.5, -0.5) * renderSize);
            reflDynamicReactivity = saturate(reflSpeed * 1.6);
        }
    }

    if (length(mvPixels) > 0.15)
    {
        float reflParallax = saturate(hitDist / max(linearDepth + hitDist, 1.0));
        reflDynamicReactivity = max(reflDynamicReactivity, saturate(length(mvPixels) * 0.55) * reflParallax);
    }

    float3 accumRadiance = tracedRadiance;
    float accumHitDist = hitDist;
    float histLen = 1.0;

    if (traceRoughness > MirrorRoughnessThreshold && materialId != WaterMaterialId &&
        (reflection.Reset & (FlagResetAll | FlagResetLight)) == 0u)
    {
        int2 maxPixel = int2(reflection.Width - 1u, reflection.Height - 1u);
        float slopeFactor = clamp(1.0 / max(abs(dot(normal, viewDir)), 0.16), 1.0, 5.0);
        float expectedPrevDepth = length(worldPos - reflection.PreviousCameraPosition);
        float depthThreshold = max(movingDynamic ? 6.5 : 2.5, expectedPrevDepth * 0.015 * slopeFactor);

        float2 surfacePrevUv = uv + motionVector + reflection.JitterDelta;
        float4 prevHist = 0.0;
        float2 prevMeta = 0.0;
        bool hasHistory = false;

        if (!movingDynamic && materialId != WaterMaterialId && traceRoughness < 0.24 && hitDist < 2000.0)
        {
            float kappa = EstimateConvexCurvature(pixel, worldPos, normal, linearDepth, renderSize);
            float virtualDist = hitDist / (1.0 + 2.0 * kappa * hitDist / max(abs(dot(normal, viewDir)), 0.15));
            float3 virtualPos =
                worldPos - viewDir * virtualDist - virtualVelocity * (virtualDist / max(hitDist, 1e-4));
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

        if (!hasHistory)
        {
            hasHistory = TrySampleHistoryAtUv(surfacePrevUv, renderSize, maxPixel, expectedPrevDepth, depthThreshold,
                                              movingDynamic, prevHist, prevMeta);
        }

        if (hasHistory)
        {
            float maxHist = lerp(4.0, 16.0, saturate((traceRoughness - 0.05) * 3.5));
            if (hitDynamic || movingDynamic)
            {
                maxHist = min(maxHist, 3.0);
            }
            else if (materialId == WaterMaterialId && !reflection.Environment.IsPaused)
            {
                maxHist = min(maxHist, 2.0);
            }

            maxHist = min(maxHist, lerp(16.0, 3.0, saturate(prevMeta.y * 1.5)));
            reflDynamicReactivity = max(reflDynamicReactivity, prevMeta.y * 0.55);

            histLen = min(prevMeta.x + 1.0, maxHist);
            float alpha = 1.0 / histLen;
            float karisK = 0.16 * saturate((traceRoughness - 0.06) * 5.0);
            float3 prevMapped = prevHist.rgb / (1.0 + karisK * Luminance(prevHist.rgb));
            float3 currMapped = tracedRadiance / (1.0 + karisK * Luminance(tracedRadiance));
            float3 blendedMapped = lerp(prevMapped, currMapped, alpha);
            accumRadiance = blendedMapped / max(1.0 - karisK * Luminance(blendedMapped), 1e-4);
            accumHitDist = lerp(prevHist.a, hitDist, alpha);
        }
    }

    reflection.CurrentHistory.Store(pixel, float4(accumRadiance, accumHitDist));
    reflection.CurrentHistoryMetadata.Store(pixel, float2(histLen, reflDynamicReactivity));
}

[shader("compute")]
[numthreads(8, 8, 1)]
void FilterReflectionCS(uint3 dispatchThreadId: SV_DispatchThreadID)
{
    uint2 pixel = dispatchThreadId.xy;
    if (pixel.x >= reflection.Width || pixel.y >= reflection.Height)
    {
        return;
    }

    float4 centerValue = reflection.FilterInput.Load(int3(pixel, 0));
    float centerDepth = abs(reflection.CurrentLinearDepth.Load(int3(pixel, 0)));
    if (centerDepth >= 60000.0)
    {
        reflection.FilterOutput.Store(pixel, centerValue);

        return;
    }

    float4 albedoMat = reflection.AlbedoAndMaterial.Load(int3(pixel, 0));
    uint materialId = DecodeMaterialId(albedoMat.a);
    SceneMaterial material = reflection.Materials[materialId];
    if (material.Transmission > 0.5)
    {
        reflection.FilterOutput.Store(pixel, centerValue);

        return;
    }

    float4 normalRough = reflection.NormalAndRoughness.Load(int3(pixel, 0));
    float3 centerNormal = normalize(normalRough.xyz);
    float effectiveRoughness = max(abs(normalRough.w), MinimumRoughness);

    float clearcoatRoughness;
    bool usesClearcoatLobe;
    float traceRoughness =
        ComputeDominantReflectionRoughness(material, effectiveRoughness, clearcoatRoughness, usesClearcoatLobe);

    if (traceRoughness <= MirrorRoughnessThreshold || traceRoughness >= MaxReflectionRoughness ||
        materialId == WaterMaterialId)
    {
        reflection.FilterOutput.Store(pixel, centerValue);

        return;
    }

    int step = int(reflection.StepSize);
    float hitDist = centerValue.a;
    float conePixels = clamp(
        (hitDist / max(centerDepth + hitDist, 1.0)) * traceRoughness * float(reflection.Height) * 1.25, 0.0, 20.0);
    float stepWeight = saturate((conePixels - float(step) * 0.30) / max(float(step) * 0.50, 0.25));
    if (stepWeight <= 0.001)
    {
        reflection.FilterOutput.Store(pixel, centerValue);

        return;
    }

    float histLen = reflection.PreviousHistoryMetadata.Load(int3(pixel, 0)).x;
    float2 renderSize = float2(reflection.Width, reflection.Height);
    float2 uv = (float2(pixel) + 0.5) / renderSize;
    float3 rayDir = GetCameraRayDirection(uv, reflection.InverseJitteredViewProjection, reflection.CameraPosition);
    float centerNdotR = dot(centerNormal, rayDir);
    float depthScale = max(1.4 + centerDepth * 0.0035 * float(step), 1.0);
    float centerLogLuma = log2(1.0 + max(Luminance(centerValue.rgb), 0.0));
    float lumaPhi = lerp(18.0, 6.5, saturate((histLen - 6.0) / 10.0));

    float3 sumRadiance = centerValue.rgb;
    float sumHitDist = hitDist;
    float sumWeight = 1.0;
    int2 maxPixel = int2(reflection.Width - 1u, reflection.Height - 1u);

    static const float Kernel[3] = { 1.0, 0.5, 0.25 };
    for (int dy = -1; dy <= 1; dy++)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            if (dx == 0 && dy == 0)
            {
                continue;
            }

            int2 samplePixel = clamp(int2(pixel) + int2(dx, dy) * step, int2(0, 0), maxPixel);
            float sampleDepth = abs(reflection.CurrentLinearDepth.Load(int3(samplePixel, 0)));
            if (sampleDepth >= 60000.0)
            {
                continue;
            }

            float4 sampleAlbedoMat = reflection.AlbedoAndMaterial.Load(int3(samplePixel, 0));
            uint sampleMatId = DecodeMaterialId(sampleAlbedoMat.a);
            if ((sampleMatId == WaterMaterialId) != (materialId == WaterMaterialId))
            {
                continue;
            }

            SceneMaterial sampleMat = reflection.Materials[sampleMatId];
            if (sampleMat.Transmission > 0.5)
            {
                continue;
            }

            float4 sampleNR = reflection.NormalAndRoughness.Load(int3(samplePixel, 0));
            float3 sampleNormal = normalize(sampleNR.xyz);
            float sampleEffRough = max(abs(sampleNR.w), MinimumRoughness);
            float sampleCoatRough;
            bool sampleUsesCoat;
            float sampleTraceRough =
                ComputeDominantReflectionRoughness(sampleMat, sampleEffRough, sampleCoatRough, sampleUsesCoat);
            if (sampleTraceRough >= MaxReflectionRoughness)
            {
                continue;
            }

            float2 sampleUv = (float2(samplePixel) + 0.5) / renderSize;
            float3 sampleRayDir =
                GetCameraRayDirection(sampleUv, reflection.InverseJitteredViewProjection, reflection.CameraPosition);
            float planeDiff = abs(sampleDepth * dot(centerNormal, sampleRayDir) - centerDepth * centerNdotR);
            float geomDiff = max(planeDiff, abs(sampleDepth - centerDepth) * 0.12);
            float nd = saturate(dot(centerNormal, sampleNormal));
            float nd2 = nd * nd;
            float nd4 = nd2 * nd2;
            float nd8 = nd4 * nd4;
            float nd16 = nd8 * nd8;
            float wNormal = nd16 * nd16;
            float wDepth = exp(-geomDiff / depthScale);
            float wRough = exp(-abs(sampleTraceRough - traceRoughness) * 14.0);

            float4 sampleVal = reflection.FilterInput.Load(int3(samplePixel, 0));
            float sampleLogLuma = log2(1.0 + max(Luminance(sampleVal.rgb), 0.0));
            float wLuma = histLen > 6.0 ? exp(-abs(sampleLogLuma - centerLogLuma) / lumaPhi) : 1.0;
            float wKernel = Kernel[abs(dx)] * Kernel[abs(dy)];
            float w = wKernel * wNormal * wDepth * wRough * wLuma * stepWeight;

            if (w > 1e-4)
            {
                sumRadiance += sampleVal.rgb * w;
                sumHitDist += sampleVal.a * w;
                sumWeight += w;
            }
        }
    }

    reflection.FilterOutput.Store(pixel, float4(sumRadiance / sumWeight, sumHitDist / sumWeight));
}
