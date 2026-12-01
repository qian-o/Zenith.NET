#include "Shading.slang"

static const uint FlagReset = 1u << 0;
static const uint FlagHasReactiveMask = 1u << 1;

struct LightingConstants
{
    float4x4 InverseJitteredViewProjection;

    private float4 CameraPositionAndFlags;

    private float4 RenderConfig;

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

    DescriptorHandle<Texture2D<float4>> ShadowAO;

    DescriptorHandle<Texture2D<float4>> IrradianceAtlas;

    DescriptorHandle<Texture2D<float2>> DistanceAtlas;

    DescriptorHandle<SamplerState> LinearSampler;

    DescriptorHandle<Texture2D<float>> PreviousLinearDepth;

    DescriptorHandle<WTexture2D<float4>> Color;

    DescriptorHandle<WTexture2D<float>> ReactiveMask;

    DescriptorHandle<Texture2D<float4>> ProbeOffsets;

    DescriptorHandle<Texture2D<float2>> ShadowHistoryLength;

    DescriptorHandle<Texture2D<float4>> Reflection;

    DescriptorHandle<Texture2D<float2>> ReflectionMetadata;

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
};

ConstantBuffer<LightingConstants> lighting;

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

float ComputeRefractiveSunTransmittance(float3 lightDir, float3 worldPos, float elapsedSeconds)
{
    float eastY = 114.0 + 3.0 * sin(elapsedSeconds * 1.04 + 0.65);
    float westY = 114.0 + 3.0 * sin(elapsedSeconds * 1.04 + 2.25);
    float3 eastCrystalA = float3(965.0, eastY - 1.0, -116.0);
    float3 eastCrystalB = float3(965.0, eastY + 1.0, -116.0);
    float3 westCrystalA = float3(-965.0, westY - 1.0, -116.0);
    float3 westCrystalB = float3(-965.0, westY + 1.0, -116.0);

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
        float eastY = 114.0 + 3.0 * sin(env.ElapsedSeconds * 1.04 + 0.65);
        float westY = 114.0 + 3.0 * sin(env.ElapsedSeconds * 1.04 + 2.25);
        float3 eastCrystalA = float3(965.0, eastY - 1.0, -116.0);
        float3 eastCrystalB = float3(965.0, eastY + 1.0, -116.0);
        float3 westCrystalA = float3(-965.0, westY - 1.0, -116.0);
        float3 westCrystalB = float3(-965.0, westY + 1.0, -116.0);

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

    float3 lanternFloor =
        EvaluateNightLightsSecondary(env, float3(cavityPos.x, WaterSurfaceY + 0.2, cavityPos.z), cavityNormal,
                                     float3(1.0)) *
        (lerp(0.45, 1.0, nightVis) * 0.65);

    float3 basinRadiance = EvaluatePoolBasinShading(env, cavityPos, cavityNormal, minXZ, maxXZ, tCavity, floorSunVis,
                                                    ao, ddgiIrradiance, lanternFloor, hitPier, true);
    float waveTilt = dot(normal, env.KeyLightDirection) - env.KeyLightDirection.y;
    float slopeShade = 1.0 + clamp(waveTilt * 1.35, -0.10, 0.12) * saturate(sunVis * 0.75 + 0.25);
    float3 capReflDir = reflect(-viewDir, normal);
    float3 capSkySheen = EvaluateSkyAmbient(capReflDir, env) * (0.026 * saturate(0.30 + 6.5 * length(normal.xz)));

    return basinRadiance * slopeShade + capSkySheen;
}

