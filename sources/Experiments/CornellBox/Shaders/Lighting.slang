#include "Common/Shading.slang"

static const uint FlagReset = 1u << 0;
static const uint FlagHasReactiveMask = 1u << 1;

struct LightingConstants
{
    float4x4 InverseJitteredViewProjection;

    private float4 CameraPositionAndFlags;

    private float4 RenderConfig;

    private float4 CameraRayTopLeftAndPadding;

    private float4 CameraRayStepXAndPadding;

    private float4 CameraRayStepYAndPadding;

    private float4 CameraForwardAndPadding;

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

    DescriptorHandle<Texture2D<float>> PreviousLinearDepth;

    DescriptorHandle<Texture2D<float4>> ShadowAO;

    DescriptorHandle<Texture2D<float2>> ShadowHistoryLength;

    DescriptorHandle<Texture2D<float4>> Reflection;

    DescriptorHandle<Texture2D<float2>> ReflectionMetadata;

    DescriptorHandle<Texture2D<float4>> IrradianceAtlas;

    DescriptorHandle<Texture2D<float2>> DistanceAtlas;

    DescriptorHandle<Texture2D<float4>> ProbeOffsets;

    DescriptorHandle<SamplerState> LinearSampler;

    DescriptorHandle<Texture2D<float4>> SkyLut;

    DescriptorHandle<SamplerState> SkySampler;

    DescriptorHandle<WTexture2D<float4>> Color;

    DescriptorHandle<WTexture2D<float>> ReactiveMask;

    property float3 CameraPosition
    {
        get {
            return CameraPositionAndFlags.xyz;
        }
    }

    property uint Flags
    {
        get {
            return asuint(CameraPositionAndFlags.w);
        }
    }

    property float2 RenderSize
    {
        get {
            return RenderConfig.xy;
        }
    }

    property float PixelFootprintScale
    {
        get {
            return RenderConfig.z;
        }
    }

    property float3 CameraRayTopLeft
    {
        get {
            return CameraRayTopLeftAndPadding.xyz;
        }
    }

    property float3 CameraRayStepX
    {
        get {
            return CameraRayStepXAndPadding.xyz;
        }
    }

    property float3 CameraRayStepY
    {
        get {
            return CameraRayStepYAndPadding.xyz;
        }
    }

    property float3 CameraForward
    {
        get {
            return CameraForwardAndPadding.xyz;
        }
    }
};

ConstantBuffer<LightingConstants> lighting;

float3 EvaluateWaterSubsurface(SceneEnvironment env, float3 worldPos, float3 normal, float3 viewDir, float sunVis,
                               float floorSunVis, float ao, float nightVis, float3 ddgiIrradiance)
{
    float3 refrDir;
    float2 minXZ;
    float2 maxXZ;
    float tCavity;
    float3 cavityPos;
    float3 cavityNormal;
    bool hitPier;
    IntersectPoolBasin(worldPos, normal, viewDir, -0.05, refrDir, minXZ, maxXZ, tCavity, cavityPos, cavityNormal,
                       hitPier);

    float3 nightBasinIrr = EvaluateNightLightsSecondary(env, float3(cavityPos.x, WaterSurfaceY + 0.2, cavityPos.z),
                                                        cavityNormal, float3(1.0)) *
                           (lerp(0.45, 1.0, nightVis) * 0.65);

    float3 basinRadiance = EvaluatePoolBasinShading(env, cavityPos, cavityNormal, minXZ, maxXZ, tCavity, floorSunVis,
                                                    ao, ddgiIrradiance, nightBasinIrr, hitPier, true, refrDir);
    float waveTilt = dot(normal, env.KeyLightDirection) - env.KeyLightDirection.y;
    float slopeShade = 1.0 + clamp(waveTilt * 1.35, -0.10, 0.12) * saturate(sunVis * 0.75 + 0.25);

    return basinRadiance * slopeShade;
}

