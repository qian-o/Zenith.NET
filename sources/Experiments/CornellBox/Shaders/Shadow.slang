#include "Common.slang"

static const float AoRadius = 135.0;
static const uint FlagResetAll = 1u << 0;
static const uint FlagResetLight = 1u << 1;

struct ShadowConstants
{
    float4x4 InverseJitteredViewProjection;

    private float4 CameraPositionAndFrame;

    private float4 PreviousCameraPositionAndPadding;

    private uint4 RenderConfig;

    private float4 JitterDeltaAndNight;

    private float4 KeyLightDirectionAndSoftCos;

    DescriptorHandle<RaytracingAccelerationStructure> Scene;

    DescriptorHandle<Texture2D<float4>> AlbedoAndMaterial;

    DescriptorHandle<Texture2D<float4>> NormalAndRoughness;

    DescriptorHandle<Texture2D<float>> Depth;

    DescriptorHandle<Texture2D<float2>> MotionVectors;

    DescriptorHandle<Texture2D<float>> PreviousLinearDepth;

    DescriptorHandle<WTexture2D<float>> CurrentLinearDepth;

    DescriptorHandle<Texture2D<float4>> PreviousHistory;

    DescriptorHandle<WTexture2D<float4>> CurrentHistory;

    DescriptorHandle<Texture2D<float4>> FilterInput;

    DescriptorHandle<WTexture2D<float4>> FilterOutput;

    DescriptorHandle<Texture2D<float2>> PreviousHistoryLength;

    DescriptorHandle<WTexture2D<float2>> CurrentHistoryLength;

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

    property uint Reset
    {
        get {
            return RenderConfig.z;
        }
    }

    property uint StepSize
    {
        get {
            return RenderConfig.w;
        }
    }

    property float2 JitterDelta
    {
        get {
            return JitterDeltaAndNight.xy;
        }
    }

    property float NightLightIntensity
    {
        get {
            return JitterDeltaAndNight.z;
        }
    }

    property float3 KeyLightDirection
    {
        get {
            return KeyLightDirectionAndSoftCos.xyz;
        }
    }

    property float SoftKeyCosRadius
    {
        get {
            return KeyLightDirectionAndSoftCos.w;
        }
    }
};

ConstantBuffer<ShadowConstants> shadow;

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

    return sqrt(saturate((query.CommittedRayT() / AoRadius - 0.05) / 0.95));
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