float3 ShadeOpaqueSurface(uint materialId, float3 position, float3 shadingNormal, float3 viewDir,
                          float pixelFootprint, float3 albedo, float roughness, SceneMaterial material, float3 F0,
                          float3 envBaseSpec, float envCoatSpecScalar, float sunVis, float areaVis, float waterSunVis,
                          float ao, float nightVis, out float3 outDdgiIrradiance)
{
    float metallic = saturate(material.Metallic);
    float clearcoat = saturate(material.Clearcoat);
    float clearcoatRoughness = max(material.ClearcoatRoughness, MinimumRoughness);
    bool isPrimaryWater = materialId == WaterMaterialId;
    float3 surfaceAlbedo = isPrimaryWater ? 0.0 : albedo;

    float3 sunDirect = 0.0;
    float sunNdotL = dot(shadingNormal, lighting.Environment.KeyLightDirection);
    if (sunVis > 0.0 && sunNdotL > 0.0)
    {
        float sunSpecScale = ComputeRefractiveSunTransmittance(lighting.Environment.KeyLightDirection, position,
                                                               lighting.Environment.ElapsedSeconds);
        float microShadow = ComputeMicroShadow(ao, sunNdotL);
        sunDirect = EvaluateDirectSunPBR(lighting.Environment, surfaceAlbedo, F0, roughness, metallic, clearcoat,
                                         clearcoatRoughness, shadingNormal, viewDir, sunSpecScale) *
                    (sunVis * microShadow);
    }

    float NdotV = saturate(dot(shadingNormal, viewDir));
    float3 F = FresnelSchlick(NdotV, F0);
    float3 kd = saturate(1.0 - envBaseSpec) * (1.0 - metallic) * (1.0 - envCoatSpecScalar);
    bool hasDiffuse = any(kd * surfaceAlbedo > 1e-4);

    float3 ceilingDiffuse = (hasDiffuse && areaVis > 0.0)
                                ? kd * surfaceAlbedo *
                                      EvaluateClippedQuadIrradiance(lighting.Environment, position, shadingNormal) *
                                      areaVis
                                : 0.0;

    float3 nightDirect = EvaluateNightLightsPBR(lighting.Environment, position, shadingNormal, viewDir, surfaceAlbedo,
                                                F0, roughness, metallic, clearcoat, clearcoatRoughness, nightVis, ao);

    outDdgiIrradiance = SampleDDGIIrradiance(position, shadingNormal, viewDir, lighting.Environment,
                                             lighting.IrradianceAtlas, lighting.DistanceAtlas, lighting.ProbeOffsets,
                                             lighting.LinearSampler);
    float3 multiBounceAo = lerp(float3(1.0), EvaluateMultiBounceAO(ao, surfaceAlbedo), 0.92);
    float3 indirectDiffuse = hasDiffuse ? kd * surfaceAlbedo * outDdgiIrradiance * multiBounceAo : 0.0;
    float3 emission =
        EvaluateMaterialEmission(materialId, material, lighting.Environment, position, pixelFootprint, viewDir);
    float3 caustics = EvaluateGlassCaustics(lighting.Environment, position, shadingNormal, sunVis, areaVis, nightVis,
                                            kd * surfaceAlbedo);
    float3 subsurface = isPrimaryWater ? (1.0 - F) * EvaluateWaterSubsurface(lighting.Environment, position,
                                                                             shadingNormal, viewDir, sunVis,
                                                                             waterSunVis, ao, nightVis,
                                                                             outDdgiIrradiance)
                                       : 0.0;

    return max(sunDirect + ceilingDiffuse + indirectDiffuse + caustics, 0.0) + nightDirect + subsurface + emission;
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
        reactivity = saturate(0.62 * saturate(pixelSpeed * 0.5) + 0.12);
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

float3 ShadeGlassPixel(float3 hitPos, float3 frontNormal, float3 viewDir, SceneMaterial material, float pixelSpeed,
                       out float reflectionReactivity)
{
    float3 rayDir = -viewDir;
    float ior = max(material.Ior, 1.0);
    float cosTheta = abs(dot(frontNormal, viewDir));
    float fresnel = DielectricFresnelSchlick(cosTheta, ior);
    bool hitDynamic = false;
    bool hitCeilingLight = false;
    bool hitNightEmitter = false;

    float3 reflectedRadiance = 0.0;
    float3 reflDir = reflect(rayDir, frontNormal);
    float3 reflOrigin = hitPos + frontNormal * max(RayOffset, length(hitPos - lighting.CameraPosition) * 0.0005);

    uint rInst;
    uint rPrim;
    float2 rBary;
    float rDist;
    if (TraceClosestHit(lighting.Scene, reflOrigin, reflDir, RayMaskOpaque, rInst, rPrim, rBary, rDist))
    {
        GeometryHit rHit =
            ReconstructGeometryHit(rInst, rPrim, rBary, lighting.Vertices, lighting.Indices, lighting.Instances);
        hitCeilingLight = rHit.MaterialId == CeilingLightMaterialId;
        hitNightEmitter =
            rHit.MaterialId == CrystalUplightMaterialId || rHit.MaterialId == CofferLightMaterialId;
        reflectedRadiance = ShadeSecondaryHit(rHit, reflDir, rDist, true, lighting.Environment, lighting.Scene,
                                              lighting.Materials, lighting.IrradianceAtlas, lighting.DistanceAtlas,
                                              lighting.ProbeOffsets, lighting.LinearSampler);
        if (dot(rHit.Velocity, rHit.Velocity) > 1e-7)
        {
            hitDynamic = true;
        }
    }
    else
    {
        reflectedRadiance = EvaluateSky(reflDir, lighting.Environment, 1.0, lighting.Environment.IsLunarDisk);
    }

    float glassRough = max(material.Roughness, MinimumRoughness);
    float glassMirrorWeight = saturate(1.0 - smoothstep(0.06, 0.42, glassRough));
    float glassAreaScale = 1.0 - glassMirrorWeight;
    float3 glassF0 = ComputeDielectricF0(ior);
    float3 keyHighlight = 0.0;
    float3 keyDir = lighting.Environment.KeyLightDirection;
    if (dot(frontNormal, keyDir) > 0.0 && TraceVisibilityRay(lighting.Scene, reflOrigin, keyDir, RayMaxDistance))
    {
        keyHighlight += EvaluateDielectricSpecular(keyDir, frontNormal, viewDir, glassRough, glassF0) *
                        lighting.Environment.KeyLightIrradiance;
    }

    if (!hitCeilingLight && glassAreaScale > 1e-4 && IsCeilingLightPotentiallyVisible(hitPos))
    {
        bool belowCoffer = hitPos.y < 552.0;
        float3 ceilTarget = float3(CeilingLightCenter.x, belowCoffer ? CeilingLightShadowY : CeilingLightCenter.y,
                                   CeilingLightCenter.z);
        float3 toCeiling = ceilTarget - hitPos;
        float ceilingDist = length(toCeiling);
        float3 dirToCeiling = toCeiling / max(ceilingDist, 1e-4);
        if (dot(frontNormal, dirToCeiling) > 0.0 &&
            TraceVisibilityRay(lighting.Scene, reflOrigin, dirToCeiling, ceilingDist - (belowCoffer ? 1.5 : 0.15)))
        {
            keyHighlight +=
                EvaluateAreaLightSpecular(lighting.Environment, hitPos, frontNormal, viewDir, glassRough, glassF0) *
                glassAreaScale;
        }
    }

    if (!hitNightEmitter && lighting.Environment.NightLightIntensity > 0.001)
    {
        for (uint i = 0u; i < NightLightCount; i++)
        {
            float3 L;
            float dist;
            float atten = ComputeNightLightAttenuation(i, hitPos, L, dist);
            if (atten <= 0.0)
            {
                continue;
            }

            float ndl = saturate(dot(frontNormal, L));
            if (atten * ndl > 5e-8 &&
                TraceVisibilityRay(lighting.Scene, reflOrigin, L, dist - NightLightShapeAndTrim[i].z))
            {
                float4 fluxRadius = NightLightFluxAndRadius[i];
                float lightSinTheta = saturate(fluxRadius.w / max(dist, 1.0));
                float effRough = clamp(sqrt(glassRough * glassRough + 0.5 * lightSinTheta), MinimumRoughness, 1.0);
                keyHighlight += EvaluateDielectricSpecular(L, frontNormal, viewDir, effRough, glassF0) *
                                (atten * lighting.Environment.NightLightIntensity * fluxRadius.xyz);
            }
        }
    }

    bool refrDynamic;
    float3 refractedRadiance = TraceGlassRefraction(
        hitPos, frontNormal, rayDir, material, lighting.Environment, lighting.Scene, lighting.Vertices,
        lighting.Indices, lighting.Materials, lighting.Instances, lighting.IrradianceAtlas, lighting.DistanceAtlas,
        lighting.ProbeOffsets, lighting.LinearSampler, refrDynamic);
    hitDynamic = hitDynamic || refrDynamic;

    if (hitDynamic)
    {
        reflectionReactivity = 0.85;
    }
    else if (pixelSpeed > 0.15)
    {
        reflectionReactivity = saturate(pixelSpeed * 0.6) * saturate(0.55 + fresnel * 0.35);
    }
    else
    {
        reflectionReactivity = 0.0;
    }

    return reflectedRadiance * fresnel + refractedRadiance * (1.0 - fresnel) + keyHighlight;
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

    float2 uv = (float2(pixel) + 0.5) / lighting.RenderSize;
    float deviceDepth = lighting.Depth.Load(int3(pixel, 0));

    if (deviceDepth >= 0.999999)
    {
        float3 cameraForward =
            GetCameraRayDirection(float2(0.5, 0.5), lighting.InverseJitteredViewProjection, lighting.CameraPosition);
        float3 rayDir = GetCameraRayDirection(uv, lighting.InverseJitteredViewProjection, lighting.CameraPosition);
        float3 skyColor = min(EvaluateSky(rayDir, lighting.Environment, 1.0, true, cameraForward), float3(56.0));
        lighting.Color.Store(pixel, float4(skyColor, 1.0));

        if ((lighting.Flags & FlagHasReactiveMask) != 0u)
        {
            lighting.ReactiveMask.Store(pixel, 0.0);
        }

        return;
    }

    float4 albedoMat = lighting.AlbedoAndMaterial.Load(int3(pixel, 0));
    float3 albedo = albedoMat.rgb * albedoMat.rgb;
    uint materialId = DecodeMaterialId(albedoMat.a);
    SceneMaterial material = lighting.Materials[materialId];

    float4 normalRough = lighting.NormalAndRoughness.Load(int3(pixel, 0));
    float3 normal = normalize(normalRough.xyz);
    bool isDynamic = normalRough.w < 0.0;
    float effectiveRoughness = max(abs(normalRough.w), MinimumRoughness);

    float3 worldPos = ReconstructWorldPosition(uv, deviceDepth, lighting.InverseJitteredViewProjection);
    float3 toCamera = lighting.CameraPosition - worldPos;
    float linearDepth = length(toCamera);
    float3 viewDir = toCamera / max(linearDepth, 1e-4);

    bool computeReactive = (lighting.Flags & FlagHasReactiveMask) != 0u;
    float2 motionVector =
        (computeReactive || material.Transmission > 0.5) ? lighting.MotionVectors.Load(int3(pixel, 0)) : 0.0;
    float pixelSpeed = length(motionVector * lighting.RenderSize);
    float reactivity = computeReactive ? EvaluateReactivity(pixel, motionVector, linearDepth, isDynamic) : 0.0;
    if (computeReactive && (lighting.Flags & FlagReset) == 0u && !lighting.Environment.IsPaused && pixelSpeed < 0.25 &&
        material.Transmission <= 0.5)
    {
        float lightHist = lighting.ShadowHistoryLength.Load(int3(pixel, 0)).y;
        reactivity = max(reactivity, (1.0 - saturate((lightHist - 1.0) / 3.5)) * 0.42);
    }

    if (material.Transmission > 0.5)
    {
        float glassReactivity;
        float3 glassColor = ShadeGlassPixel(worldPos, normal, viewDir, material, pixelSpeed, glassReactivity);
        glassColor = ApplyAerialPerspective(glassColor, linearDepth, lighting.Environment);
        lighting.Color.Store(pixel, float4(glassColor, 1.0));

        if (computeReactive)
        {
            lighting.ReactiveMask.Store(pixel, saturate(max(reactivity, glassReactivity)));
        }

        return;
    }

    float4 shadowAO = lighting.ShadowAO.Load(int3(pixel, 0));
    bool isWater = materialId == WaterMaterialId;
    float sunVis = shadowAO.r;
    float areaVis = isWater ? 0.0 : shadowAO.g;
    float waterSunVis = isWater ? shadowAO.g : 0.0;
    float ao = shadowAO.b;
    float nightVis = shadowAO.a;

    float metallic = saturate(material.Metallic);
    float clearcoat = saturate(material.Clearcoat);
    float baseRoughness = effectiveRoughness;
    float clearcoatRoughness;
    bool usesClearcoatLobe;
    float traceRoughness =
        ComputeDominantReflectionRoughness(material, effectiveRoughness, clearcoatRoughness, usesClearcoatLobe);

    float pixelFootprint = linearDepth * lighting.PixelFootprintScale;
    float NdotV = saturate(dot(normal, viewDir));
    float3 F0 = lerp(ComputeDielectricF0(material.Ior), albedo, metallic);
    float3 envBaseSpec = EvaluateEnvBrdf(F0, baseRoughness, metallic, NdotV);
    float3 envCoatSpec =
        clearcoat > 0.0 ? EvaluateEnvBrdf(float3(0.04), clearcoatRoughness, 0.0, NdotV) * clearcoat : 0.0;
    float3 totalSpecAlbedo = envBaseSpec * (1.0 - envCoatSpec.r) + envCoatSpec;

    float3 ddgiIrradiance;
    float3 directAndDiffuse = ShadeOpaqueSurface(materialId, worldPos, normal, viewDir, pixelFootprint, albedo,
                                                 baseRoughness, material, F0, envBaseSpec, envCoatSpec.r, sunVis,
                                                 areaVis, waterSunVis, ao, nightVis, ddgiIrradiance);

    float4 reflSample = lighting.Reflection.Load(int3(pixel, 0));
    float2 reflMeta = lighting.ReflectionMetadata.Load(int3(pixel, 0));
    float rayWeight = 1.0 - smoothstep(0.42, MaxReflectionRoughness, traceRoughness);
    float baseRayCoverage = usesClearcoatLobe ? (1.0 - smoothstep(0.18, 0.42, baseRoughness)) * rayWeight : rayWeight;
    float coatRayCoverage = clearcoat > 0.0 ? rayWeight : 0.0;

    float3 roughSpecIrr = ddgiIrradiance;
    if (baseRayCoverage < 0.999 && baseRoughness < 0.85)
    {
        float3 reflDir = reflect(-viewDir, normal);
        float3 roughSpecDir = normalize(lerp(reflDir, normal, baseRoughness * baseRoughness));
        roughSpecIrr = SampleDDGIIrradiance(worldPos, roughSpecDir, viewDir, lighting.Environment,
                                            lighting.IrradianceAtlas, lighting.DistanceAtlas, lighting.ProbeOffsets,
                                            lighting.LinearSampler);
    }

    float3 baseEnv = lerp(roughSpecIrr, reflSample.rgb, baseRayCoverage);
    float3 coatEnv = lerp(ddgiIrradiance, reflSample.rgb, coatRayCoverage);

    float baseAreaScale = areaVis * (1.0 - baseRayCoverage);
    float coatAreaScale = areaVis * (1.0 - coatRayCoverage);
    float3 analyticAreaSpec = 0.0;
    if (max(baseAreaScale, coatAreaScale) > 1e-4)
    {
        float3 baseAreaSpec =
            EvaluateAreaLightSpecular(lighting.Environment, worldPos, normal, viewDir, baseRoughness, F0) *
            ((1.0 - envCoatSpec.r) * baseAreaScale);
        float3 coatAreaSpec = clearcoat > 0.0 ? EvaluateAreaLightSpecular(lighting.Environment, worldPos, normal,
                                                                          viewDir, clearcoatRoughness, float3(0.04)) *
                                                    (clearcoat * coatAreaScale)
                                              : 0.0;
        analyticAreaSpec = baseAreaSpec + coatAreaSpec;
    }

    float specOcc = isWater ? lerp(1.0, ao, 0.25) : ComputeSpecularOcclusion(NdotV, ao, traceRoughness);
    float3 specularRadiance =
        (baseEnv * (envBaseSpec * (1.0 - envCoatSpec.r)) + coatEnv * envCoatSpec) * specOcc + analyticAreaSpec;

    float3 totalColor = ApplyAerialPerspective(directAndDiffuse + specularRadiance, linearDepth, lighting.Environment);
    lighting.Color.Store(pixel, float4(totalColor, 1.0));

    if (computeReactive)
    {
        float specStrength = saturate(max(totalSpecAlbedo.r, max(totalSpecAlbedo.g, totalSpecAlbedo.b)) * 3.5);
        reactivity = max(reactivity, reflMeta.g * rayWeight * specStrength);

        if (isWater && !lighting.Environment.IsPaused)
        {
            reactivity = max(reactivity, 0.72);
        }

        lighting.ReactiveMask.Store(pixel, saturate(reactivity));
    }
}