float ComputeDirectSpecularAaVariance(uint2 pixel, uint width, uint height, float3 worldPos, float3 normal,
                                      float pixelFootprint)
{
    float maxNeighborDist = max(pixelFootprint * 3.5, 0.5);
    float maxNeighborDistSq = maxNeighborDist * maxNeighborDist;
    float normalDiffSqSum = 0.0;

    [unroll]
    for (uint axis = 0u; axis < 2u; axis++)
    {
        uint2 nPixel = pixel + (axis == 0u ? uint2(1u, 0u) : uint2(0u, 1u));
        if (nPixel.x >= width || nPixel.y >= height)
        {
            continue;
        }

        float nDepth = lighting.Depth.Load(int3(nPixel, 0));
        if (nDepth >= 0.999999)
        {
            continue;
        }

        float2 nUv = (float2(nPixel) + 0.5) / lighting.RenderSize;
        float3 delta = ReconstructWorldPosition(nUv, nDepth, lighting.InverseJitteredViewProjection) - worldPos;
        if (dot(delta, delta) <= maxNeighborDistSq)
        {
            float3 dn = normalize(lighting.NormalAndRoughness.Load(int3(nPixel, 0)).xyz) - normal;
            normalDiffSqSum += dot(dn, dn);
        }
    }

    return min(0.12 * normalDiffSqSum, 0.065);
}

float EvaluateReactivity(uint2 pixel, float2 motionVector, float linearDepth, bool isDynamicNow)
{
    if ((lighting.Flags & FlagReset) != 0u)
    {
        return 0.0;
    }

    float2 prevUv = (float2(pixel) + 0.5) / lighting.RenderSize + motionVector;
    if (any(prevUv < 0.0) || any(prevUv > 1.0))
    {
        return 0.85;
    }

    int2 prevCenter = int2(prevUv * lighting.RenderSize);
    int2 maxPixel = int2(lighting.RenderSize) - 1;
    float maxPrevDepth = 0.0;
    bool wasDynamicNearby = false;
    static const int2 Offsets[5] = { int2(0, 0), int2(-1, 0), int2(1, 0), int2(0, -1), int2(0, 1) };

    for (int i = 0; i < 5; i++)
    {
        int2 p = clamp(prevCenter + Offsets[i], int2(0, 0), maxPixel);
        float rawPrev = lighting.PreviousLinearDepth.Load(int3(p, 0));
        maxPrevDepth = max(maxPrevDepth, abs(rawPrev));
        if (rawPrev < 0.0)
        {
            wasDynamicNearby = true;
        }
    }

    float pixelSpeed = length(motionVector * lighting.RenderSize);
    float reactivity = 0.0;

    if (isDynamicNow)
    {
        reactivity = 0.08 * saturate(pixelSpeed * 0.20);
    }
    else if (wasDynamicNearby)
    {
        reactivity = 0.65;
    }
    else if (pixelSpeed > 0.15 && maxPrevDepth > 0.0 && (linearDepth - maxPrevDepth) > max(16.0, linearDepth * 0.06))
    {
        reactivity = 0.65 * saturate((pixelSpeed - 0.15) * 0.5);
    }

    return reactivity;
}

