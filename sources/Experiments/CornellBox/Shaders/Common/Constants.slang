#pragma once

static const float PI = 3.14159265359;
static const float TwoPI = 6.28318530718;
static const float InvPI = 0.31830988618;
static const float RayOffset = 0.05;
static const float RayMinDistance = 0.01;
static const float RayMaxDistance = 4000.0;
static const float SceneRoofTopY = 616.0;
static const float SkyLinearDepth = 65504.0;
static const float SkyLinearDepthThreshold = 60000.0;
static const float MinimumRoughness = 0.035;
static const float MaxReflectionRoughness = 0.38;
static const float MirrorRoughnessThreshold = 0.065;

static const uint InvalidIndex = 0xFFFFFFFFu;
static const uint RayMaskOpaque = 0x01u;
static const uint RayMaskAll = 0xFFu;
static const uint SanctuaryPlasterMaterialId = 1u;
static const uint CrimsonWallMaterialId = 2u;
static const uint JadeWallMaterialId = 3u;
static const uint DarkBronzeMaterialId = 4u;
static const uint BrushedGoldMaterialId = 6u;
static const uint PolishedCopperMaterialId = 8u;
static const uint CobaltMetalMaterialId = 9u;
static const uint CeilingLightMaterialId = 14u;
static const uint TravertineStoneMaterialId = 18u;
static const uint WaterMaterialId = 19u;
static const uint CrystalUplightMaterialId = 20u;
static const uint WarmAccentStripMaterialId = 21u;
static const uint CofferLightMaterialId = 23u;
static const uint MaxMaterialId = 23u;

static const float3 GlassSphereCenter = float3(-168.0, 183.6, 195.0);
static const float GlassSphereRadius = 31.0;
static const float3 EmeraldUrnCapsuleA = float3(-548.0, 125.2, 425.0);
static const float3 EmeraldUrnCapsuleB = float3(-548.0, 207.6, 425.0);
static const float EmeraldUrnCapsuleRadius = 38.0;
static const float AstrolabeCrystalRadius = 20.5;
static const float3 EastPrismCapsuleA = float3(548.0, 54.8, -364.0);
static const float3 EastPrismCapsuleB = float3(548.0, 124.0, -364.0);
static const float3 WestPrismCapsuleA = float3(-548.0, 54.8, -364.0);
static const float3 WestPrismCapsuleB = float3(-548.0, 124.0, -364.0);
static const float ForecourtPrismRadius = 21.0;

static const uint PatternSolid = 0u;
static const uint PatternChecker = 1u;
static const uint PatternGrid = 2u;
static const uint PatternStripes = 3u;
static const uint PatternMarble = 4u;
static const uint PatternFluted = 5u;

static const float3 CeilingLightCenter = float3(0.0, 554.8, 275.0);
static const float CeilingLightShadowY = 553.5;
static const float2 CeilingLightHalfSize = float2(93.0, 83.0);
static const float CeilingLightArea = 30876.0;
static const float SkylightMullionWidth = 2.30;
static const float WarmAccentStripWidth = 0.90;

static const uint EnvFlagIsPaused = 1u << 0;
static const uint EnvFlagIsLunarDisk = 1u << 1;

static const uint NightLightCount = 15u;

static const float4 NightLightPosAndRange[NightLightCount] = {
    float4(548.0, 78.0, -364.0, 940.0),     float4(-548.0, 78.0, -364.0, 940.0),
    float4(965.0, 114.0, -116.0, 1020.0),   float4(-965.0, 114.0, -116.0, 1020.0),
    float4(-548.0, 152.0, 425.0, 880.0),    float4(548.0, 92.0, 185.0, 860.0),
    float4(505.0, 563.0, 74.0, 1080.0),     float4(505.0, 563.0, 284.0, 1080.0),
    float4(505.0, 563.0, 494.0, 1080.0),    float4(-505.0, 563.0, 74.0, 1080.0),
    float4(-505.0, 563.0, 284.0, 1080.0),   float4(-505.0, 563.0, 494.0, 1080.0),
    float4(-272.5, 556.5, -1152.0, 1080.0), float4(0.0, 556.5, -1152.0, 1080.0),
    float4(272.5, 556.5, -1152.0, 1080.0)
};

static const float4 NightLightFluxAndRadius[NightLightCount] = {
    float4(float3(0.32, 1.00, 0.66) * 68000.0, 11.5),  float4(float3(1.00, 0.77, 0.44) * 68000.0, 11.5),
    float4(float3(1.00, 0.76, 0.44) * 74000.0, 6.5),   float4(float3(0.32, 1.00, 0.66) * 74000.0, 6.5),
    float4(float3(0.34, 0.98, 0.64) * 64000.0, 10.0),  float4(float3(1.00, 0.66, 0.42) * 58000.0, 5.5),
    float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0), float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0),
    float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0), float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0),
    float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0), float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0),
    float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0), float4(float3(1.00, 0.74, 0.42) * 265000.0, 16.0),
    float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0)
};

