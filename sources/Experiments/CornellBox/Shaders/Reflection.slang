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

float ComputeReflectionLobeFade(float traceRoughness)
{
    return smoothstep(MirrorRoughnessThreshold, MirrorRoughnessThreshold + 0.012, traceRoughness);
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
    if (nDepth >= SkyLinearDepthThreshold || abs(nDepth - linearDepth) >= max(2.0, linearDepth * 0.04))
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

void EvaluateAxisDifferential(int2 pixel, int2 axisStep, int2 maxPixel, float3 worldPos, float3 normal,
                              float linearDepth, float2 renderSize, out float3 dPos, out float3 dNormal)
{
    float depthThreshold = max(1.5, linearDepth * 0.025);
    int2 pPlus = pixel + axisStep;
    int2 pMinus = pixel - axisStep;

    bool validPlus = false;
    float3 posPlus = worldPos;
    float3 normalPlus = normal;
    if (all(pPlus >= 0) && all(pPlus <= maxPixel))
    {
        float depthPlus = abs(reflection.CurrentLinearDepth.Load(int3(pPlus, 0)));
        if (depthPlus < SkyLinearDepthThreshold && abs(depthPlus - linearDepth) < depthThreshold)
        {
            normalPlus = normalize(reflection.NormalAndRoughness.Load(int3(pPlus, 0)).xyz);
            if (dot(normalPlus, normal) > 0.35)
            {
                float deviceDepthPlus = reflection.Depth.Load(int3(pPlus, 0));
                posPlus = ReconstructWorldPosition((float2(pPlus) + 0.5) / renderSize, deviceDepthPlus,
                                                   reflection.InverseJitteredViewProjection);
                validPlus = true;
            }
        }
    }

    bool validMinus = false;
    float3 posMinus = worldPos;
    float3 normalMinus = normal;
    if (all(pMinus >= 0) && all(pMinus <= maxPixel))
    {
        float depthMinus = abs(reflection.CurrentLinearDepth.Load(int3(pMinus, 0)));
        if (depthMinus < SkyLinearDepthThreshold && abs(depthMinus - linearDepth) < depthThreshold)
        {
            normalMinus = normalize(reflection.NormalAndRoughness.Load(int3(pMinus, 0)).xyz);
            if (dot(normalMinus, normal) > 0.35)
            {
                float deviceDepthMinus = reflection.Depth.Load(int3(pMinus, 0));
                posMinus = ReconstructWorldPosition((float2(pMinus) + 0.5) / renderSize, deviceDepthMinus,
                                                    reflection.InverseJitteredViewProjection);
                validMinus = true;
            }
        }
    }

    if (validPlus && validMinus)
    {
        dPos = 0.5 * (posPlus - posMinus);
        dNormal = 0.5 * (normalPlus - normalMinus);
    }
    else if (validPlus)
    {
        dPos = posPlus - worldPos;
        dNormal = normalPlus - normal;
    }
    else if (validMinus)
    {
        dPos = worldPos - posMinus;
        dNormal = normal - normalMinus;
    }
    else
    {
        dPos = 0.0;
        dNormal = 0.0;
    }

    float dNormalLenSq = dot(dNormal, dNormal);
    if (dNormalLenSq > 0.85 * 0.85)
    {
        dNormal *= 0.85 * rsqrt(dNormalLenSq);
    }
}

float3 TraceSingleReflectionRay(float3 reflOrigin, float3 reflDir, float traceRoughness, float extraConeSpread,
                                out float hitDist, out float3 hitVelocity, out bool hitDynamic)
{
    hitDist = 8192.0;
    hitVelocity = 0.0;
    hitDynamic = false;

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
            bool glassHitDynamic;
            float3 glassColor = ShadeSecondaryGlassHit(
                rHit, reflDir, reflection.Environment, reflection.Scene, reflection.Vertices, reflection.Indices,
                reflection.Materials, reflection.Instances, reflection.IrradianceAtlas, reflection.DistanceAtlas,
                reflection.ProbeOffsets, reflection.LinearSampler, extraConeSpread, glassHitDynamic);
            hitDynamic = hitDynamic || glassHitDynamic;

            return glassColor;
        }

        return ShadeSecondaryHit(rHit, reflDir, rDist, reflection.Environment, reflection.Scene, reflection.Materials,
                                 reflection.IrradianceAtlas, reflection.DistanceAtlas, reflection.ProbeOffsets,
                                 reflection.LinearSampler, extraConeSpread);
    }

    float starVis = saturate(1.0 - traceRoughness * 8.0);

    return EvaluateSky(reflDir, reflection.Environment, starVis, reflection.Environment.IsLunarDisk);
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

    float3 reflDir = reflect(-viewDir, normal);
    float lobeFade = ComputeReflectionLobeFade(traceRoughness);
    float effectiveAlpha = traceRoughness * traceRoughness * lobeFade;
    float kappa = EstimateConvexCurvature(pixel, worldPos, normal, linearDepth, renderSize);
    float maxVirtualDist = 2000.0 / (1.0 + 2.0 * kappa * 2000.0 / max(abs(dot(normal, viewDir)), 0.15));
    float maxConePixels = (maxVirtualDist / max(linearDepth + maxVirtualDist, 1.0)) * (2.5 * effectiveAlpha) *
                          float(reflection.Height) * 1.25;
    float coneJitterScale = smoothstep(0.35, 1.60, maxConePixels);
    float activeFade = lobeFade * coneJitterScale;
    float sampledAlpha = effectiveAlpha * coneJitterScale;

    if (activeFade > 0.0 && materialId != WaterMaterialId)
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
        float3 localHalf = SampleGGXVNDF(localView, sampledAlpha, u1, u2);
        float3 halfVec = normalize(tangent * localHalf.x + bitangent * localHalf.y + normal * localHalf.z);
        float3 sampledDir = reflect(-viewDir, halfVec);
        if (dot(sampledDir, normal) > 1e-3)
        {
            reflDir = normalize(sampledDir);
        }
    }

    float baseRayOffset = max(RayOffset, linearDepth * 0.0004);
    float3 tracedRadiance = 0.0;
    float hitDist = 8192.0;
    float3 hitVelocity = 0.0;
    bool hitDynamic = false;
    bool usedSubpixelCurvatureAA = false;

    if (activeFade <= 0.15 && materialId != WaterMaterialId)
    {
        int2 maxPixel = int2(reflection.Width - 1u, reflection.Height - 1u);
        float3 dPdx;
        float3 dNdx;
        float3 dPdy;
        float3 dNdy;
        EvaluateAxisDifferential(int2(pixel), int2(1, 0), maxPixel, worldPos, normal, linearDepth, renderSize, dPdx,
                                 dNdx);
        EvaluateAxisDifferential(int2(pixel), int2(0, 1), maxPixel, worldPos, normal, linearDepth, renderSize, dPdy,
                                 dNdy);

        float pixelNormalSpread = sqrt(dot(dNdx, dNdx) + dot(dNdy, dNdy));
        if (pixelNormalSpread > 0.10)
        {
            static const float2 RgssOffsets[4] = {
                float2(-0.375, -0.125),
                float2(0.125, -0.375),
                float2(-0.125, 0.375),
                float2(0.375, 0.125)
            };

            float3 sumSubRadiance = 0.0;
            float minSubHitDist = 8192.0;

            [unroll]
            for (int k = 0; k < 4; k++)
            {
                float2 subOffset = RgssOffsets[k];
                float3 subPos = worldPos + dPdx * subOffset.x + dPdy * subOffset.y;
                float3 subNormal = normalize(normal + dNdx * subOffset.x + dNdy * subOffset.y);
                float subNdotV = dot(subNormal, viewDir);
                if (subNdotV < 0.04)
                {
                    subNormal = normalize(subNormal + viewDir * (0.04 - subNdotV));
                }

                float3 subViewDir = normalize(reflection.CameraPosition - subPos);
                float3 subReflDir = reflect(-subViewDir, subNormal);
                float3 subReflOrigin = subPos + subNormal * baseRayOffset;

                float subHitDist;
                float3 subHitVel;
                bool subHitDyn;
                sumSubRadiance += TraceSingleReflectionRay(subReflOrigin, subReflDir, traceRoughness,
                                                           effectiveAlpha * 2.0, subHitDist, subHitVel, subHitDyn);
                minSubHitDist = min(minSubHitDist, subHitDist);
                if (subHitDyn)
                {
                    hitDynamic = true;
                    hitVelocity = subHitVel;
                }
            }

            tracedRadiance = sumSubRadiance * 0.25;
            hitDist = minSubHitDist;
            usedSubpixelCurvatureAA = true;
        }
    }

    if (!usedSubpixelCurvatureAA)
    {
        float3 reflOrigin = worldPos + normal * baseRayOffset;
        tracedRadiance = TraceSingleReflectionRay(reflOrigin, reflDir, traceRoughness, effectiveAlpha * 2.0, hitDist,
                                                  hitVelocity, hitDynamic);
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
        reflDynamicReactivity = 0.75;
        float3 virtualNow = worldPos - viewDir * hitDist;
        float4 clipNow = mul(float4(virtualNow, 1.0), reflection.PreviousViewProjection);
        float4 clipPrev = mul(float4(virtualNow - virtualVelocity, 1.0), reflection.PreviousViewProjection);
        if (clipNow.w > 1e-4 && clipPrev.w > 1e-4)
        {
            float2 ndcDelta = (clipPrev.xy / clipPrev.w) - (clipNow.xy / clipNow.w);
            float reflSpeed = length(ndcDelta * float2(0.5, -0.5) * renderSize);
            reflDynamicReactivity = max(0.65, saturate(reflSpeed * 2.0));
        }
    }

    if (length(mvPixels) > 0.15)
    {
        float virtualParallaxDist = hitDist / (1.0 + 2.0 * kappa * hitDist / max(abs(dot(normal, viewDir)), 0.15));
        float reflParallax = saturate(virtualParallaxDist / max(linearDepth + virtualParallaxDist, 1.0));
        reflDynamicReactivity = max(reflDynamicReactivity, saturate(length(mvPixels) * 0.55) * reflParallax);
    }

    float3 accumRadiance = tracedRadiance;
    float accumHitDist = hitDist;
    float histLen = 1.0;

    if (activeFade > 0.0 && materialId != WaterMaterialId &&
        (reflection.Reset & (FlagResetAll | FlagResetLight)) == 0u)
    {
        int2 maxPixel = int2(reflection.Width - 1u, reflection.Height - 1u);
        float expectedPrevDepth;
        float curvatureDepthCap = kappa > 0.01 ? max(0.6, 0.45 / kappa) : 1e6;
        float depthThreshold = min(ComputeTemporalDepthThreshold(worldPos, reflection.PreviousCameraPosition, normal,
                                                                 viewDir, movingDynamic, expectedPrevDepth),
                                   curvatureDepthCap);

        float2 surfacePrevUv = uv + motionVector + reflection.JitterDelta;
        float4 prevHist = 0.0;
        float2 prevMeta = 0.0;
        bool hasHistory = false;

        if (!movingDynamic && traceRoughness < 0.28)
        {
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
                        float virtualDepthThreshold =
                            min(max(2.5, prevPlaneDist * 0.015 * virtualSlope), curvatureDepthCap);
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
            float maxHist = lerp(4.0, 16.0, saturate((traceRoughness - 0.05) * 3.5));
            float hitDistRef = max(max(hitDist, prevHist.a), 1.0);
            float relHitDistDiff = abs(hitDist - prevHist.a) / hitDistRef;
            float hitDistTolerance = lerp(0.12, 0.75, saturate((traceRoughness - 0.04) * 4.5));
            if (relHitDistDiff > hitDistTolerance)
            {
                float disocclWeight = saturate((relHitDistDiff - hitDistTolerance) / max(hitDistTolerance, 0.10));
                maxHist = lerp(maxHist, 1.0, disocclWeight);
            }

            if (movingDynamic)
            {
                maxHist = min(maxHist, lerp(1.0, 2.0, coneJitterScale));
            }

            if (hitDynamic)
            {
                maxHist = min(maxHist, lerp(1.2, 2.2, saturate((traceRoughness - 0.08) * 4.0)));
            }

            if (!usedVirtualHistory)
            {
                maxHist = min(maxHist, lerp(maxHist, 2.0, saturate(length(mvPixels) * 0.5)));
            }

            maxHist = min(maxHist, lerp(16.0, 1.5, saturate(prevMeta.y * 1.35)));
            maxHist = lerp(1.0, maxHist, activeFade);
            reflDynamicReactivity = max(reflDynamicReactivity, prevMeta.y * 0.72);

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
    if (centerDepth >= SkyLinearDepthThreshold)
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

    float lobeFade = ComputeReflectionLobeFade(traceRoughness);
    if (lobeFade <= 0.0 || traceRoughness >= MaxReflectionRoughness || materialId == WaterMaterialId)
    {
        reflection.FilterOutput.Store(pixel, centerValue);

        return;
    }

    float2 renderSize = float2(reflection.Width, reflection.Height);
    float2 uv = (float2(pixel) + 0.5) / renderSize;
    float centerDeviceDepth = reflection.Depth.Load(int3(pixel, 0));
    float3 worldPos = ReconstructWorldPosition(uv, centerDeviceDepth, reflection.InverseJitteredViewProjection);
    float3 rayDir = GetCameraRayDirection(uv, reflection.InverseJitteredViewProjection, reflection.CameraPosition);
    float centerNdotR = dot(centerNormal, rayDir);

    int step = int(reflection.StepSize);
    float hitDist = centerValue.a;
    float kappa = EstimateConvexCurvature(pixel, worldPos, centerNormal, centerDepth, renderSize);
    float virtualDist = hitDist / (1.0 + 2.0 * kappa * hitDist / max(abs(centerNdotR), 0.15));
    float effectiveAlpha = traceRoughness * traceRoughness * lobeFade;
    float conePixels = clamp(
        (virtualDist / max(centerDepth + virtualDist, 1.0)) * (2.5 * effectiveAlpha) * float(reflection.Height) * 1.25,
        0.0, 20.0);
    float stepWeight = saturate((conePixels - float(step) * 0.30) / max(float(step) * 0.50, 0.25));
    if (stepWeight <= 0.001)
    {
        reflection.FilterOutput.Store(pixel, centerValue);

        return;
    }

    float histLen = reflection.PreviousHistoryMetadata.Load(int3(pixel, 0)).x;
    float rotFade = step >= 2 ? (1.0 - smoothstep(5.0, 12.0, histLen)) : 0.0;
    float rotSin = 0.0;
    float rotCos = 1.0;
    if (rotFade > 0.001)
    {
        float rotNoise;
        float unusedRotV;
        float unusedRotW;
        SampleSpatiotemporalBlueNoise(pixel ^ uint2(19u, 43u), reflection.FrameIndex + uint(step) * 11u, rotNoise,
                                      unusedRotV, unusedRotW);
        float rotAngle = (rotNoise - 0.5) * (PI * 0.5) * rotFade;
        rotSin = sin(rotAngle);
        rotCos = cos(rotAngle);
    }

    float normalSigma = clamp(effectiveAlpha * 3.2 + 0.018, 0.018, 0.25);
    float invNormalSigmaSq = 1.0 / (normalSigma * normalSigma);
    float depthScale = max(1.4 + centerDepth * 0.0035 * float(step), 1.0);
    bool useLumaWeight = histLen > 6.0;
    float centerLogLuma = useLumaWeight ? log2(1.0 + max(Luminance(centerValue.rgb), 0.0)) : 0.0;
    float lumaPhi = lerp(18.0, 6.5, saturate((histLen - 6.0) / 10.0));

    float3 sumRadiance = centerValue.rgb;
    float sumHitDist = hitDist;
    float sumWeight = 1.0;
    int2 maxPixel = int2(reflection.Width - 1u, reflection.Height - 1u);

    static const float Kernel[2] = { 1.0, 0.5 };
    for (int dy = -1; dy <= 1; dy++)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            if (dx == 0 && dy == 0)
            {
                continue;
            }

            float2 baseOffset = float2(float(dx), float(dy)) * float(step);
            int2 rotatedOffset = rotFade > 0.001
                                     ? int2(round(float2(baseOffset.x * rotCos - baseOffset.y * rotSin,
                                                         baseOffset.x * rotSin + baseOffset.y * rotCos)))
                                     : int2(dx, dy) * step;
            int2 samplePixel = clamp(int2(pixel) + rotatedOffset, int2(0, 0), maxPixel);
            float sampleDepth = abs(reflection.CurrentLinearDepth.Load(int3(samplePixel, 0)));
            if (sampleDepth >= SkyLinearDepthThreshold)
            {
                continue;
            }

            float4 sampleAlbedoMat = reflection.AlbedoAndMaterial.Load(int3(samplePixel, 0));
            uint sampleMatId = DecodeMaterialId(sampleAlbedoMat.a);
            if (sampleMatId == WaterMaterialId)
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
            float geomDiff = ComputeTangentPlaneDepthDiff(sampleUv, sampleDepth, centerDepth, centerNormal, centerNdotR,
                                                          reflection.InverseJitteredViewProjection,
                                                          reflection.CameraPosition);
            float normalAngleSq = max(0.0, 2.0 - 2.0 * saturate(dot(centerNormal, sampleNormal)));
            float wNormal = exp(-normalAngleSq * invNormalSigmaSq);
            float wDepth = exp(-geomDiff / depthScale);
            float wRough = exp(-abs(sampleTraceRough - traceRoughness) * 14.0);

            float4 sampleVal = reflection.FilterInput.Load(int3(samplePixel, 0));
            float wLuma = 1.0;
            if (useLumaWeight)
            {
                float sampleLogLuma = log2(1.0 + max(Luminance(sampleVal.rgb), 0.0));
                wLuma = exp(-abs(sampleLogLuma - centerLogLuma) / lumaPhi);
            }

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