float3 ShadeOpaqueSurface(uint materialId, float3 position, float3 shadingNormal, float3 viewDir, float pixelFootprint,
                          float3 albedo, float roughness, float directAaVariance, SceneMaterial material, float3 F0,
                          float3 envBaseSpec, float envCoatSpecScalar, float sunVis, float areaVis, float waterSunVis,
                          float ao, float nightVis, out float3 outDdgiIrradiance)
{
    float metallic = saturate(material.Metallic);
    float clearcoat = saturate(material.Clearcoat);
    float clearcoatRoughness = max(material.ClearcoatRoughness, MinimumRoughness);
    float directRoughness = clamp(sqrt(roughness * roughness + directAaVariance), MinimumRoughness, 1.0);
    float directCoatRoughness =
        clamp(sqrt(clearcoatRoughness * clearcoatRoughness + directAaVariance), MinimumRoughness, 1.0);
    float NdotV = saturate(dot(shadingNormal, viewDir));
    bool isPrimaryWater = materialId == WaterMaterialId;
    float3 surfaceAlbedo = isPrimaryWater ? 0.0 : albedo;
    if (!isPrimaryWater && clearcoat > 0.5 && metallic < 0.5)
    {
        float coatPath = 1.0 / max(NdotV, 0.22);
        surfaceAlbedo = pow(max(surfaceAlbedo, 1e-4), lerp(1.0, min(coatPath * 0.68, 1.45), clearcoat * 0.45));
    }

    float3 sunDirect = 0.0;
    float sunNdotL = dot(shadingNormal, lighting.Environment.KeyLightDirection);
    if (sunVis > 0.0 && sunNdotL > 0.0)
    {
        float sunSpecScale = ComputeRefractiveSunTransmittance(lighting.Environment.KeyLightDirection, position,
                                                               lighting.Environment.ElapsedSeconds);
        float microShadow = ComputeMicroShadow(ao, sunNdotL);
        sunDirect = EvaluateDirectSunPBR(lighting.Environment, surfaceAlbedo, F0, directRoughness, metallic, clearcoat,
                                         directCoatRoughness, shadingNormal, viewDir, sunSpecScale) *
                    (sunVis * microShadow);
    }

    float3 F = FresnelSchlick(NdotV, F0);
    float3 kd = saturate(1.0 - envBaseSpec) * (1.0 - metallic) * (1.0 - envCoatSpecScalar);
    bool hasDiffuse = any(kd * surfaceAlbedo > 1e-4);

    float3 ceilingDiffuse = (hasDiffuse && areaVis > 0.0)
                                ? kd * surfaceAlbedo *
                                      EvaluateClippedQuadIrradiance(lighting.Environment, position, shadingNormal) *
                                      areaVis
                                : 0.0;

    float3 nightDirect =
        EvaluateNightLightsPBR(lighting.Environment, position, shadingNormal, viewDir, surfaceAlbedo, F0,
                               directRoughness, metallic, clearcoat, directCoatRoughness, nightVis, ao);

    outDdgiIrradiance =
        SampleDDGIIrradiance(position, shadingNormal, viewDir, lighting.Environment, lighting.IrradianceAtlas,
                             lighting.DistanceAtlas, lighting.ProbeOffsets, lighting.LinearSampler);
    float3 multiBounceAo = lerp(float3(1.0), EvaluateMultiBounceAO(ao, surfaceAlbedo), 0.92);
    float3 indirectDiffuse = hasDiffuse ? kd * surfaceAlbedo * outDdgiIrradiance * multiBounceAo : 0.0;
    float3 emission =
        EvaluateMaterialEmission(materialId, material, lighting.Environment, position, pixelFootprint, viewDir);
    float3 caustics = hasDiffuse ? EvaluateGlassCaustics(lighting.Environment, position, shadingNormal, sunVis, areaVis,
                                                         nightVis, kd * surfaceAlbedo)
                                 : 0.0;
    float3 subsurface =
        isPrimaryWater ? (1.0 - F) * EvaluateWaterSubsurface(lighting.Environment, position, shadingNormal, viewDir,
                                                             sunVis, waterSunVis, ao, nightVis, outDdgiIrradiance)
                       : 0.0;

    return max(sunDirect + ceilingDiffuse + indirectDiffuse + caustics, 0.0) + nightDirect + subsurface + emission;
}