static const float4 NightLightShapeAndTrim[NightLightCount] = {
    float4(0.0, 5200.0, 2.2, 36.0),  float4(0.0, 5200.0, 2.2, 36.0),  float4(0.0, 5200.0, 2.2, 36.0),
    float4(0.0, 5200.0, 2.2, 36.0),  float4(0.0, 5200.0, 2.2, 36.0),  float4(0.0, 5200.0, 2.0, 36.0),
    float4(1.0, 20000.0, 1.8, 36.0), float4(1.0, 20000.0, 1.8, 36.0), float4(1.0, 20000.0, 1.8, 36.0),
    float4(1.0, 20000.0, 1.8, 36.0), float4(1.0, 20000.0, 1.8, 36.0), float4(1.0, 20000.0, 1.8, 36.0),
    float4(1.0, 20000.0, 1.8, 36.0), float4(1.0, 20000.0, 1.8, 36.0), float4(1.0, 20000.0, 1.8, 36.0)
};

static const uint DDGICascade0Probes = 1920u;
static const uint DDGITotalProbes = 2784u;
static const uint DDGIAtlasColumns = 64u;
static const float2 DDGIIrradianceAtlasSize = float2(512.0, 352.0);
static const float2 DDGIDistanceAtlasSize = float2(1024.0, 704.0);
static const float DDGICascade0MaxDistance = 155.0;
static const float DDGICascade1MaxDistance = 320.0;
static const float3 DDGICascade0Origin = float3(-735.0, 16.0, -212.0);
static const float3 DDGICascade0Spacing = float3(98.0, 60.0, 74.0);
static const int3 DDGICascade0Counts = int3(16, 10, 12);
static const float3 DDGICascade1Origin = float3(-1210.0, 18.0, -1245.0);
static const float3 DDGICascade1Spacing = float3(220.0, 120.0, 212.0);
static const int3 DDGICascade1Counts = int3(12, 6, 12);

static const float WaterSurfaceY = -22.5;
static const float BasinFloorY = -52.0;
static const float3 WaterAbsorption = float3(0.022, 0.0056, 0.0030);
static const float OuterPoolPierRadius = 30.78;
static const float OuterPoolFootRadius = 36.0;
static const float OuterPoolFootTopY = -46.0;

struct SceneEnvironment
{
    private float4 KeyLightDirectionAndCosRadius;

    private float4 KeyLightIrradianceAndSoftCos;

    private float4 SkyZenithAndCloudCoverage;

    private float4 SkyHorizonAndStarIntensity;

    private float4 CeilingRadianceAndNightIntensity;

    private float4 TimingAndFlags;

    property float3 KeyLightDirection
    {
        get {
            return KeyLightDirectionAndCosRadius.xyz;
        }
    }

    property float KeyLightCosRadius
    {
        get {
            return KeyLightDirectionAndCosRadius.w;
        }
    }

    property float3 KeyLightIrradiance
    {
        get {
            return KeyLightIrradianceAndSoftCos.xyz;
        }
    }

    property float SoftKeyCosRadius
    {
        get {
            return KeyLightIrradianceAndSoftCos.w;
        }
    }

    property float3 SkyZenithColor
    {
        get {
            return SkyZenithAndCloudCoverage.xyz;
        }
    }

    property float CloudCoverage
    {
        get {
            return SkyZenithAndCloudCoverage.w;
        }
    }

    property float3 SkyHorizonColor
    {
        get {
            return SkyHorizonAndStarIntensity.xyz;
        }
    }

    property float StarIntensity
    {
        get {
            return SkyHorizonAndStarIntensity.w;
        }
    }

    property float3 CeilingLightRadiance
    {
        get {
            return CeilingRadianceAndNightIntensity.xyz;
        }
    }

    property float NightLightIntensity
    {
        get {
            return CeilingRadianceAndNightIntensity.w;
        }
    }

    property float ElapsedSeconds
    {
        get {
            return TimingAndFlags.x;
        }
    }

    property float SunAtmosphereFactor
    {
        get {
            return TimingAndFlags.y;
        }
    }

    property bool IsPaused
    {
        get {
            return (asuint(TimingAndFlags.w) & EnvFlagIsPaused) != 0u;
        }
    }

    property bool IsLunarDisk
    {
        get {
            return (asuint(TimingAndFlags.w) & EnvFlagIsLunarDisk) != 0u;
        }
    }
};

struct SceneVertex
{
    float3 Position;

    float Padding;

    float3 Normal;

    uint MaterialId;
};

struct SceneMaterial
{
    float3 Albedo;

    float Roughness;

    float Metallic;

    float Emission;

    float Transmission;

    float Ior;

    float Clearcoat;

    float ClearcoatRoughness;

    uint PatternType;

    float PatternScale;
};

struct SceneInstance
{
    float4x4 ObjectToWorld;

    float4x4 PreviousObjectToWorld;

    uint FirstIndex;

    uint IsDynamic;

    uint MaterialOverride;

    uint Padding;
};

struct GeometryHit
{
    float3 Position;

    uint MaterialId;

    float3 ObjectPosition;

    float3 Velocity;

    float3 Normal;

    float3 LocalNormal;

    float3 GeometricNormal;
};