[shader("compute")]
[numthreads(8, 8, 1)]
void TraceShadowCS(uint3 dispatchThreadId: SV_DispatchThreadID)
{
    uint2 pixel = dispatchThreadId.xy;
    if (pixel.x >= shadow.Width || pixel.y >= shadow.Height)
    {
        return;
    }

    float deviceDepth = shadow.Depth.Load(int3(pixel, 0));
    if (deviceDepth >= 0.999999)
    {
        shadow.CurrentLinearDepth.Store(pixel, SkyLinearDepth);
        shadow.CurrentHistory.Store(pixel, float4(1.0, 1.0, 1.0, 1.0));
        shadow.CurrentHistoryLength.Store(pixel, float2(0.0, 0.0));

        return;
    }

    float2 renderSize = float2(shadow.Width, shadow.Height);
    float2 uv = (float2(pixel) + 0.5) / renderSize;
    float3 worldPos = ReconstructWorldPosition(uv, deviceDepth, shadow.InverseJitteredViewProjection);
    float linearDepth = length(worldPos - shadow.CameraPosition);
    float3 viewDir = (shadow.CameraPosition - worldPos) / max(linearDepth, 1e-4);

    float4 albedoMat = shadow.AlbedoAndMaterial.Load(int3(pixel, 0));
    uint materialId = DecodeMaterialId(albedoMat.a);
    bool isWater = materialId == WaterMaterialId;

    float4 normalRough = shadow.NormalAndRoughness.Load(int3(pixel, 0));
    float3 normal = normalize(normalRough.xyz);
    bool isDynamic = normalRough.w < 0.0;

    float u;
    float v;
    float uRange;
    SampleSpatiotemporalBlueNoise(pixel, shadow.FrameIndex, u, v, uRange);

    float grazingScale = clamp(1.0 / max(abs(dot(normal, viewDir)), 0.20), 1.0, 3.0);
    float bias = max(0.05, (linearDepth * 0.00035 + (linearDepth * linearDepth) * 1.5e-7) * grazingScale);
    float3 shadowOrigin = worldPos + normal * bias;

    float sunVis = 0.0;
    float3 keyDir = shadow.KeyLightDirection;
    if (dot(normal, keyDir) > 0.0)
    {
        float3 sunDir = SampleConeDirection(keyDir, shadow.SoftKeyCosRadius, u, v);
        sunVis =
            TraceVisibilityRay(shadow.Scene, shadowOrigin + keyDir * (bias * 0.35), sunDir, RayMaxDistance) ? 1.0 : 0.0;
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
            areaVis = TraceVisibilityRay(shadow.Scene, shadowOrigin, dirToLight, dist - (belowCoffer ? 1.5 : 0.15))
                          ? 1.0
                          : 0.0;
        }
    }

    float aoU;
    float aoV;
    float unusedAoW;
    SampleSpatiotemporalBlueNoise(pixel ^ uint2(29u, 47u), shadow.FrameIndex + 17u, aoU, aoV, unusedAoW);
    float ao = TraceAO(shadowOrigin, normal, aoU, aoV);

    float nightVis = 1.0;
    if (shadow.NightLightIntensity > 0.001)
    {
        float scores[NightLightCount];
        uint bestIdx = 0u;
        float bestScore = 0.0;
        float totalScore = 0.0;
        for (uint i = 0u; i < NightLightCount; i++)
        {
            float3 L;
            float dist;
            float att = ComputeNightLightAttenuation(i, worldPos, L, dist);
            float s = att > 0.0 ? att * Luminance(NightLightFluxAndRadius[i].xyz) * saturate(dot(normal, L)) : 0.0;
            scores[i] = s;
            totalScore += s;
            if (s > bestScore)
            {
                bestScore = s;
                bestIdx = i;
            }
        }

        if (totalScore > 1e-9)
        {
            float nightU = frac(u + 0.32471796);
            float nightV = frac(v + 0.75487767);
            float visBest = TraceNightLightSoftVis(bestIdx, shadowOrigin, nightU, nightV);
            float restScore = max(totalScore - bestScore, 0.0);
            if (restScore > bestScore * 0.01)
            {
                float threshold = uRange * restScore;
                float accum = 0.0;
                uint secondIdx = bestIdx;
                for (uint i = 0u; i < NightLightCount; i++)
                {
                    if (i == bestIdx || scores[i] <= 0.0)
                    {
                        continue;
                    }

                    accum += scores[i];
                    secondIdx = i;
                    if (accum >= threshold)
                    {
                        break;
                    }
                }

                float visRest =
                    TraceNightLightSoftVis(secondIdx, shadowOrigin, frac(nightU + 0.37), frac(nightV + 0.61));
                nightVis = (bestScore * visBest + restScore * visRest) / totalScore;
            }
            else
            {
                nightVis = visBest;
            }
        }
    }

    float4 currentSignal = float4(sunVis, areaVis, ao, nightVis);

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
                float maxHist =
                    movingDynamic ? 6.0 : lerp(32.0, 10.0, saturate(pixelSpeed * 0.22)) * subpixelBalance;
                geoHistoryLen = min(prevHistLen.x + 1.0, maxHist);

                bool resetLight = (shadow.Reset & FlagResetLight) != 0u;
                lightHistoryLen = resetLight ? 1.0 : min(prevHistLen.y + 1.0, maxHist);
                if (!resetLight && (prevHist.r > 0.98 || prevHist.r < 0.02) && abs(currentSignal.r - prevHist.r) > 0.80)
                {
                    lightHistoryLen = min(lightHistoryLen, 4.0);
                }

                float areaHistoryLen = isWater ? min(lightHistoryLen, 5.0) : geoHistoryLen;
                if (isWater && !resetLight && (prevHist.g > 0.98 || prevHist.g < 0.02) &&
                    abs(currentSignal.g - prevHist.g) > 0.80)
                {
                    areaHistoryLen = min(areaHistoryLen, 4.0);
                }

                float nightHistoryLen = lightHistoryLen;
                if (!resetLight && (prevHist.a > 0.96 || prevHist.a < 0.04) && abs(currentSignal.a - prevHist.a) > 0.75)
                {
                    nightHistoryLen = min(nightHistoryLen, 4.0);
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

[shader("compute")]
[numthreads(8, 8, 1)]
void FilterShadowCS(uint3 dispatchThreadId: SV_DispatchThreadID)
{
    uint2 pixel = dispatchThreadId.xy;
    if (pixel.x >= shadow.Width || pixel.y >= shadow.Height)
    {
        return;
    }

    float centerDepth = abs(shadow.PreviousLinearDepth.Load(int3(pixel, 0)));
    if (centerDepth >= SkyLinearDepthThreshold)
    {
        shadow.FilterOutput.Store(pixel, float4(1.0, 1.0, 1.0, 1.0));

        return;
    }

    uint centerMaterialId = DecodeMaterialId(shadow.AlbedoAndMaterial.Load(int3(pixel, 0)).a);
    bool isCenterWater = centerMaterialId == WaterMaterialId;
    float3 centerNormal = normalize(shadow.NormalAndRoughness.Load(int3(pixel, 0)).xyz);
    float4 centerValue = shadow.FilterInput.Load(int3(pixel, 0));
    float2 histLens = shadow.PreviousHistoryLength.Load(int3(pixel, 0));
    float geoHist = histLens.x;
    float lightHist = histLens.y;

    float2 renderSize = float2(shadow.Width, shadow.Height);
    float2 uv = (float2(pixel) + 0.5) / renderSize;
    float3 rayDir = GetCameraRayDirection(uv, shadow.InverseJitteredViewProjection, shadow.CameraPosition);
    float centerNdotR = dot(centerNormal, rayDir);

    int step = int(shadow.StepSize);
    float step4WeightGeo = step == 4 ? (1.0 - smoothstep(6.0, 16.0, geoHist)) : 1.0;
    float step4WeightLight = step == 4 ? (1.0 - smoothstep(6.0, 16.0, lightHist)) : 1.0;
    if (step4WeightGeo <= 0.0 && step4WeightLight <= 0.0)
    {
        shadow.FilterOutput.Store(pixel, centerValue);

        return;
    }

    float minHist = min(geoHist, lightHist);
    float rotFade = step >= 2 ? (1.0 - smoothstep(6.0, 14.0, minHist)) : 0.0;
    float rotSin = 0.0;
    float rotCos = 1.0;
    if (rotFade > 0.001)
    {
        float rotNoise;
        float unusedRotV;
        float unusedRotW;
        SampleSpatiotemporalBlueNoise(pixel ^ uint2(13u, 37u), shadow.FrameIndex + uint(step) * 7u, rotNoise,
                                      unusedRotV, unusedRotW);
        float rotAngle = (rotNoise - 0.5) * (PI * 0.5) * rotFade;
        rotSin = sin(rotAngle);
        rotCos = cos(rotAngle);
    }

    int2 maxPixel = int2(shadow.Width - 1u, shadow.Height - 1u);
    float basePlaneScale = 1.4 + centerDepth * 0.0032 * float(step);
    float geoDepthScale = max(basePlaneScale * (geoHist < 6.0 ? 1.8 : 1.0), 0.85);
    float lightDepthScale = max(basePlaneScale * (lightHist < 6.0 ? 2.0 : 1.0), 0.85);

    float sumArea = centerValue.g;
    float sumWeightArea = 1.0;
    float sumAo = centerValue.b;
    float sumWeightAo = 1.0;
    float2 sumLight = centerValue.ra;
    float sumWeightLight = 1.0;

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
            float sampleDepth = abs(shadow.PreviousLinearDepth.Load(int3(samplePixel, 0)));
            if (sampleDepth >= SkyLinearDepthThreshold)
            {
                continue;
            }

            uint sampleMaterialId = DecodeMaterialId(shadow.AlbedoAndMaterial.Load(int3(samplePixel, 0)).a);
            if ((sampleMaterialId == WaterMaterialId) != isCenterWater)
            {
                continue;
            }

            float3 sampleNormal = normalize(shadow.NormalAndRoughness.Load(int3(samplePixel, 0)).xyz);
            float2 sampleUv = (float2(samplePixel) + 0.5) / renderSize;
            float geomDiff = ComputeTangentPlaneDepthDiff(sampleUv, sampleDepth, centerDepth, centerNormal, centerNdotR,
                                                          shadow.InverseJitteredViewProjection, shadow.CameraPosition);
            float nd = saturate(dot(centerNormal, sampleNormal));
            float nd2 = nd * nd;
            float nd4 = nd2 * nd2;
            float nd8 = nd4 * nd4;
            float nd16 = nd8 * nd8;
            float wKernel = Kernel[abs(dx)] * Kernel[abs(dy)];
            float4 sampleValue = shadow.FilterInput.Load(int3(samplePixel, 0));

            float wNormalGeo = geoHist < 6.0 ? (nd8 * nd4) : (nd16 * nd16);
            float wGeo = wKernel * exp(-geomDiff / geoDepthScale) * wNormalGeo * step4WeightGeo;
            if (wGeo > 1e-4)
            {
                sumAo += sampleValue.b * wGeo;
                sumWeightAo += wGeo;
            }

            float wNormalLight = lightHist < 6.0 ? (nd4 * nd2) : (nd16 * nd16);
            float wLight = wKernel * exp(-geomDiff / lightDepthScale) * wNormalLight * step4WeightLight;
            if (wLight > 1e-4)
            {
                sumLight += sampleValue.ra * wLight;
                sumWeightLight += wLight;
            }

            float wArea = isCenterWater ? wLight : wGeo;
            if (wArea > 1e-4)
            {
                sumArea += sampleValue.g * wArea;
                sumWeightArea += wArea;
            }
        }
    }

    float outArea = sumArea / sumWeightArea;
    float outAo = sumAo / sumWeightAo;
    float2 outLight = sumLight / sumWeightLight;
    shadow.FilterOutput.Store(pixel, float4(outLight.x, outArea, outAo, outLight.y));
}