[shader("compute")]
[numthreads(8, 8, 1)]
void LightingCS(uint3 dispatchThreadId: SV_DispatchThreadID)
{
    uint2 pixel = dispatchThreadId.xy;
    uint width = uint(lighting.RenderSize.x);
    uint height = uint(lighting.RenderSize.y);
    if (pixel.x >= width || pixel.y >= height)
    {
        return;
    }

    float deviceDepth = lighting.Depth.Load(int3(pixel, 0));
    if (deviceDepth >= 0.999999)
    {
        return;
    }

    float4 albedoMat = lighting.AlbedoAndMaterial.Load(int3(pixel, 0));
    uint materialId = DecodeMaterialId(albedoMat.a);
    SceneMaterial material = lighting.Materials[materialId];
    if (material.Transmission > 0.5)
    {
        return;
    }

    float2 uv = (float2(pixel) + 0.5) / lighting.RenderSize;
    float3 albedo = albedoMat.rgb * albedoMat.rgb;

    float4 normalRough = lighting.NormalAndRoughness.Load(int3(pixel, 0));
    float3 normal = normalize(normalRough.xyz);
    bool isDynamic = normalRough.w < 0.0;
    float effectiveRoughness = max(abs(normalRough.w), MinimumRoughness);

    float3 worldPos = ReconstructWorldPosition(uv, deviceDepth, lighting.InverseJitteredViewProjection);
    float3 toCamera = lighting.CameraPosition - worldPos;
    float linearDepth = length(toCamera);
    float3 viewDir = toCamera / max(linearDepth, 1e-4);

    float pixelFootprint = linearDepth * lighting.PixelFootprintScale;
    float4 shadowAO = lighting.ShadowAO.Load(int3(pixel, 0));
    bool isWater = materialId == WaterMaterialId;
    float sunVis = shadowAO.r;
    float areaVis = isWater ? 0.0 : shadowAO.g;
    float waterSunVis = isWater ? shadowAO.g : 0.0;
    float ao = shadowAO.b;
    float nightVis = shadowAO.a;

    float clearcoat = saturate(material.Clearcoat);
    float NdotV = saturate(dot(normal, viewDir));
    float3 F0;
    float3 envBaseSpec;
    float envCoatSpec;
    float clearcoatRoughness;
    bool usesClearcoatLobe;
    float traceRoughness;
    float maxSpecAlbedo;
    float rayWeight;
    EvaluateSurfaceSpecularFactors(material, albedo, effectiveRoughness, NdotV, F0, envBaseSpec, envCoatSpec,
                                   clearcoatRoughness, usesClearcoatLobe, traceRoughness, maxSpecAlbedo, rayWeight);

    float directAaVariance =
        isWater ? 0.0 : ComputeDirectSpecularAaVariance(pixel, width, height, worldPos, normal, pixelFootprint);
    float3 ddgiIrradiance;
    float3 directAndDiffuse = ShadeOpaqueSurface(
        materialId, worldPos, normal, viewDir, pixelFootprint, albedo, effectiveRoughness, directAaVariance, material,
        F0, envBaseSpec, envCoatSpec, sunVis, areaVis, waterSunVis, ao, nightVis, ddgiIrradiance);

    float baseRayCoverage =
        usesClearcoatLobe ? (1.0 - smoothstep(0.06, 0.22, effectiveRoughness)) * rayWeight : rayWeight;
    float coatRayCoverage = clearcoat > 0.0 ? rayWeight : 0.0;
    float3 reflRadiance = rayWeight > 1e-3 ? lighting.Reflection.Load(int3(pixel, 0)).rgb : 0.0;

    float3 roughSpecIrr = ddgiIrradiance;
    if (min(baseRayCoverage, coatRayCoverage) < 0.999)
    {
        float3 reflDir = reflect(-viewDir, normal);
        if (effectiveRoughness < 0.85)
        {
            float3 roughSpecDir = GetSpecularDominantDirection(normal, reflDir, effectiveRoughness);
            roughSpecIrr =
                SampleDDGIIrradiance(worldPos, roughSpecDir, viewDir, lighting.Environment, lighting.IrradianceAtlas,
                                     lighting.DistanceAtlas, lighting.ProbeOffsets, lighting.LinearSampler);
        }

        roughSpecIrr = BlendExteriorSkyFallback(worldPos, reflDir, roughSpecIrr, 0.85, lighting.Environment,
                                                lighting.SkyLut, lighting.SkySampler, effectiveRoughness);
    }

    float3 baseEnv = lerp(roughSpecIrr, reflRadiance, baseRayCoverage);
    float3 coatEnv = lerp(roughSpecIrr, reflRadiance, coatRayCoverage);

    float baseAreaScale = areaVis * (1.0 - baseRayCoverage);
    float coatAreaScale = areaVis * (1.0 - coatRayCoverage);
    float3 analyticAreaSpec = 0.0;
    if (max(baseAreaScale, coatAreaScale) > 1e-4)
    {
        float3 baseAreaSpec =
            EvaluateAreaLightSpecular(lighting.Environment, worldPos, normal, viewDir, effectiveRoughness, F0) *
            ((1.0 - envCoatSpec) * baseAreaScale);
        float3 coatAreaSpec = clearcoat > 0.0 ? EvaluateAreaLightSpecular(lighting.Environment, worldPos, normal,
                                                                          viewDir, clearcoatRoughness, float3(0.04)) *
                                                    (clearcoat * coatAreaScale)
                                              : 0.0;
        analyticAreaSpec = baseAreaSpec + coatAreaSpec;
    }

    float specOccBase = isWater ? lerp(1.0, ao, 0.25) : ComputeSpecularOcclusion(NdotV, ao, effectiveRoughness);
    float specOccCoat = envCoatSpec > 0.0
                            ? (isWater ? lerp(1.0, ao, 0.25) : ComputeSpecularOcclusion(NdotV, ao, clearcoatRoughness))
                            : 0.0;
    float3 specularRadiance = baseEnv * (envBaseSpec * (1.0 - envCoatSpec) * specOccBase) +
                              coatEnv * (envCoatSpec * specOccCoat) + analyticAreaSpec;

    float3 totalColor = ApplyAerialPerspective(directAndDiffuse + specularRadiance, linearDepth, lighting.Environment);
    lighting.Color.Store(pixel, float4(totalColor, 1.0));

    if ((lighting.Flags & FlagHasReactiveMask) != 0u)
    {
        float2 motionVector = lighting.MotionVectors.Load(int3(pixel, 0));
        float pixelSpeed = length(motionVector * lighting.RenderSize);
        float reactivity = EvaluateReactivity(pixel, motionVector, linearDepth, isDynamic);
        if ((lighting.Flags & FlagReset) == 0u && !lighting.Environment.IsPaused && pixelSpeed < 0.25)
        {
            float lightHist = lighting.ShadowHistoryLength.Load(int3(pixel, 0)).y;
            reactivity = max(reactivity, (1.0 - saturate((lightHist - 1.0) / 3.5)) * 0.42);
        }

        if (rayWeight > 1e-3)
        {
            float reflReactivity = lighting.ReflectionMetadata.Load(int3(pixel, 0)).y;
            reactivity = max(reactivity, reflReactivity * rayWeight * saturate(maxSpecAlbedo * 3.5));
        }

        if (isWater && !lighting.Environment.IsPaused)
        {
            reactivity = max(reactivity, 0.12);
        }

        lighting.ReactiveMask.Store(pixel, saturate(reactivity));
    }
}

[shader("compute")]
[numthreads(8, 8, 1)]
void GlassCS(uint3 dispatchThreadId: SV_DispatchThreadID)
{
    uint2 pixel = dispatchThreadId.xy;
    uint width = uint(lighting.RenderSize.x);
    uint height = uint(lighting.RenderSize.y);
    if (pixel.x >= width || pixel.y >= height)
    {
        return;
    }

    float deviceDepth = lighting.Depth.Load(int3(pixel, 0));
    if (deviceDepth >= 0.999999)
    {
        return;
    }

    float4 albedoMat = lighting.AlbedoAndMaterial.Load(int3(pixel, 0));
    uint materialId = DecodeMaterialId(albedoMat.a);
    SceneMaterial material = lighting.Materials[materialId];
    if (material.Transmission <= 0.5)
    {
        return;
    }

    float2 uv = (float2(pixel) + 0.5) / lighting.RenderSize;
    float4 normalRough = lighting.NormalAndRoughness.Load(int3(pixel, 0));
    float3 frontNormal = normalize(normalRough.xyz);
    bool isDynamic = normalRough.w < 0.0;

    float3 hitPos = ReconstructWorldPosition(uv, deviceDepth, lighting.InverseJitteredViewProjection);
    float3 toCamera = lighting.CameraPosition - hitPos;
    float linearDepth = length(toCamera);
    float3 viewDir = toCamera / max(linearDepth, 1e-4);
    float3 rayDir = -viewDir;

    float pixelFootprint = linearDepth * lighting.PixelFootprintScale;
    float directAaVariance = ComputeDirectSpecularAaVariance(pixel, width, height, hitPos, frontNormal, pixelFootprint);

    float ior = max(material.Ior, 1.0);
    float fresnel = DielectricFresnelSchlick(abs(dot(frontNormal, viewDir)), ior);
    float3 reflOrigin = hitPos + frontNormal * max(RayOffset, linearDepth * 0.0005);

    float glassRough = max(material.Roughness, MinimumRoughness);
    float directGlassRough = clamp(sqrt(glassRough * glassRough + directAaVariance), MinimumRoughness, 1.0);
    float3 glassF0 = ComputeDielectricF0(ior);
    float3 keyHighlight = 0.0;
    float3 keyDir = lighting.Environment.KeyLightDirection;
    if (dot(frontNormal, keyDir) > 0.0 && any(lighting.Environment.KeyLightIrradiance > 1e-3) &&
        TraceVisibilityRay(lighting.Scene, reflOrigin, keyDir, RayMaxDistance))
    {
        keyHighlight += EvaluateDielectricSpecular(keyDir, frontNormal, viewDir, directGlassRough, glassF0) *
                        lighting.Environment.KeyLightIrradiance;
    }

    if (lighting.Environment.NightLightIntensity > 0.001)
    {
        uint bestIdx = 0u;
        float bestScore = 0.0;
        float bestAtten = 0.0;
        float3 bestL = 0.0;
        float bestDist = 0.0;
        for (uint i = 0u; i < NightLightCount; i++)
        {
            float3 L;
            float dist;
            float atten = ComputeNightLightAttenuation(i, hitPos, L, dist);
            float score = atten * saturate(dot(frontNormal, L)) * Luminance(NightLightFluxAndRadius[i].xyz);
            if (score > bestScore)
            {
                bestScore = score;
                bestAtten = atten;
                bestIdx = i;
                bestL = L;
                bestDist = dist;
            }
        }

        if (bestScore > 1e-6 &&
            TraceVisibilityRay(lighting.Scene, reflOrigin, bestL, bestDist - NightLightShapeAndTrim[bestIdx].z))
        {
            float4 fluxRadius = NightLightFluxAndRadius[bestIdx];
            float lightSinTheta = saturate(fluxRadius.w / max(bestDist, 1.0));
            float effRough =
                clamp(sqrt(directGlassRough * directGlassRough + 0.5 * lightSinTheta), MinimumRoughness, 1.0);
            keyHighlight += EvaluateDielectricSpecular(bestL, frontNormal, viewDir, effRough, glassF0) *
                            (bestAtten * lighting.Environment.NightLightIntensity * fluxRadius.xyz);
        }
    }

    float3 totalRadiance = keyHighlight;
    bool hitDynamic = false;

    [loop]
    for (uint branch = 0u; branch < 2u; branch++)
    {
        float branchWeight = branch == 0u ? fresnel : (1.0 - fresnel);
        float3 throughput = 1.0;
        float3 additive = 0.0;
        float3 dispersion = 0.0;
        float3 exitOrigin = reflOrigin;
        float3 finalDir = reflect(rayDir, frontNormal);
        bool hasOpaqueHit = false;
        GeometryHit opaqueHit = {};
        float opaqueDist = RayMaxDistance;

        if (branch == 0u)
        {
            uint rInst;
            uint rPrim;
            float2 rBary;
            float rDist;
            if (TraceClosestHit(lighting.Scene, reflOrigin, finalDir, RayMaskAll, rInst, rPrim, rBary, rDist))
            {
                GeometryHit rHit = ReconstructGeometryHit(rInst, rPrim, rBary, lighting.Vertices, lighting.Indices,
                                                          lighting.Instances);
                if (dot(rHit.Velocity, rHit.Velocity) > 1e-7)
                {
                    hitDynamic = true;
                }

                SceneMaterial rMat = lighting.Materials[rHit.MaterialId];
                if (rMat.Transmission > 0.5)
                {
                    float3 rNormal = dot(rHit.Normal, finalDir) > 0.0 ? -rHit.Normal : rHit.Normal;
                    bool secDyn;
                    AdvanceThroughGlass(rHit.Position, rNormal, finalDir, rMat, lighting.Environment, lighting.Scene,
                                        lighting.Vertices, lighting.Indices, lighting.Materials, lighting.Instances,
                                        lighting.IrradianceAtlas, lighting.DistanceAtlas, lighting.ProbeOffsets,
                                        lighting.LinearSampler, lighting.SkyLut, lighting.SkySampler, exitOrigin,
                                        finalDir, throughput, additive, dispersion, secDyn, hasOpaqueHit, opaqueHit,
                                        opaqueDist);
                    hitDynamic = hitDynamic || secDyn;
                }
                else
                {
                    hasOpaqueHit = true;
                    opaqueHit = rHit;
                    opaqueDist = rDist;
                }
            }
        }
        else
        {
            bool refrDyn;
            AdvanceThroughGlass(hitPos, frontNormal, rayDir, material, lighting.Environment, lighting.Scene,
                                lighting.Vertices, lighting.Indices, lighting.Materials, lighting.Instances,
                                lighting.IrradianceAtlas, lighting.DistanceAtlas, lighting.ProbeOffsets,
                                lighting.LinearSampler, lighting.SkyLut, lighting.SkySampler, exitOrigin, finalDir,
                                throughput, additive, dispersion, refrDyn, hasOpaqueHit, opaqueHit, opaqueDist);
            hitDynamic = hitDynamic || refrDyn;
        }

        bool useDispersion = (branch == 1u) && (dot(dispersion, dispersion) > 1e-6);
        uint specCount = useDispersion ? 3u : 1u;
        float3 branchShade = 0.0;

        [loop]
        for (uint specIdx = 0u; specIdx < specCount; specIdx++)
        {
            float3 channelMask =
                useDispersion ? select(uint3(0u, 1u, 2u) == specIdx, float3(1.0), float3(0.0)) : float3(1.0);
            float dispSign = float(int(specIdx) - 1);
            float3 tapDir = (useDispersion && specIdx != 1u) ? normalize(finalDir + dispersion * dispSign) : finalDir;
            bool tapHasHit = hasOpaqueHit;
            GeometryHit tapHit = opaqueHit;
            float tapDist = opaqueDist;

            if (useDispersion && specIdx != 1u)
            {
                uint dInst;
                uint dPrim;
                float2 dBary;
                tapHasHit =
                    TraceClosestHit(lighting.Scene, exitOrigin, tapDir, RayMaskOpaque, dInst, dPrim, dBary, tapDist);
                if (tapHasHit)
                {
                    tapHit = ReconstructGeometryHit(dInst, dPrim, dBary, lighting.Vertices, lighting.Indices,
                                                    lighting.Instances);
                    if (dot(tapHit.Velocity, tapHit.Velocity) > 1e-7)
                    {
                        hitDynamic = true;
                    }
                }
            }

            float3 tapColor;
            if (tapHasHit)
            {
                tapColor =
                    ShadeSecondaryHit(tapHit, tapDir, tapDist, lighting.Environment, lighting.Scene, lighting.Materials,
                                      lighting.IrradianceAtlas, lighting.DistanceAtlas, lighting.ProbeOffsets,
                                      lighting.LinearSampler, lighting.SkyLut, lighting.SkySampler, 0.0);
            }
            else
            {
                tapColor = SampleSkyEnvironment(lighting.SkyLut, lighting.SkySampler, tapDir, 0.0);
            }

            branchShade += tapColor * channelMask;
        }

        totalRadiance += branchWeight * (additive + throughput * branchShade);
    }

    float3 glassColor = ApplyAerialPerspective(totalRadiance, linearDepth, lighting.Environment);
    lighting.Color.Store(pixel, float4(glassColor, 1.0));

    if ((lighting.Flags & FlagHasReactiveMask) != 0u)
    {
        float2 motionVector = lighting.MotionVectors.Load(int3(pixel, 0));
        float pixelSpeed = length(motionVector * lighting.RenderSize);
        float reactivity = EvaluateReactivity(pixel, motionVector, linearDepth, isDynamic);
        float motionReactivity = pixelSpeed > 0.15 ? saturate(pixelSpeed * 0.6) * saturate(0.55 + fresnel * 0.35) : 0.0;
        float glassReactivity = hitDynamic ? 0.85 : motionReactivity;
        lighting.ReactiveMask.Store(pixel, saturate(max(reactivity, glassReactivity)));
    }
}

[shader("compute")]
[numthreads(8, 8, 1)]
void SkyCS(uint3 dispatchThreadId: SV_DispatchThreadID)
{
    uint2 pixel = dispatchThreadId.xy;
    uint width = uint(lighting.RenderSize.x);
    uint height = uint(lighting.RenderSize.y);
    if (pixel.x >= width || pixel.y >= height)
    {
        return;
    }

    float deviceDepth = lighting.Depth.Load(int3(pixel, 0));
    if (deviceDepth < 0.999999)
    {
        return;
    }

    float3 rayDir = EvaluatePixelRayDirection(float2(pixel), lighting.CameraRayTopLeft, lighting.CameraRayStepX,
                                              lighting.CameraRayStepY);
    float3 skyColor = min(EvaluateSky(rayDir, lighting.Environment, lighting.CameraForward, false), float3(56.0));
    lighting.Color.Store(pixel, float4(skyColor, 1.0));

    if ((lighting.Flags & FlagHasReactiveMask) != 0u)
    {
        lighting.ReactiveMask.Store(pixel, 0.0);
    }
}
