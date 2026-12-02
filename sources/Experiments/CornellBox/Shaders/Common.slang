static const float PI = 3.14159265359;
static const float TwoPI = 6.28318530718;
static const float InvPI = 0.31830988618;
static const float RayOffset = 0.05;
static const float RayMinDistance = 0.01;
static const float RayMaxDistance = 50000.0;
static const float SkyLinearDepth = 65504.0;
static const float SkyLinearDepthThreshold = 60000.0;
static const float MinimumRoughness = 0.035;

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
    float4(548.0, 78.0, -364.0, 940.0),
    float4(-548.0, 78.0, -364.0, 940.0),
    float4(965.0, 114.0, -116.0, 1020.0),
    float4(-965.0, 114.0, -116.0, 1020.0),
    float4(-548.0, 152.0, 425.0, 880.0),
    float4(548.0, 92.0, 185.0, 860.0),
    float4(505.0, 563.0, 74.0, 1080.0),
    float4(505.0, 563.0, 284.0, 1080.0),
    float4(505.0, 563.0, 494.0, 1080.0),
    float4(-505.0, 563.0, 74.0, 1080.0),
    float4(-505.0, 563.0, 284.0, 1080.0),
    float4(-505.0, 563.0, 494.0, 1080.0),
    float4(-272.5, 556.5, -1152.0, 1080.0),
    float4(0.0, 556.5, -1152.0, 1080.0),
    float4(272.5, 556.5, -1152.0, 1080.0)
};
static const float4 NightLightFluxAndRadius[NightLightCount] = {
    float4(float3(0.32, 1.00, 0.66) * 68000.0, 11.5),
    float4(float3(1.00, 0.77, 0.44) * 68000.0, 11.5),
    float4(float3(1.00, 0.76, 0.44) * 74000.0, 6.5),
    float4(float3(0.32, 1.00, 0.66) * 74000.0, 6.5),
    float4(float3(0.34, 0.98, 0.64) * 64000.0, 10.0),
    float4(float3(1.00, 0.66, 0.42) * 58000.0, 5.5),
    float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0),
    float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0),
    float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0),
    float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0),
    float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0),
    float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0),
    float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0),
    float4(float3(1.00, 0.74, 0.42) * 265000.0, 16.0),
    float4(float3(1.00, 0.74, 0.42) * 240000.0, 16.0)
};
static const float4 NightLightShapeAndTrim[NightLightCount] = {
    float4(0.0, 5200.0, 2.2, 36.0),
    float4(0.0, 5200.0, 2.2, 36.0),
    float4(0.0, 5200.0, 2.2, 36.0),
    float4(0.0, 5200.0, 2.2, 36.0),
    float4(0.0, 5200.0, 2.2, 36.0),
    float4(0.0, 5200.0, 2.0, 36.0),
    float4(1.0, 20000.0, 1.8, 36.0),
    float4(1.0, 20000.0, 1.8, 36.0),
    float4(1.0, 20000.0, 1.8, 36.0),
    float4(1.0, 20000.0, 1.8, 36.0),
    float4(1.0, 20000.0, 1.8, 36.0),
    float4(1.0, 20000.0, 1.8, 36.0),
    float4(1.0, 20000.0, 1.8, 36.0),
    float4(1.0, 20000.0, 1.8, 36.0),
    float4(1.0, 20000.0, 1.8, 36.0)
};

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

uint PCGHash(uint input)
{
    uint state = input * 747796405u + 2891336453u;
    uint word = ((state >> ((state >> 28u) + 4u)) ^ state) * 277803737u;

    return (word >> 22u) ^ word;
}

float Luminance(float3 color)
{
    return dot(color, float3(0.2126, 0.7152, 0.0722));
}

float2 OctEncode(float3 n)
{
    n /= max(abs(n.x) + abs(n.y) + abs(n.z), 1e-6);
    if (n.z < 0.0)
    {
        n.xy = (1.0 - abs(n.yx)) * select(n.xy >= 0.0, float2(1.0, 1.0), float2(-1.0, -1.0));
    }

    return n.xy;
}

float3 OctDecode(float2 e)
{
    float3 n = float3(e.xy, 1.0 - abs(e.x) - abs(e.y));
    if (n.z < 0.0)
    {
        n.xy = (1.0 - abs(n.yx)) * select(n.xy >= 0.0, float2(1.0, 1.0), float2(-1.0, -1.0));
    }

    return normalize(n);
}

int2 OctBorderToInterior(int2 localTexel, int interiorSize)
{
    int2 inner = localTexel - 1;
    bool flipX = inner.x < 0 || inner.x >= interiorSize;
    bool flipY = inner.y < 0 || inner.y >= interiorSize;

    if (flipX && flipY)
    {
        return int2(inner.x < 0 ? interiorSize - 1 : 0, inner.y < 0 ? interiorSize - 1 : 0);
    }

    if (flipX)
    {
        return int2(inner.x < 0 ? 0 : interiorSize - 1, interiorSize - 1 - inner.y);
    }

    if (flipY)
    {
        return int2(interiorSize - 1 - inner.x, inner.y < 0 ? 0 : interiorSize - 1);
    }

    return inner;
}

float2 ComputeMotionVector(float4 currentClip, float4 previousClip)
{
    float currentInvW = 1.0 / max(abs(currentClip.w), 1e-5);
    float previousInvW = 1.0 / max(abs(previousClip.w), 1e-5);
    float2 currentNdc = currentClip.xy * currentInvW;
    float2 previousNdc = previousClip.xy * previousInvW;

    return (previousNdc - currentNdc) * float2(0.5, -0.5);
}

float3 ReconstructWorldPosition(float2 uv, float deviceDepth, float4x4 inverseViewProjection)
{
    float2 ndc = float2(uv.x * 2.0 - 1.0, 1.0 - uv.y * 2.0);
    float4 worldPos = mul(float4(ndc, deviceDepth, 1.0), inverseViewProjection);

    return worldPos.xyz / worldPos.w;
}

float3 GetCameraRayDirection(float2 uv, float4x4 inverseViewProjection, float3 cameraPosition)
{
    return normalize(ReconstructWorldPosition(uv, 0.999, inverseViewProjection) - cameraPosition);
}

float ComputeTangentPlaneDepthDiff(float2 sampleUv, float sampleDepth, float centerDepth, float3 centerNormal,
                                   float centerNdotR, float4x4 inverseViewProjection, float3 cameraPosition)
{
    float3 sampleRayDir = GetCameraRayDirection(sampleUv, inverseViewProjection, cameraPosition);
    float planeDiff = abs(sampleDepth * dot(centerNormal, sampleRayDir) - centerDepth * centerNdotR);

    return max(planeDiff, abs(sampleDepth - centerDepth) * 0.12);
}

float ComputeTemporalDepthThreshold(float3 worldPos, float3 previousCameraPosition, float3 normal, float3 viewDir,
                                    bool movingDynamic, out float expectedPrevDepth)
{
    float slopeFactor = clamp(1.0 / max(abs(dot(normal, viewDir)), 0.16), 1.0, 5.0);
    expectedPrevDepth = length(worldPos - previousCameraPosition);

    return max(movingDynamic ? 6.5 : 2.5, expectedPrevDepth * 0.015 * slopeFactor);
}

float EncodeMaterialId(uint materialId)
{
    return float(materialId) * (1.0 / 255.0);
}

uint DecodeMaterialId(float encodedMaterial)
{
    return min(uint(round(encodedMaterial * 255.0)), MaxMaterialId);
}

float3 OffsetRayOrigin(float3 position, float3 geometricNormal, float3 direction)
{
    float signValue = dot(geometricNormal, direction) >= 0.0 ? 1.0 : -1.0;

    return position + geometricNormal * (RayOffset * signValue);
}

void BuildOrthonormalBasis(float3 n, out float3 tangent, out float3 bitangent)
{
    float3 helper = abs(n.x) > 0.99 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
    tangent = normalize(cross(helper, n));
    bitangent = cross(n, tangent);
}

void SampleNoiseCellCorners2D(int2 cell, out float v00, out float v10, out float v01, out float v11)
{
    uint h00 = PCGHash(uint(cell.x) * 374761393u + uint(cell.y) * 668265263u);
    uint h10 = PCGHash(uint(cell.x + 1) * 374761393u + uint(cell.y) * 668265263u);
    uint h01 = PCGHash(uint(cell.x) * 374761393u + uint(cell.y + 1) * 668265263u);
    uint h11 = PCGHash(uint(cell.x + 1) * 374761393u + uint(cell.y + 1) * 668265263u);

    v00 = float(h00 & 0xFFFFu) * (1.0 / 65535.0);
    v10 = float(h10 & 0xFFFFu) * (1.0 / 65535.0);
    v01 = float(h01 & 0xFFFFu) * (1.0 / 65535.0);
    v11 = float(h11 & 0xFFFFu) * (1.0 / 65535.0);
}

float ValueNoise2D(float2 p)
{
    int2 cell = int2(floor(p));
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);

    float v00;
    float v10;
    float v01;
    float v11;
    SampleNoiseCellCorners2D(cell, v00, v10, v01, v11);

    return lerp(lerp(v00, v10, u.x), lerp(v01, v11, u.x), u.y);
}

uint HilbertIndex64(uint2 pos)
{
    uint index = 0u;
    [unroll]
    for (uint curLevel = 32u; curLevel > 0u; curLevel >>= 1u)
    {
        uint regionX = (pos.x & curLevel) != 0u ? 1u : 0u;
        uint regionY = (pos.y & curLevel) != 0u ? 1u : 0u;
        index += curLevel * curLevel * ((3u * regionX) ^ regionY);
        if (regionY == 0u)
        {
            if (regionX == 1u)
            {
                pos.x = 63u - pos.x;
                pos.y = 63u - pos.y;
            }

            uint temp = pos.x;
            pos.x = pos.y;
            pos.y = temp;
        }
    }

    return index;
}

float3 SampleSpatiotemporalBlueNoise(uint2 pixel, uint frameIndex)
{
    uint hilbert = HilbertIndex64(pixel & 63u);
    uint tileHash = PCGHash((pixel.x >> 6u) * 1597334677u ^ (pixel.y >> 6u) * 3812015801u);
    float3 tileOffset = float3(float(tileHash & 0x3FFu), float((tileHash >> 10u) & 0x3FFu),
                               float((tileHash >> 20u) & 0x3FFu)) *
                        (1.0 / 1024.0);
    float h = float(hilbert);
    float frame = float(frameIndex & 1023u);

    return frac(tileOffset + float3(0.8191725134, 0.6710436067, 0.5497004779) * h +
                float3(0.7548776662, 0.5698402910, 0.6180339887) * frame);
}

float2 ComputeAtrousRotation(uint2 pixel, uint frameSeed, float rotFade)
{
    if (rotFade <= 0.001)
    {
        return float2(1.0, 0.0);
    }

    float rotNoise = SampleSpatiotemporalBlueNoise(pixel, frameSeed).x;
    float rotAngle = (rotNoise - 0.5) * (PI * 0.5) * rotFade;

    return float2(cos(rotAngle), sin(rotAngle));
}

int2 RotateAtrousOffset(int2 tap, int step, float rotFade, float2 rotCosSin)
{
    if (rotFade <= 0.001)
    {
        return tap * step;
    }

    float2 baseOffset = float2(tap) * float(step);

    return int2(round(float2(baseOffset.x * rotCosSin.x - baseOffset.y * rotCosSin.y,
                             baseOffset.x * rotCosSin.y + baseOffset.y * rotCosSin.x)));
}

float2 TriplanarCoords(float3 position, float3 normal, float scale)
{
    float3 axis = abs(normal);
    float2 uv;
    if (axis.y >= max(axis.x, axis.z))
    {
        uv = position.xz;
    }
    else if (axis.x >= axis.z)
    {
        uv = position.zy;
    }
    else
    {
        uv = position.xy;
    }

    return uv / max(scale, 0.001);
}

float FbmNoise2D(float2 p)
{
    float sum = 0.0;
    float amp = 0.5;
    float2 q = p;
    for (int i = 0; i < 3; i++)
    {
        sum += ValueNoise2D(q) * amp;
        q = float2(q.x * 1.6 - q.y * 1.2, q.x * 1.2 + q.y * 1.6);
        amp *= 0.5;
    }

    return sum;
}

float ValueNoise3D(float3 p)
{
    float3 fl = floor(p);
    int3 cell = int3(fl);
    float3 f = p - fl;
    float3 u = f * f * (3.0 - 2.0 * f);

    uint bx0 = uint(cell.x) * 374761393u;
    uint bx1 = uint(cell.x + 1) * 374761393u;
    uint by0 = uint(cell.y) * 668265263u;
    uint by1 = uint(cell.y + 1) * 668265263u;
    uint bz0 = uint(cell.z) * 1442695041u;
    uint bz1 = uint(cell.z + 1) * 1442695041u;

    float v000 = float(PCGHash(bx0 + by0 + bz0) & 0xFFFFu) * (1.0 / 65535.0);
    float v100 = float(PCGHash(bx1 + by0 + bz0) & 0xFFFFu) * (1.0 / 65535.0);
    float v010 = float(PCGHash(bx0 + by1 + bz0) & 0xFFFFu) * (1.0 / 65535.0);
    float v110 = float(PCGHash(bx1 + by1 + bz0) & 0xFFFFu) * (1.0 / 65535.0);
    float v001 = float(PCGHash(bx0 + by0 + bz1) & 0xFFFFu) * (1.0 / 65535.0);
    float v101 = float(PCGHash(bx1 + by0 + bz1) & 0xFFFFu) * (1.0 / 65535.0);
    float v011 = float(PCGHash(bx0 + by1 + bz1) & 0xFFFFu) * (1.0 / 65535.0);
    float v111 = float(PCGHash(bx1 + by1 + bz1) & 0xFFFFu) * (1.0 / 65535.0);

    float z0 = lerp(lerp(v000, v100, u.x), lerp(v010, v110, u.x), u.y);
    float z1 = lerp(lerp(v001, v101, u.x), lerp(v011, v111, u.x), u.y);

    return lerp(z0, z1, u.z);
}

float FbmNoise3D(float3 p)
{
    static const float3x3 OctaveTransform =
        float3x3(1.3533, -1.3533, 0.6767, 0.6767, 1.3533, 1.3533, 1.3533, 0.6767, -1.3533);

    float sum = 0.0;
    float amp = 0.5;
    float3 q = p;
    for (int i = 0; i < 3; i++)
    {
        sum += ValueNoise3D(q) * amp;
        q = mul(OctaveTransform, q);
        amp *= 0.5;
    }

    return sum;
}

float EvaluateHenyeyGreenstein(float chordSq, float g)
{
    float oneMinusGSq = (1.0 - g) * (1.0 - g);
    float ratio = oneMinusGSq / max(oneMinusGSq + g * chordSq, 1e-6);

    return ratio * sqrt(ratio);
}

float3 EvaluateSkyAmbient(float3 direction, SceneEnvironment env)
{
    float3 keyDir = env.KeyLightDirection;
    float up = saturate(direction.y);
    float3 gradient = lerp(env.SkyHorizonColor, env.SkyZenithColor, pow(up, 0.60));

    float keyAlign = saturate(dot(direction, keyDir));
    float2 dirXZ = normalize(direction.xz + float2(1e-5, 0.0));
    float2 keyXZ = normalize(keyDir.xz + float2(1e-5, 0.0));
    float antiSun = saturate(-dot(dirXZ, keyXZ));

    if (env.SunAtmosphereFactor > 0.02 && env.SunAtmosphereFactor < 0.85)
    {
        float duskWeight = sin(saturate((env.SunAtmosphereFactor - 0.02) / 0.83) * PI);
        float venusBand = exp(-pow((direction.y - 0.11) / 0.14, 2.0)) * (0.45 + 0.55 * antiSun);
        gradient += float3(0.24, 0.10, 0.28) * (venusBand * duskWeight * 0.45);
        gradient +=
            env.KeyLightIrradiance * (pow(saturate(dot(dirXZ, keyXZ)), 2.5) * exp(-abs(direction.y) * 5.5) * 0.11);
    }

    float3 rawDelta = direction - keyDir;
    float chordSq = dot(rawDelta, rawDelta);
    if (env.IsLunarDisk)
    {
        float lunarInner = EvaluateHenyeyGreenstein(chordSq, 0.90) * 0.72;
        float lunarOuter = EvaluateHenyeyGreenstein(chordSq, 0.72) * 0.20 + pow(keyAlign, 5.0) * 0.05;
        gradient += float3(0.46, 0.64, 0.98) * ((lunarInner + lunarOuter) * 0.34);
    }
    else
    {
        float mieNarrow = EvaluateHenyeyGreenstein(chordSq, 0.86) * 0.64;
        float mieBroad = EvaluateHenyeyGreenstein(chordSq, 0.58) * 0.16 + pow(keyAlign, 3.0) * 0.08;
        gradient += env.KeyLightIrradiance * ((mieNarrow + mieBroad) * 0.115);
    }

    if (direction.y < 0.0)
    {
        gradient *= lerp(1.0, 0.25, saturate(-direction.y * 3.2));
    }

    return gradient;
}

float3 ShadeMarbleVeins(float wave, float contrast, float3 baseAlbedo)
{
    float broadMist = pow(saturate(1.0 - wave), 3.5) * contrast;
    float primaryVein = pow(saturate(1.0 - wave), 13.0) * contrast;
    float goldThread = pow(saturate(1.0 - abs(wave - 0.14) * 8.5), 9.0) * contrast;

    if (dot(baseAlbedo, float3(0.3333)) > 0.45)
    {
        float3 color = lerp(baseAlbedo, baseAlbedo * float3(0.84, 0.82, 0.79), broadMist * 0.34);
        color = lerp(color, float3(0.34, 0.32, 0.30), primaryVein * 0.50);

        return lerp(color, float3(0.76, 0.56, 0.24), goldThread * 0.42);
    }

    float3 color = lerp(baseAlbedo, float3(0.76, 0.75, 0.72), primaryVein * 0.52);

    return lerp(color, float3(0.80, 0.62, 0.28), goldThread * 0.38);
}

float3 EvaluateMarbleColor(float2 uv, float contrast, float3 baseAlbedo)
{
    float warp = FbmNoise2D(uv * 1.35);
    float fine = FbmNoise2D(uv * 4.2 + warp * 1.45);
    float wave = abs(sin((uv.x * 1.15 + uv.y * 0.68 + warp * 1.55 + fine * 0.55) * PI));

    return ShadeMarbleVeins(wave, contrast, baseAlbedo);
}

float BoxFilterLinePulse(float2 uv, float2 filterWidth, float halfWidth)
{
    float2 w = clamp(filterWidth, 1e-4, 2.0);
    float2 dist = 0.5 - abs(frac(uv) - 0.5);
    float2 overlap = max(0.0, min(dist + 0.5 * w, halfWidth) - max(dist - 0.5 * w, -halfWidth)) / w;
    float2 avgWidth = float2(2.0 * halfWidth);
    float2 blended = lerp(overlap, avgWidth, smoothstep(0.35, 0.85, w));

    return blended.x + blended.y - blended.x * blended.y;
}

void EvaluateProceduralPattern(SceneMaterial material, float3 objectPos, float3 objectNormal, float2 filterWidth,
                               inout float3 albedo, inout float roughness)
{
    if (material.PatternType == PatternSolid)
    {
        return;
    }

    float2 uv = TriplanarCoords(objectPos, objectNormal, material.PatternScale);
    float fwMax = max(filterWidth.x, filterWidth.y);
    float fwMean = sqrt(max(filterWidth.x, 1e-4) * max(filterWidth.y, 1e-4));

    if (material.PatternType == PatternChecker)
    {
        int2 cell = int2(floor(uv));
        uint h = PCGHash(uint(cell.x) * 73856093u ^ uint(cell.y) * 19349663u);
        float2 tileShift =
            float2(float(h & 0xFFu) * (1.0 / 255.0), float((h >> 8u) & 0xFFu) * (1.0 / 255.0)) * 5.3 +
            float2(1.3, 2.7);
        float veinContrast = fwMax > 0.0 ? saturate(1.0 - max(fwMean * 3.2, fwMax * 1.25)) : 1.0;
        float3 lightTile = EvaluateMarbleColor(uv * 0.42 + tileShift, veinContrast * 0.45, material.Albedo);
        float3 darkTile = EvaluateMarbleColor(uv * 0.48 + tileShift + float2(2.8, -4.6), veinContrast * 0.42,
                                              float3(0.065, 0.070, 0.080));
        float3 brassSeam = float3(0.66, 0.50, 0.22);

        if (fwMax > 0.0)
        {
            float2 w = clamp(filterWidth, 1e-4, 2.0);
            float2 checkerSlope =
                2.0 * (abs(frac((uv - 0.5 * w) * 0.5) - 0.5) - abs(frac((uv + 0.5 * w) * 0.5) - 0.5)) / w;
            checkerSlope *= 1.0 - smoothstep(0.8, 1.6, w);
            float alt = saturate(0.5 - 0.5 * checkerSlope.x * checkerSlope.y);
            float seam = BoxFilterLinePulse(uv, w, 0.016);

            float3 tileColor = lerp(lightTile, darkTile, alt);
            float tileRough = lerp(roughness, clamp(roughness * 0.72, MinimumRoughness, 1.0), alt);
            albedo = lerp(tileColor, brassSeam, seam);
            roughness = lerp(tileRough, 0.20, seam);
        }
        else
        {
            float2 localTile = abs(frac(uv) - 0.5);
            bool isSeam = max(localTile.x, localTile.y) > 0.484;
            bool alt = ((cell.x + cell.y) & 1) != 0;
            if (isSeam)
            {
                albedo = brassSeam;
                roughness = 0.20;
            }
            else if (alt)
            {
                albedo = darkTile;
                roughness = clamp(roughness * 0.72, MinimumRoughness, 1.0);
            }
            else
            {
                albedo = lightTile;
            }
        }
    }
    else if (material.PatternType == PatternGrid)
    {
        int2 cell = int2(floor(uv));
        uint tileHash = PCGHash(uint(cell.x) * 73856093u ^ uint(cell.y) * 19349663u);
        float hashNorm = float(tileHash & 0xFFu) * (1.0 / 255.0);
        float tileTone = lerp(0.86, 1.08, hashNorm);
        float subtleGrain = lerp(0.95, 1.05, ValueNoise2D(uv * 4.5));
        float tileRoughness = lerp(0.14, 0.30, float((tileHash >> 8u) & 0xFFu) * (1.0 / 255.0));
        float2 tile = abs(frac(uv) - 0.5);

        if (fwMax > 0.0)
        {
            float detailFade = saturate(1.0 - max(fwMean * 2.0, fwMax * 1.15));
            float tone = lerp(0.97, tileTone * subtleGrain, detailFade);
            float inset = max(smoothstep(0.39, 0.41, tile.x), smoothstep(0.39, 0.41, tile.y)) *
                          (1.0 - smoothstep(0.445, 0.465, max(tile.x, tile.y))) * detailFade;
            float grout = BoxFilterLinePulse(uv, filterWidth, 0.026);
            float baseTileRough = lerp(roughness, tileRoughness, detailFade);
            float3 framedTile =
                lerp(material.Albedo * tone, material.Albedo * (tone * float3(1.045, 1.030, 0.995)), inset);
            albedo = lerp(framedTile, material.Albedo * 0.28, grout);
            roughness = lerp(clamp(baseTileRough - 0.025 * inset, MinimumRoughness, 1.0),
                             clamp(baseTileRough + 0.24, MinimumRoughness, 1.0), grout);
        }
        else
        {
            bool isGrout = max(tile.x, tile.y) > 0.474;
            if (isGrout)
            {
                albedo = material.Albedo * 0.28;
                roughness = clamp(tileRoughness + 0.24, MinimumRoughness, 1.0);
            }
            else
            {
                albedo = material.Albedo * (tileTone * subtleGrain);
                roughness = tileRoughness;
            }
        }
    }
    else if (material.PatternType == PatternStripes)
    {
        float fiber = FbmNoise2D(float2(uv.x * 6.0, uv.y * 0.55));
        float rings = 0.5 + 0.5 * sin((uv.x * 3.5 + fiber * 2.8) * PI);
        if (fwMax > 0.0)
        {
            rings = lerp(0.5, rings, saturate(1.0 - filterWidth.x * 1.8));
        }

        albedo = material.Albedo * lerp(0.76, 1.12, rings);
        roughness = clamp(roughness + (1.0 - rings) * 0.06, MinimumRoughness, 1.0);
    }
    else if (material.PatternType == PatternMarble)
    {
        float contrast = fwMax > 0.0 ? saturate(1.0 - fwMean * 1.6) : 1.0;
        float3 p = objectPos / max(material.PatternScale, 0.001);
        float warp = FbmNoise3D(p * 1.15);
        float fine = ValueNoise3D(p * 3.8 + warp * 1.45);
        float wave = abs(sin((p.x * 0.96 + p.y * 0.62 + p.z * 0.81 + warp * 1.65 + fine * 0.36) * PI));
        albedo = ShadeMarbleVeins(wave, contrast, material.Albedo);
        float3 veinDelta = abs(albedo - material.Albedo);
        float veinAmt = saturate(dot(veinDelta, float3(0.3333)) * 2.2);
        roughness = clamp(roughness + veinAmt * 0.038 * contrast, MinimumRoughness, 1.0);
    }
    else if (material.PatternType == PatternFluted)
    {
        float rXZ = length(objectPos.xz);
        float yFade = smoothstep(68.0, 84.0, objectPos.y) * (1.0 - smoothstep(512.0, 526.0, objectPos.y));
        if (yFade > 0.001 && rXZ > 5.0)
        {
            float detailFade = fwMax > 0.0 ? saturate(1.0 - fwMax * 0.35) : 1.0;
            float phi = atan2(objectPos.z, objectPos.x);
            float fluteCount = max(material.PatternScale, 12.0);
            float ridge = cos(phi * fluteCount);
            float groove = saturate(0.5 - 0.5 * ridge);
            float2 radialDir = objectPos.xz / max(rXZ, 1e-4);
            float grain = lerp(
                0.96, 1.04,
                ValueNoise2D(float2(radialDir.x * 11.0 - radialDir.y * 7.0, objectPos.y * 0.055 + radialDir.y * 5.0)));
            albedo = material.Albedo * lerp(1.02, 0.91, groove * yFade * detailFade) * lerp(1.0, grain, detailFade);
            roughness = clamp(roughness + groove * 0.05 * yFade * detailFade, MinimumRoughness, 1.0);
        }
    }
}

void EvaluateSolidMaterialDetail(uint materialId, float3 objectPos, float3 objectNormal, float detailFade,
                                 inout float3 albedo, inout float roughness)
{
    if (detailFade <= 0.005)
    {
        return;
    }

    if (materialId == TravertineStoneMaterialId)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, 42.0);
        float strata = 0.5 + 0.5 * sin(objectPos.y * 0.22 + ValueNoise2D(uv * 1.4) * 2.4);
        float grain = ValueNoise2D(uv * 3.8);
        float mottle = FbmNoise2D(uv * 0.85) / 0.875;
        float tone = lerp(0.95, 1.05, strata * 0.42 + grain * 0.30 + mottle * 0.28);
        albedo = lerp(albedo, albedo * tone, detailFade);
        roughness = clamp(roughness + (0.5 - strata * 0.65 - grain * 0.35) * 0.06 * detailFade, 0.30, 0.56);
    }
    else if (materialId == SanctuaryPlasterMaterialId || materialId == CrimsonWallMaterialId ||
             materialId == JadeWallMaterialId)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, 64.0);
        float trowel = FbmNoise2D(uv * 0.95) / 0.875;
        float finePlaster = ValueNoise2D(uv * 3.6);
        float sheen = trowel * 0.65 + finePlaster * 0.35;
        albedo *= lerp(1.0, lerp(0.974, 1.026, sheen), detailFade);
        roughness = clamp(roughness + (0.5 - sheen) * 0.052 * detailFade, 0.24, 0.60);
    }
    else if (materialId == DarkBronzeMaterialId)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, 28.0);
        float patina = lerp(ValueNoise2D(uv * 2.2), FbmNoise2D(uv * 1.1) / 0.875, 0.5);
        albedo *= lerp(1.0, lerp(0.968, 1.032, patina), detailFade);
        roughness = clamp(roughness + (0.5 - patina) * 0.040 * detailFade, MinimumRoughness, 0.45);
    }
    else if (materialId == BrushedGoldMaterialId || materialId == PolishedCopperMaterialId ||
             materialId == CobaltMetalMaterialId)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, 18.0);
        float brush = ValueNoise2D(float2(uv.x * 16.0, uv.y * 1.8));
        albedo *= lerp(1.0, lerp(0.982, 1.018, brush), detailFade);
        roughness = clamp(roughness + (0.5 - brush) * 0.028 * detailFade, MinimumRoughness, 0.40);
    }
}

float3 QuinticNoiseValAndGrad2D(float2 p)
{
    int2 cell = int2(floor(p));
    float2 f = frac(p);
    float2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
    float2 du = 30.0 * f * f * (f * (f - 2.0) + 1.0);

    float v00;
    float v10;
    float v01;
    float v11;
    SampleNoiseCellCorners2D(cell, v00, v10, v01, v11);

    float k1 = v10 - v00;
    float k2 = v01 - v00;
    float k3 = v00 - v10 - v01 + v11;
    float val = v00 + k1 * u.x + k2 * u.y + k3 * u.x * u.y;

    return float3(val, (k1 + k3 * u.y) * du.x, (k2 + k3 * u.x) * du.y);
}

float2 SampleRotatedNoiseGrad2D(float2 xz, float2 rot, float scale, float2 offset)
{
    float2 p = float2(xz.x * rot.x - xz.y * rot.y, xz.x * rot.y + xz.y * rot.x) * scale + offset;
    float2 g = QuinticNoiseValAndGrad2D(p).yz;

    return float2(g.x * rot.x + g.y * rot.y, -g.x * rot.y + g.y * rot.x);
}

bool IsInOuterPoolColumn(float x)
{
    float ax = abs(x);

    return ax > 475.0 && ax < 780.0;
}

float2 GetOuterPoolPierCenter(float x)
{
    return float2(x >= 0.0 ? 548.0 : -548.0, -690.0);
}

static const float WaterSurfaceY = -22.5;
static const float BasinFloorY = -52.0;
static const float3 WaterAbsorption = float3(0.022, 0.0056, 0.0030);
static const float OuterPoolPierRadius = 30.78;
static const float OuterPoolFootRadius = 36.0;
static const float OuterPoolFootTopY = -46.0;

void GetPoolBasinBounds(float2 xz, out float2 minXZ, out float2 maxXZ)
{
    if (abs(xz.x) < 200.0)
    {
        minXZ = float2(-138.0, -612.0);
        maxXZ = float2(138.0, -336.0);
    }
    else if (abs(xz.x) > 780.0)
    {
        float cx = xz.x >= 0.0 ? 965.0 : -965.0;
        if (xz.y < -116.0)
        {
            minXZ = float2(cx - 44.0, -830.0);
            maxXZ = float2(cx + 44.0, -270.0);
        }
        else
        {
            minXZ = float2(cx - 44.0, 38.0);
            maxXZ = float2(cx + 44.0, 698.0);
        }
    }
    else if (abs(xz.x) > 475.0)
    {
        float cx = xz.x >= 0.0 ? 548.0 : -548.0;
        minXZ = float2(cx - 56.0, -842.0);
        maxXZ = float2(cx + 56.0, -538.0);
    }
    else
    {
        float cx = xz.x >= 0.0 ? 406.0 : -406.0;
        minXZ = float2(cx - 46.0, -182.0);
        maxXZ = float2(cx + 46.0, 582.0);
    }
}

float ComputePoolShoreCalm(float2 xz)
{
    float2 minXZ;
    float2 maxXZ;
    GetPoolBasinBounds(xz, minXZ, maxXZ);
    float wallDist = min(min(xz.x - minXZ.x, maxXZ.x - xz.x), min(xz.y - minXZ.y, maxXZ.y - xz.y));
    if (IsInOuterPoolColumn(xz.x) && xz.y < -530.0 && xz.y > -850.0)
    {
        wallDist = min(wallDist, length(xz - GetOuterPoolPierCenter(xz.x)) - OuterPoolPierRadius);
    }

    return smoothstep(0.0, 14.0, max(wallDist, 0.0));
}

void SampleWaterWaveField(float2 xz, float elapsedSeconds, float pixelFootprint, bool computeHessian, out float2 grad,
                          out float3 hessian)
{
    static const float2 WaveDirs[6] = {
        float2(0.9820, 0.1889),
        float2(-0.1881, 0.9821),
        float2(0.7584, 0.6518),
        float2(-0.6588, 0.7523),
        float2(0.3248, 0.9458),
        float2(-0.9456, 0.3253)
    };

    static const float WaveK[6] = { 0.058, 0.076, 0.098, 0.127, 0.164, 0.210 };
    static const float WaveAmp[6] = { 0.48, 0.37, 0.27, 0.195, 0.135, 0.092 };
    static const float WaveSpeed[6] = { 1.50, -1.78, 2.10, -2.46, 2.86, -3.32 };
    static const float SolarBlur[6] = { 1.00, 0.92, 0.80, 0.65, 0.48, 0.30 };

    float wScale = 0.0095;
    float wAmp = 24.0;
    float2 wFlow = float2(elapsedSeconds * 0.045, -elapsedSeconds * 0.036);
    float3 wX = QuinticNoiseValAndGrad2D(xz * wScale + wFlow);
    float3 wZ = QuinticNoiseValAndGrad2D(xz * wScale + float2(19.3, -11.7) - wFlow.yx);
    float2 p = xz + (float2(wX.x, wZ.x) - 0.5) * wAmp;

    float wGain = wScale * wAmp;
    float jxx = 1.0 + wX.y * wGain;
    float jxz = wX.z * wGain;
    float jzx = wZ.y * wGain;
    float jzz = 1.0 + wZ.z * wGain;

    grad = 0.0;
    hessian = 0.0;
    float prevSin = 0.0;
    float prevCos = 0.0;
    float2 prevGradPhi = 0.0;

    [unroll]
    for (int i = 0; i < 6; i++)
    {
        float2 dir = WaveDirs[i];
        float2 dp = float2(jxx * dir.x + jzx * dir.y, jxz * dir.x + jzz * dir.y);
        float2 gPhi = WaveK[i] * dp + (0.42 * prevCos) * prevGradPhi;
        float phase = dot(p, dir) * WaveK[i] + elapsedSeconds * WaveSpeed[i] + 0.42 * prevSin + float(i) * 1.7;
        float s = sin(phase);
        float c = cos(phase);
        float fade = saturate(1.0 - pixelFootprint * WaveK[i] * 0.22);
        if (fade > 0.01)
        {
            float dw = c + 0.52 * s * c;
            grad += (WaveAmp[i] * fade * dw) * gPhi;
            if (computeHessian)
            {
                float ddw = -s + 0.52 * (c * c - s * s);
                float cAmp = WaveAmp[i] * SolarBlur[i] * fade * ddw;
                hessian += float3(gPhi.x * gPhi.x, gPhi.y * gPhi.y, gPhi.x * gPhi.y) * cAmp;
            }
        }

        prevSin = s;
        prevCos = c;
        prevGradPhi = gPhi;
    }

    float openWaveCalm = lerp(0.28, 1.0, ComputePoolShoreCalm(xz));
    grad *= openWaveCalm;
    hessian *= openWaveCalm;

    if (IsInOuterPoolColumn(xz.x) && xz.y < -530.0 && xz.y > -850.0)
    {
        float2 pedestalCenter = GetOuterPoolPierCenter(xz.x);
        float2 delta = xz - pedestalCenter;
        float dist = length(delta);
        if (dist > OuterPoolPierRadius && dist < 170.0)
        {
            float2 rDir = delta / dist;
            float ringFade = exp(-(dist - OuterPoolPierRadius) * 0.022) * saturate(1.0 - pixelFootprint * 0.06);
            float ringPhase = dist * 0.28 - elapsedSeconds * 3.4;
            grad += rDir * (cos(ringPhase) * 0.022 * ringFade);
            if (computeHessian)
            {
                float cRing = -sin(ringPhase) * (0.0052 * ringFade);
                hessian += float3(rDir.x * rDir.x, rDir.y * rDir.y, rDir.x * rDir.y) * cRing;
            }
        }
    }
    else if (abs(xz.x) > 780.0)
    {
        float weirX = xz.x >= 0.0 ? 965.0 : -965.0;
        float weirZ = xz.y < -116.0 ? (abs(xz.y + 830.0) < abs(xz.y + 270.0) ? -830.0 : -270.0)
                                    : (abs(xz.y - 38.0) < abs(xz.y - 698.0) ? 38.0 : 698.0);
        float2 delta = xz - float2(weirX, weirZ);
        float dist = length(delta);
        if (dist > 4.0 && dist < 115.0)
        {
            float2 rDir = delta / dist;
            float ringFade = exp(-(dist - 4.0) * 0.030) * saturate(1.0 - pixelFootprint * 0.07);
            float ringPhase = dist * 0.32 - elapsedSeconds * 3.8;
            grad += rDir * (cos(ringPhase) * 0.016 * ringFade);
            if (computeHessian)
            {
                float cRing = -sin(ringPhase) * (0.0044 * ringFade);
                hessian += float3(rDir.x * rDir.x, rDir.y * rDir.y, rDir.x * rDir.y) * cRing;
            }
        }
    }
}

float3 EvaluateWaterNormal(float3 worldPos, float3 worldNormal, float elapsedSeconds, float pixelFootprint)
{
    float2 xz = worldPos.xz;
    float2 grad;
    float3 unusedHessian;
    SampleWaterWaveField(xz, elapsedSeconds, pixelFootprint, false, grad, unusedHessian);

    float capCalm = lerp(0.55, 1.0, ComputePoolShoreCalm(xz));
    float capFadeA = saturate(1.0 - pixelFootprint * 0.062) * capCalm;
    if (capFadeA > 0.01)
    {
        grad += SampleRotatedNoiseGrad2D(xz, float2(0.8339, 0.5519), 0.062,
                                         float2(elapsedSeconds * 0.38, -elapsedSeconds * 0.29)) *
                (0.0110 * capFadeA);
    }

    float capFadeB = saturate(1.0 - pixelFootprint * 0.118) * capCalm;
    if (capFadeB > 0.01)
    {
        grad += SampleRotatedNoiseGrad2D(xz, float2(0.1994, 0.9799), 0.118,
                                         float2(-elapsedSeconds * 0.52, elapsedSeconds * 0.44) + float2(13.7, -9.3)) *
                (0.0075 * capFadeB);
    }

    return normalize(worldNormal - float3(grad.x, 0.0, grad.y));
}

float3 ApplyTangentNormalOffset(float3 worldNormal, float2 tangentOffset)
{
    float3 tangent;
    float3 bitangent;
    BuildOrthonormalBasis(worldNormal, tangent, bitangent);

    return normalize(worldNormal - (tangent * tangentOffset.x + bitangent * tangentOffset.y));
}

float3 EvaluateProceduralNormal(uint materialId, SceneMaterial material, float3 worldPos, float3 objectPos,
                                float3 worldNormal, float3 objectNormal, float elapsedSeconds, float detailFade,
                                float pixelFootprint = 0.0)
{
    if (materialId == WaterMaterialId)
    {
        return EvaluateWaterNormal(worldPos, worldNormal, elapsedSeconds, pixelFootprint);
    }

    if (detailFade <= 0.005)
    {
        return worldNormal;
    }

    if (material.PatternType == PatternFluted)
    {
        float rXZ = length(objectPos.xz);
        float yFade = smoothstep(68.0, 84.0, objectPos.y) * (1.0 - smoothstep(512.0, 526.0, objectPos.y));
        if (yFade > 0.001 && rXZ > 5.0 && abs(worldNormal.y) < 0.7)
        {
            float phi = atan2(objectPos.z, objectPos.x);
            float fluteCount = max(material.PatternScale, 12.0);
            float slope = sin(phi * fluteCount) * (0.28 * yFade * detailFade);
            float3 tangent = normalize(cross(float3(0.0, 1.0, 0.0), worldNormal));

            return normalize(worldNormal + tangent * slope);
        }

        return worldNormal;
    }

    if (material.PatternType == PatternGrid)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, material.PatternScale);
        float2 f = frac(uv) - 0.5;
        float2 d = abs(f);
        float2 plateau = 1.0 - smoothstep(0.456, 0.486, d);
        float bevelBandX = smoothstep(0.456, 0.472, d.x) * (1.0 - smoothstep(0.472, 0.488, d.x)) * plateau.y;
        float bevelBandY = smoothstep(0.456, 0.472, d.y) * (1.0 - smoothstep(0.472, 0.488, d.y)) * plateau.x;
        float2 grainGrad = QuinticNoiseValAndGrad2D(uv * 5.5).yz;
        float2 bump = float2(sign(f.x) * bevelBandX * 0.14 + grainGrad.x * 0.0065,
                             sign(f.y) * bevelBandY * 0.14 + grainGrad.y * 0.0065) *
                      detailFade;

        if (abs(worldNormal.y) >= 0.75)
        {
            return normalize(worldNormal - float3(bump.x, 0.0, bump.y));
        }

        return ApplyTangentNormalOffset(worldNormal, bump * 0.5);
    }

    if (materialId == TravertineStoneMaterialId)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, 42.0);
        float2 gCoarse = QuinticNoiseValAndGrad2D(uv * 1.35).yz;
        float2 gFine = QuinticNoiseValAndGrad2D(uv * 4.1).yz;

        return ApplyTangentNormalOffset(worldNormal, (gCoarse * 0.0055 + gFine * 0.0025) * detailFade);
    }

    if (material.PatternType == PatternChecker)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, material.PatternScale);
        float2 f = frac(uv) - 0.5;
        float2 d = abs(f);
        float bevelX = smoothstep(0.470, 0.481, d.x) * (1.0 - smoothstep(0.481, 0.492, d.x));
        float bevelY = smoothstep(0.470, 0.481, d.y) * (1.0 - smoothstep(0.481, 0.492, d.y));
        float2 bump = float2(sign(f.x) * bevelX, sign(f.y) * bevelY) * (0.065 * detailFade);
        if (abs(worldNormal.y) >= 0.75)
        {
            return normalize(worldNormal - float3(bump.x, 0.0, bump.y));
        }

        return ApplyTangentNormalOffset(worldNormal, bump);
    }

    if (material.PatternType == PatternStripes)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, material.PatternScale);
        float3 g = QuinticNoiseValAndGrad2D(float2(uv.x * 5.5, uv.y * 0.65));

        return ApplyTangentNormalOffset(worldNormal, float2(g.y * 0.042, g.z * 0.014) * detailFade);
    }

    if (material.PatternType == PatternMarble)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, material.PatternScale);
        float3 g = QuinticNoiseValAndGrad2D(uv * 2.2);

        return ApplyTangentNormalOffset(worldNormal, g.yz * (0.020 * detailFade));
    }

    if (materialId == SanctuaryPlasterMaterialId || materialId == CrimsonWallMaterialId ||
        materialId == JadeWallMaterialId)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, 56.0);
        float3 g = QuinticNoiseValAndGrad2D(uv * 1.6);

        return ApplyTangentNormalOffset(worldNormal, g.yz * (0.024 * detailFade));
    }

    if (materialId == DarkBronzeMaterialId || materialId == BrushedGoldMaterialId ||
        materialId == PolishedCopperMaterialId || materialId == CobaltMetalMaterialId)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, 20.0);
        float3 g = QuinticNoiseValAndGrad2D(float2(uv.x * 12.0, uv.y * 1.6));

        return ApplyTangentNormalOffset(worldNormal, float2(g.y * 0.016, g.z * 0.005) * detailFade);
    }

    return worldNormal;
}

bool IsEmeraldCrystalZone(float3 worldPos)
{
    return (worldPos.x > 350.0 && worldPos.z < -200.0) ||
           (worldPos.x < -750.0 && abs(worldPos.z + 116.0) < 120.0) ||
           (worldPos.x < -350.0 && worldPos.z > 300.0);
}

float3 EvaluateMaterialEmission(uint materialId, SceneMaterial material, SceneEnvironment env, float3 worldPos,
                                float pixelFootprint = 0.0, float3 viewDir = float3(0.0, 1.0, 0.0))
{
    if (materialId == CeilingLightMaterialId)
    {
        float ceilingFootprint = pixelFootprint / max(abs(viewDir.y), 0.04);
        float mullionResolve = saturate(SkylightMullionWidth / max(ceilingFootprint, SkylightMullionWidth));
        float2 paneUv = float2((worldPos.x + 93.0) * (3.0 / 186.0), (worldPos.z - 192.0) * (3.0 / 166.0));
        float2 paneEdge = abs(frac(paneUv) - 0.5) * 2.0;
        float paneCushion = 1.0 - 0.22 * smoothstep(0.55, 0.98, max(paneEdge.x, paneEdge.y));
        float outerEdge = max(abs(worldPos.x) / 93.0, abs(worldPos.z - 275.0) / 83.0);
        float outerVignette = 1.0 - 0.12 * smoothstep(0.65, 1.0, outerEdge);

        return env.CeilingLightRadiance * (1.55 * paneCushion * outerVignette * lerp(0.90, 1.0, mullionResolve));
    }

    if (materialId == DarkBronzeMaterialId || materialId == BrushedGoldMaterialId)
    {
        float2 relXZ = abs(worldPos.xz - CeilingLightCenter.xz);
        if (relXZ.x < CeilingLightHalfSize.x - 1.5 && relXZ.y < CeilingLightHalfSize.y - 1.5 &&
            worldPos.y > CeilingLightShadowY + 0.2 && worldPos.y < CeilingLightCenter.y + 0.2)
        {
            float ceilingFootprint = pixelFootprint / max(abs(viewDir.y), 0.04);
            float mullionResolve = saturate(SkylightMullionWidth / max(ceilingFootprint, SkylightMullionWidth));

            return env.CeilingLightRadiance * (1.25 * (1.0 - mullionResolve));
        }
    }

    if (materialId == CrystalUplightMaterialId)
    {
        float3 coreTint = float3(1.00, 0.74, 0.38);
        if (IsEmeraldCrystalZone(worldPos))
        {
            coreTint = float3(0.18, 1.00, 0.56);
        }
        else if (worldPos.x > 350.0 && abs(worldPos.z - 185.0) < 90.0)
        {
            coreTint = float3(1.00, 0.58, 0.36);
        }

        float padProfile = 1.0;
        if (abs(abs(worldPos.x) - 548.0) < 30.0 && abs(worldPos.z + 364.0) < 30.0)
        {
            float rNorm = saturate(length(float2(abs(worldPos.x) - 548.0, worldPos.z + 364.0)) / 22.0);
            padProfile = lerp(1.10, 0.65, rNorm * rNorm);
        }

        float distancePrefilter = lerp(1.0, 0.58, smoothstep(2.5, 9.0, pixelFootprint));

        return coreTint * (material.Emission * env.NightLightIntensity * padProfile * distancePrefilter);
    }

    if (materialId == CofferLightMaterialId)
    {
        float3 coveTint = float3(1.00, 0.66, 0.30);
        float stripCoverage = max(1.7 / max(pixelFootprint, 1.7), 0.28);
        float endFade = 1.0;
        float gain = 1.0;
        if (worldPos.y < 320.0)
        {
            endFade = 1.0 - 0.16 * smoothstep(75.0, 104.0, abs(worldPos.z - 80.0));
            gain = 0.85;
        }
        else if (worldPos.z < -600.0)
        {
            endFade = 1.0 - 0.22 * smoothstep(380.0, 434.0, abs(worldPos.x));
        }
        else
        {
            endFade = 1.0 - 0.22 * smoothstep(260.0, 311.0, abs(worldPos.z - 284.0));
        }

        return coveTint * (material.Emission * env.NightLightIntensity * stripCoverage * endFade * gain);
    }

    if (materialId == WarmAccentStripMaterialId)
    {
        float stripCoverage = max(WarmAccentStripWidth / max(pixelFootprint, WarmAccentStripWidth), 0.22);
        float ceilingScale = worldPos.y > 500.0 ? 0.52 : 1.0;

        return float3(1.00, 0.68, 0.32) * (material.Emission * env.NightLightIntensity * stripCoverage * ceilingScale);
    }

    return material.Albedo * material.Emission;
}

bool IsInsideSanctuaryShell(float3 worldPos)
{
    return abs(worldPos.x) < 324.0 && worldPos.y < 560.0 && worldPos.z > 0.0 && worldPos.z < 588.0;
}

bool IsCeilingLightPotentiallyVisible(float3 worldPos)
{
    if (worldPos.y >= CeilingLightCenter.y - 0.1)
    {
        return false;
    }

    if (abs(worldPos.x) > 342.0 && worldPos.z > 6.0 && worldPos.z < 558.0 && worldPos.y >= -28.0)
    {
        return false;
    }

    return true;
}

float3 EvaluateClippedQuadIrradiance(SceneEnvironment env, float3 worldPos, float3 normal)
{
    if (worldPos.y >= CeilingLightCenter.y - 0.1)
    {
        return 0.0;
    }

    float3 polyIn[5];
    polyIn[0] = CeilingLightCenter + float3(-CeilingLightHalfSize.x, 0.0, -CeilingLightHalfSize.y) - worldPos;
    polyIn[1] = CeilingLightCenter + float3(-CeilingLightHalfSize.x, 0.0, CeilingLightHalfSize.y) - worldPos;
    polyIn[2] = CeilingLightCenter + float3(CeilingLightHalfSize.x, 0.0, CeilingLightHalfSize.y) - worldPos;
    polyIn[3] = CeilingLightCenter + float3(CeilingLightHalfSize.x, 0.0, -CeilingLightHalfSize.y) - worldPos;
    polyIn[4] = 0.0;

    float3 polyOut[5];
    int outCount = 0;

    for (int i = 0; i < 4; i++)
    {
        float3 a = polyIn[i];
        float3 b = polyIn[(i + 1) & 3];
        float da = dot(a, normal);
        float db = dot(b, normal);

        if (da >= 0.0)
        {
            polyOut[outCount++] = a;
            if (db < 0.0)
            {
                polyOut[outCount++] = lerp(a, b, da / (da - db));
            }
        }
        else if (db >= 0.0)
        {
            polyOut[outCount++] = lerp(a, b, da / (da - db));
        }
    }

    if (outCount < 3)
    {
        return 0.0;
    }

    for (int i = 0; i < outCount; i++)
    {
        polyOut[i] = normalize(polyOut[i]);
    }

    float3 sum = 0.0;
    for (int i = 0; i < outCount; i++)
    {
        float3 a = polyOut[i];
        float3 b = polyOut[(i + 1 < outCount) ? (i + 1) : 0];
        float3 c = cross(a, b);
        float sinTheta = length(c);
        if (sinTheta > 1e-5)
        {
            float cosTheta = clamp(dot(a, b), -1.0, 1.0);
            sum += c * (atan2(sinTheta, cosTheta) / sinTheta);
        }
    }

    float formFactor = max(0.0, dot(sum, normal)) * (0.5 * InvPI);

    return env.CeilingLightRadiance * formFactor;
}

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

        float wrapCos = saturate((dot(dirToProbe, normal) + 1.0) * 0.5);
        weight *= max(wrapCos * wrapCos * wrapCos, 0.002);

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

bool TraceVisibilityRay(RaytracingAccelerationStructure scene, float3 origin, float3 direction, float maxDistance)
{
    if (maxDistance <= RayMinDistance + RayOffset)
    {
        return true;
    }

    RayDesc ray;
    ray.Origin = origin;
    ray.Direction = direction;
    ray.TMin = RayMinDistance;
    ray.TMax = maxDistance - RayOffset;

    RayQuery<RAY_FLAG_FORCE_OPAQUE | RAY_FLAG_ACCEPT_FIRST_HIT_AND_END_SEARCH | RAY_FLAG_SKIP_PROCEDURAL_PRIMITIVES>
        query;
    query.TraceRayInline(scene, RAY_FLAG_NONE, RayMaskOpaque, ray);
    query.Proceed();

    return query.CommittedStatus() == COMMITTED_NOTHING;
}

bool TraceCeilingPointVisibility(RaytracingAccelerationStructure scene, float3 worldPos, float3 geoNormal,
                                 float3 shadingNormal, float minNdotL)
{
    bool belowCoffer = worldPos.y < 552.0;
    float3 target =
        float3(CeilingLightCenter.x, belowCoffer ? CeilingLightShadowY : CeilingLightCenter.y, CeilingLightCenter.z);
    float3 toCeiling = target - worldPos;
    float dist = length(toCeiling);
    float3 dirToCeiling = toCeiling / max(dist, 1e-4);
    if (dot(shadingNormal, dirToCeiling) <= minNdotL)
    {
        return false;
    }

    float3 rayOrigin = OffsetRayOrigin(worldPos, geoNormal, dirToCeiling);

    return TraceVisibilityRay(scene, rayOrigin, dirToCeiling, dist - (belowCoffer ? 1.5 : 0.15));
}

bool TraceClosestHit(RaytracingAccelerationStructure scene, float3 origin, float3 direction, uint instanceMask,
                     out uint instanceIndex, out uint primitiveIndex, out float2 barycentrics, out float hitDistance)
{
    RayDesc ray;
    ray.Origin = origin;
    ray.Direction = direction;
    ray.TMin = RayMinDistance;
    ray.TMax = RayMaxDistance;

    RayQuery<RAY_FLAG_FORCE_OPAQUE | RAY_FLAG_SKIP_PROCEDURAL_PRIMITIVES> query;
    query.TraceRayInline(scene, RAY_FLAG_NONE, instanceMask, ray);
    query.Proceed();

    if (query.CommittedStatus() == COMMITTED_NOTHING)
    {
        instanceIndex = InvalidIndex;
        primitiveIndex = 0u;
        barycentrics = 0.0;
        hitDistance = RayMaxDistance;

        return false;
    }

    instanceIndex = query.CommittedInstanceIndex();
    primitiveIndex = query.CommittedPrimitiveIndex();
    barycentrics = query.CommittedTriangleBarycentrics();
    hitDistance = query.CommittedRayT();

    return true;
}

GeometryHit ReconstructGeometryHit(uint instanceIndex, uint primitiveIndex, float2 barycentrics,
                                   StructuredBuffer<SceneVertex> vertices, StructuredBuffer<uint> indices,
                                   StructuredBuffer<SceneInstance> instances)
{
    SceneInstance instance = instances[instanceIndex];
    uint firstIndex = instance.FirstIndex + primitiveIndex * 3u;

    SceneVertex v0 = vertices[indices[firstIndex + 0u]];
    SceneVertex v1 = vertices[indices[firstIndex + 1u]];
    SceneVertex v2 = vertices[indices[firstIndex + 2u]];

    float3 weights = float3(1.0 - barycentrics.x - barycentrics.y, barycentrics.x, barycentrics.y);
    float3 localPos = v0.Position * weights.x + v1.Position * weights.y + v2.Position * weights.z;
    float3 localNormal = normalize(v0.Normal * weights.x + v1.Normal * weights.y + v2.Normal * weights.z);
    float3 localFaceNormal = normalize(cross(v1.Position - v0.Position, v2.Position - v0.Position));

    if (dot(localFaceNormal, localNormal) < 0.0)
    {
        localFaceNormal = -localFaceNormal;
    }

    float3 worldPos = mul(float4(localPos, 1.0), instance.ObjectToWorld).xyz;
    float3 prevWorldPos =
        instance.IsDynamic != 0u ? mul(float4(localPos, 1.0), instance.PreviousObjectToWorld).xyz : worldPos;

    GeometryHit hit;
    hit.Position = worldPos;
    hit.ObjectPosition = localPos;
    hit.MaterialId = instance.MaterialOverride != InvalidIndex ? instance.MaterialOverride : v0.MaterialId;
    hit.Velocity = worldPos - prevWorldPos;
    hit.Normal = normalize(mul(float4(localNormal, 0.0), instance.ObjectToWorld).xyz);
    hit.LocalNormal = localNormal;
    hit.GeometricNormal = normalize(mul(float4(localFaceNormal, 0.0), instance.ObjectToWorld).xyz);

    return hit;
}

float3 EvaluateNightAccentIrradiance(SceneEnvironment env, float3 worldPos, float3 normal)
{
    if (env.NightLightIntensity <= 0.001)
    {
        return 0.0;
    }

    float3 accent = 0.0;
    float ax = abs(worldPos.x);

    if (worldPos.y > -28.0 && worldPos.y < -12.0)
    {
        float2 rimCenter = 0.0;
        float2 rimHalf = -1.0;
        if (ax < 150.0 && worldPos.z > -622.0 && worldPos.z < -326.0)
        {
            rimCenter = float2(0.0, -474.0);
            rimHalf = float2(138.0, 138.0);
        }
        else if (ax > 352.0 && ax < 460.0 && worldPos.z > -194.0 && worldPos.z < 594.0)
        {
            rimCenter = float2(406.0, 200.0);
            rimHalf = float2(46.0, 382.0);
        }
        else if (ax > 484.0 && ax < 612.0 && worldPos.z > -854.0 && worldPos.z < -526.0)
        {
            rimCenter = float2(548.0, -690.0);
            rimHalf = float2(56.0, 152.0);
        }
        else if (ax > 913.0 && ax < 1017.0 && worldPos.z > -842.0 && worldPos.z < -258.0)
        {
            rimCenter = float2(965.0, -550.0);
            rimHalf = float2(44.0, 280.0);
        }
        else if (ax > 913.0 && ax < 1017.0 && worldPos.z > 26.0 && worldPos.z < 710.0)
        {
            rimCenter = float2(965.0, 368.0);
            rimHalf = float2(44.0, 330.0);
        }

        if (rimHalf.x > 0.0)
        {
            float2 rimDelta = abs(float2(ax, worldPos.z) - rimCenter) - rimHalf;
            float rimDist = length(max(rimDelta, 0.0)) + abs(min(max(rimDelta.x, rimDelta.y), 0.0));
            float rimGlow = exp(-rimDist * 0.14);
            accent += (float3(0.45, 0.86, 0.82) * 0.26 + float3(1.00, 0.82, 0.56) * 0.16) * rimGlow;
        }
    }

    if (ax < 268.0 && worldPos.z > -206.0 && worldPos.z < -16.0 && worldPos.y > -28.0 && worldPos.y < 6.0)
    {
        for (int i = 0; i < 3; i++)
        {
            float yTop = -20.25 + float(i) * 6.75;
            float zFront = -178.0 + float(i) * 52.0;
            float halfW = 264.0 - float(i) * 12.0;
            if (ax <= halfW + 4.0)
            {
                float stripY = yTop - 1.95;
                float stripZ = zFront - 0.35;
                float dy = worldPos.y - stripY;
                float dz = worldPos.z - stripZ;
                float d = sqrt(dy * dy + dz * dz);
                if (d < 22.0)
                {
                    float3 dirToStrip = float3(0.0, stripY - worldPos.y, stripZ - worldPos.z) / max(d, 0.5);
                    float nDot = saturate(dot(normal, dirToStrip) * 0.6 + 0.4);
                    accent += float3(1.00, 0.72, 0.36) * (exp(-d * 0.20) * 0.75 * nDot);
                }
            }
        }
    }

    if (worldPos.y > -28.0 && worldPos.y < 36.0)
    {
        float yFade = saturate(1.0 - abs(worldPos.y + 24.0) / 56.0);

        float2 northCenterDelta = worldPos.xz - float2(0.0, 815.0);
        float dNorthCenter = length(northCenterDelta);
        if (dNorthCenter < 130.0)
        {
            float halo = exp(-max(dNorthCenter - 36.0, 0.0) * 0.032) * yFade;
            accent += float3(1.00, 0.76, 0.44) * (halo * 0.34);
        }

        float2 northSideDelta = float2(ax, worldPos.z) - float2(965.0, 845.0);
        float dNorthSide = length(northSideDelta);
        if (dNorthSide < 130.0)
        {
            float halo = exp(-max(dNorthSide - 34.0, 0.0) * 0.032) * yFade;
            accent += float3(1.00, 0.76, 0.44) * (halo * 0.34);
        }

        float2 southSideDelta = float2(ax, worldPos.z) - float2(965.0, -950.0);
        float dSouthSide = length(southSideDelta);
        if (dSouthSide < 120.0)
        {
            float halo = exp(-max(dSouthSide - 34.0, 0.0) * 0.035) * yFade;
            accent += float3(1.00, 0.76, 0.44) * (halo * 0.30);
        }
    }

    if (abs(worldPos.x + 548.0) < 90.0 && worldPos.z > -60.0 && worldPos.z < 220.0 && worldPos.y > -16.0 &&
        worldPos.y < 140.0)
    {
        float clampedZ = clamp(worldPos.z, -24.0, 184.0);
        float3 toBar = float3(-548.0, 269.0, clampedZ) - worldPos;
        float d2 = dot(toBar, toBar);
        float d = sqrt(max(d2, 1.0));
        float3 L = toBar / d;
        float nDot = saturate(dot(normal, L) * 0.75 + 0.25);
        accent += float3(1.00, 0.82, 0.56) * (nDot * 14000.0 / (d2 + 24000.0));
    }

    if (ax > 330.0 && ax < 668.0 && worldPos.y > 558.0 && worldPos.y < 590.0 && worldPos.z > -30.0 &&
        worldPos.z < 600.0)
    {
        float dOuter = abs(ax - 663.2);
        float dInner = abs(ax - 334.8);
        float coveFalloff = exp(-dOuter * 0.038) + exp(-dInner * 0.038);
        float rafterFace = saturate(abs(normal.z) * 0.72 + max(-normal.y, 0.0) * 0.45 + 0.15);
        accent += float3(1.00, 0.70, 0.34) * (coveFalloff * rafterFace * 1.45);
    }

    if (ax < 448.0 && worldPos.y > 556.0 && worldPos.y < 590.0 && worldPos.z > -1240.0 && worldPos.z < -1140.0)
    {
        float dPorticoCove = abs(worldPos.z + 1148.6);
        float soffitFace = saturate(max(-normal.y, 0.0) * 0.60 + abs(normal.z) * 0.40 + 0.15);
        accent += float3(1.00, 0.70, 0.34) * (exp(-dPorticoCove * 0.045) * soffitFace * 1.25);
    }

    return accent * env.NightLightIntensity;
}

float ComputeSanctuaryWallLightVisibility(float3 worldPos, float3 lightPos)
{
    float vis = 1.0;

    [unroll]
    for (int side = -1; side <= 1; side += 2)
    {
        float wallX = float(side) * 308.0;
        if ((worldPos.x - wallX) * (lightPos.x - wallX) < 0.0)
        {
            float t = (wallX - worldPos.x) / (lightPos.x - worldPos.x);
            float yCross = lerp(worldPos.y, lightPos.y, t);
            float zCross = lerp(worldPos.z, lightPos.z, t);
            float yCov = smoothstep(-8.0, 8.0, yCross) * (1.0 - smoothstep(552.0, 568.0, yCross));
            float zCov = smoothstep(-4.0, 12.0, zCross) * (1.0 - smoothstep(580.0, 596.0, zCross));
            vis *= 1.0 - yCov * zCov;
        }
    }

    if ((worldPos.z - 574.0) * (lightPos.z - 574.0) < 0.0)
    {
        float t = (574.0 - worldPos.z) / (lightPos.z - worldPos.z);
        float xCross = abs(lerp(worldPos.x, lightPos.x, t));
        float yCross = lerp(worldPos.y, lightPos.y, t);
        float wallXCov = 1.0 - smoothstep(316.0, 332.0, xCross);
        float wallYCov = smoothstep(-8.0, 8.0, yCross) * (1.0 - smoothstep(552.0, 568.0, yCross));
        float winXCov = 1.0 - smoothstep(120.0, 128.0, xCross);
        float winYCov = smoothstep(66.0, 74.0, yCross) * (1.0 - smoothstep(446.0, 454.0, yCross));
        float occ = saturate(wallXCov * wallYCov * (1.0 - 0.67 * winXCov * winYCov));
        vis *= 1.0 - occ;
    }

    return vis;
}

float ComputeNightLightAttenuation(uint lightIdx, float3 worldPos, out float3 L, out float dist)
{
    float4 posRange = NightLightPosAndRange[lightIdx];
    float4 shape = NightLightShapeAndTrim[lightIdx];
    float3 toLight = posRange.xyz - worldPos;
    float distSq = dot(toLight, toLight);
    float rangeSq = posRange.w * posRange.w;
    if (distSq >= rangeSq || distSq < shape.w)
    {
        L = 0.0;
        dist = 0.0;

        return 0.0;
    }

    float invDist = rsqrt(distSq);
    dist = distSq * invDist;
    L = toLight * invDist;

    float beamWeight = 1.0;
    if (shape.x > 0.5)
    {
        if (L.y <= 0.14)
        {
            return 0.0;
        }

        beamWeight = pow(saturate((L.y - 0.14) / 0.86), 1.65);
    }
    else
    {
        beamWeight = smoothstep(-0.99, -0.88, -L.y);
        if (beamWeight <= 1e-4)
        {
            return 0.0;
        }
    }

    float wallVis = ComputeSanctuaryWallLightVisibility(worldPos, posRange.xyz);
    if (wallVis <= 1e-4)
    {
        return 0.0;
    }

    float r2 = distSq / rangeSq;
    float window = saturate(1.0 - r2 * r2);
    float coreFade = saturate((dist - 6.0) / 8.0);

    return (window * window) * coreFade * beamWeight * wallVis / (distSq + shape.y);
}

float3 EvaluateNightLightsSecondary(SceneEnvironment env, float3 worldPos, float3 shadingNormal, float3 diffuseAlbedo)
{
    if (env.NightLightIntensity <= 0.001)
    {
        return 0.0;
    }

    float interiorDepth =
        min(min(289.0 - abs(worldPos.x), worldPos.z - 2.0), min(558.0 - worldPos.z, 556.0 - worldPos.y));
    float exteriorFactor = worldPos.y >= -1.0 ? lerp(0.45, 1.0, 1.0 - smoothstep(0.0, 160.0, interiorDepth)) : 1.0;

    float3 lightSum = 0.0;
    for (uint i = 0u; i < NightLightCount; i++)
    {
        float3 L;
        float dist;
        float atten = ComputeNightLightAttenuation(i, worldPos, L, dist);
        if (atten > 0.0)
        {
            float NdotL = saturate(dot(shadingNormal, L));
            lightSum += NightLightFluxAndRadius[i].xyz * (atten * NdotL);
        }
    }

    float3 nightIrr = lightSum * (exteriorFactor * env.NightLightIntensity * InvPI);
    float3 accentIrr = EvaluateNightAccentIrradiance(env, worldPos, shadingNormal) * InvPI;

    return diffuseAlbedo * (nightIrr + accentIrr);
}

float EvaluateUnderwaterCaustics(float2 surfaceXZ, float depthBelow, float elapsedSeconds)
{
    float2 unusedGrad;
    float3 hessian;
    SampleWaterWaveField(surfaceXZ, elapsedSeconds, 0.0, true, unusedGrad, hessian);

    float alpha = min(depthBelow * 1.62, 52.0);
    float det =
        max((1.0 + alpha * hessian.x) * (1.0 + alpha * hessian.y) - (alpha * hessian.z) * (alpha * hessian.z), 0.50);

    return clamp(1.0 / det, 0.68, 1.88);
}

float3 EvaluateUnderwaterSconce(float3 surfacePos, float3 surfaceNormal, float3 sconcePos, float2 inwardXZ)
{
    float3 toLight = sconcePos - surfacePos;
    float d2 = dot(toLight, toLight);
    float d = sqrt(max(d2, 1.0));
    float3 L = toLight / d;

    float2 horizVec = -toLight.xz;
    float horizLen = length(horizVec);
    float2 horizDir = horizLen > 1e-4 ? (horizVec / horizLen) : inwardXZ;
    float beam = (0.35 + 0.65 * pow(saturate(dot(inwardXZ, horizDir)), 1.25)) *
                 (0.45 + 0.55 * saturate(L.y + 0.45));
    float nDot = saturate(dot(surfaceNormal, L) * 0.72 + 0.28);
    float atten = beam * nDot / (1.0 + d2 * 0.0012);

    return float3(1.00, 0.85, 0.58) * exp(-float3(0.025, 0.0072, 0.0042) * d) * atten;
}

void IntersectPoolBasin(float3 waterPos, float3 normal, float3 viewDir, float minDownY, out float3 refrDir,
                        out float2 minXZ, out float2 maxXZ, out float tCavity, out float3 cavityPos,
                        out float3 cavityNormal, out bool hitPier)
{
    refrDir = refract(-viewDir, normal, 1.0 / 1.333);
    if (refrDir.y > minDownY)
    {
        refrDir = normalize(float3(refrDir.x, minDownY, refrDir.z));
    }

    GetPoolBasinBounds(waterPos.xz, minXZ, maxXZ);

    float tFloor = (BasinFloorY - waterPos.y) / refrDir.y;
    float tWallX = refrDir.x > 1e-5 ? (maxXZ.x - waterPos.x) / refrDir.x
                                    : (refrDir.x < -1e-5 ? (minXZ.x - waterPos.x) / refrDir.x : 1e6);
    float tWallZ = refrDir.z > 1e-5 ? (maxXZ.y - waterPos.z) / refrDir.z
                                    : (refrDir.z < -1e-5 ? (minXZ.y - waterPos.z) / refrDir.z : 1e6);
    tWallX = max(tWallX, 0.0);
    tWallZ = max(tWallZ, 0.0);

    tCavity = tFloor;
    cavityNormal = float3(0.0, 1.0, 0.0);
    hitPier = false;
    if (tWallX < tCavity)
    {
        tCavity = tWallX;
        cavityNormal = float3(refrDir.x > 0.0 ? -1.0 : 1.0, 0.0, 0.0);
    }

    if (tWallZ < tCavity)
    {
        tCavity = tWallZ;
        cavityNormal = float3(0.0, 0.0, refrDir.z > 0.0 ? -1.0 : 1.0);
    }

    if (IsInOuterPoolColumn(waterPos.x))
    {
        float2 pierXZ = GetOuterPoolPierCenter(waterPos.x);
        float2 oc = waterPos.xz - pierXZ;
        float a = dot(refrDir.xz, refrDir.xz);
        float b = dot(oc, refrDir.xz);
        float c1 = dot(oc, oc) - OuterPoolPierRadius * OuterPoolPierRadius;

        if (c1 <= 0.0)
        {
            tCavity = 0.0;
            float2 radial = length(oc) > 1e-4 ? normalize(oc) : float2(0.0, -1.0);
            cavityNormal = float3(radial.x, 0.0, radial.y);
            hitPier = true;
        }
        else if (a > 1e-6 && b < 0.0)
        {
            float disc1 = b * b - a * c1;
            if (disc1 > 0.0)
            {
                float t1 = (-b - sqrt(disc1)) / a;
                float y1 = waterPos.y + refrDir.y * t1;
                if (t1 > 0.0 && t1 < tCavity && y1 >= OuterPoolFootTopY)
                {
                    tCavity = t1;
                    float2 n1 = normalize(oc + refrDir.xz * t1);
                    cavityNormal = float3(n1.x, 0.0, n1.y);
                    hitPier = true;
                }
            }
        }

        if (!hitPier)
        {
            float tCap = (OuterPoolFootTopY - waterPos.y) / refrDir.y;
            if (tCap > 0.0 && tCap < tCavity)
            {
                float2 pCap = oc + refrDir.xz * tCap;
                if (dot(pCap, pCap) <= OuterPoolFootRadius * OuterPoolFootRadius)
                {
                    tCavity = tCap;
                    cavityNormal = float3(0.0, 1.0, 0.0);
                    hitPier = true;
                }
            }
        }

        float c2 = dot(oc, oc) - OuterPoolFootRadius * OuterPoolFootRadius;
        if (a > 1e-6 && c2 > 0.0 && b < 0.0)
        {
            float disc2 = b * b - a * c2;
            if (disc2 > 0.0)
            {
                float t2 = (-b - sqrt(disc2)) / a;
                float y2 = waterPos.y + refrDir.y * t2;
                if (t2 > 0.0 && t2 < tCavity && y2 <= OuterPoolFootTopY && y2 >= BasinFloorY)
                {
                    tCavity = t2;
                    float2 n2 = normalize(oc + refrDir.xz * t2);
                    cavityNormal = float3(n2.x, 0.0, n2.y);
                    hitPier = true;
                }
            }
        }
    }

    cavityPos = waterPos + refrDir * tCavity;
}

bool IsOccludedByOuterPoolPier(float3 startPos, float3 endPos)
{
    if (!IsInOuterPoolColumn(startPos.x))
    {
        return false;
    }

    float2 pierXZ = GetOuterPoolPierCenter(startPos.x);
    float2 seg = endPos.xz - startPos.xz;
    float segLenSq = dot(seg, seg);
    if (segLenSq < 1e-6)
    {
        return false;
    }

    float t = clamp(dot(pierXZ - startPos.xz, seg) / segLenSq, 0.0, 1.0);
    float yAtClosest = lerp(startPos.y, endPos.y, t);
    float radius = yAtClosest < OuterPoolFootTopY ? OuterPoolFootRadius : OuterPoolPierRadius;
    float2 diff = startPos.xz + seg * t - pierXZ;

    return t > 0.02 && dot(diff, diff) < (radius - 0.15) * (radius - 0.15);
}

float3 ComputePoolSunEntry(float3 cavityPos, float3 waterNormal, float3 sunDir)
{
    float3 refractedDown = refract(-sunDir, waterNormal, 1.0 / 1.333);
    float3 sunUnderDir = normalize(float3(-refractedDown.x, max(-refractedDown.y, 0.25), -refractedDown.z));

    return cavityPos + sunUnderDir * ((WaterSurfaceY - cavityPos.y) / sunUnderDir.y);
}

float3 EvaluatePoolBasinShading(SceneEnvironment env, float3 cavityPos, float3 cavityNormal, float2 minXZ, float2 maxXZ,
                                float tCavity, float sunVis, float ao, float3 ambientIrr, float3 extraIrr, bool hitPier,
                                bool fullStoneDetail)
{
    float depthBelow = max(WaterSurfaceY - cavityPos.y, 0.2);
    float depthAboveFloor = max(cavityPos.y - BasinFloorY, 0.0);
    float distX = min(max(cavityPos.x - minXZ.x, 0.0), max(maxXZ.x - cavityPos.x, 0.0));
    float distZ = min(max(cavityPos.z - minXZ.y, 0.0), max(maxXZ.y - cavityPos.z, 0.0));
    float wallDist = min(distX, distZ);

    float3 basinAlbedo;
    float cavityAo = 1.0;
    if (hitPier)
    {
        float2 pierXZ = GetOuterPoolPierCenter(cavityPos.x);
        float2 relXZ = cavityPos.xz - pierXZ;
        if (cavityPos.y > OuterPoolFootTopY + 0.05)
        {
            if (fullStoneDetail)
            {
                float arc = atan2(relXZ.y, relXZ.x) * OuterPoolPierRadius;
                basinAlbedo = EvaluateMarbleColor(float2(arc, cavityPos.y + 27.0) * (1.0 / 68.0), 0.75,
                                                  float3(0.048, 0.052, 0.060));
            }
            else
            {
                basinAlbedo = float3(0.052, 0.056, 0.064);
            }

            cavityAo = lerp(0.76, 1.0, smoothstep(0.0, 6.0, cavityPos.y - OuterPoolFootTopY));
        }
        else
        {
            basinAlbedo = float3(0.185, 0.135, 0.092);
            if (abs(cavityNormal.y) > 0.5)
            {
                float rFoot = length(relXZ);
                float goldRim = smoothstep(OuterPoolFootRadius - 2.0, OuterPoolFootRadius - 1.2, rFoot) *
                                (1.0 - smoothstep(OuterPoolFootRadius - 0.6, OuterPoolFootRadius, rFoot));
                basinAlbedo = lerp(basinAlbedo, float3(0.46, 0.36, 0.17), goldRim);
            }

            cavityAo = lerp(0.72, 1.0, smoothstep(0.0, 5.0, depthAboveFloor));
        }
    }
    else if (abs(cavityNormal.y) > 0.5)
    {
        cavityAo = lerp(0.68, 1.0, smoothstep(0.0, 22.0, wallDist));
        bool inOuterPool = IsInOuterPoolColumn(cavityPos.x);
        float pierDist = 0.0;
        if (inOuterPool)
        {
            float2 pierXZ = GetOuterPoolPierCenter(cavityPos.x);
            pierDist = max(length(cavityPos.xz - pierXZ) - OuterPoolFootRadius, 0.0);
            cavityAo *= lerp(0.58, 1.0, smoothstep(0.0, 16.0, pierDist));
        }

        if (fullStoneDetail)
        {
            float2 stoneUv = cavityPos.xz * 0.016;
            float cloud = FbmNoise2D(stoneUv) / 0.875;
            float detail = FbmNoise2D(stoneUv * 2.7 + cloud * 1.15) / 0.875;
            float veinWave = abs(sin((stoneUv.x * 0.85 + stoneUv.y * 0.62 + cloud * 1.55 + detail * 0.45) * PI));
            float vein = pow(saturate(1.0 - veinWave), 7.5);

            float3 baseStone =
                lerp(float3(0.095, 0.148, 0.158), float3(0.148, 0.205, 0.214), cloud * 0.65 + detail * 0.35);
            basinAlbedo = lerp(baseStone, float3(0.215, 0.268, 0.262), vein * 0.32);

            float2 slabGrid = abs(frac(cavityPos.xz * (1.0 / 64.0)) - 0.5);
            float slabJoint = max(smoothstep(0.474, 0.488, slabGrid.x), smoothstep(0.474, 0.488, slabGrid.y));
            basinAlbedo = lerp(basinAlbedo, basinAlbedo * 0.52, slabJoint * 0.75);
            cavityAo *= lerp(1.0, 0.84, slabJoint);

            float brassMask = smoothstep(9.6, 10.3, wallDist) * (1.0 - smoothstep(11.5, 12.2, wallDist));
            if (inOuterPool)
            {
                brassMask *= smoothstep(4.0, 10.0, pierDist);
            }

            basinAlbedo = lerp(basinAlbedo, float3(0.52, 0.40, 0.19), brassMask * 0.85);
        }
        else
        {
            basinAlbedo = float3(0.125, 0.178, 0.188);
        }
    }
    else
    {
        if (fullStoneDetail)
        {
            float along = abs(cavityNormal.x) > 0.5 ? cavityPos.z : cavityPos.x;
            float2 wallUv = float2(along * 0.020, depthBelow * 0.045);
            float strata = FbmNoise2D(wallUv) / 0.875;
            float grain = ValueNoise2D(wallUv * 3.2);
            basinAlbedo = float3(0.155, 0.198, 0.206) * lerp(0.88, 1.10, strata * 0.65 + grain * 0.35);
            cavityAo = lerp(0.66, 1.0, smoothstep(0.0, 7.0, depthBelow)) *
                       lerp(0.78, 1.0, smoothstep(0.0, 9.0, depthAboveFloor));
        }
        else
        {
            basinAlbedo = float3(0.155, 0.198, 0.206);
        }
    }

    float sunNdotL = saturate(dot(cavityNormal, env.KeyLightDirection));
    float causticScale = 1.0;
    if (fullStoneDetail && sunVis > 0.001 && sunNdotL > 0.0)
    {
        float3 sunUnder = refract(-env.KeyLightDirection, float3(0.0, 1.0, 0.0), 1.0 / 1.333);
        float2 sunEntryXZ = cavityPos.xz - sunUnder.xz * (depthBelow / max(-sunUnder.y, 0.28));
        float rawFlux = EvaluateUnderwaterCaustics(sunEntryXZ, depthBelow, env.ElapsedSeconds);
        float causticMask = (env.IsLunarDisk ? 0.35 : 1.0) * smoothstep(0.6, 5.5, depthBelow);
        causticScale = lerp(1.0, rawFlux, causticMask);
    }

    float sconceY = WaterSurfaceY - 9.5;
    float zMid = 0.5 * (minXZ.y + maxXZ.y);
    float baseBay = round((cavityPos.z - zMid) / 92.0);
    float3 sconceRaw = 0.0;

    [unroll]
    for (int k = -1; k <= 1; k++)
    {
        float sz = zMid + (baseBay + float(k)) * 92.0;
        if (sz >= minXZ.y + 34.0 && sz <= maxXZ.y - 34.0)
        {
            sconceRaw += EvaluateUnderwaterSconce(cavityPos, cavityNormal, float3(minXZ.x + 2.2, sconceY, sz),
                                                  float2(1.0, 0.0));
            sconceRaw += EvaluateUnderwaterSconce(cavityPos, cavityNormal, float3(maxXZ.x - 2.2, sconceY, sz),
                                                  float2(-1.0, 0.0));
        }
    }

    if ((maxXZ.x - minXZ.x) > 180.0)
    {
        float xMid = 0.5 * (minXZ.x + maxXZ.x);
        [unroll]
        for (int j = -1; j <= 1; j += 2)
        {
            float sx = xMid + float(j) * 62.0;
            sconceRaw += EvaluateUnderwaterSconce(cavityPos, cavityNormal, float3(sx, sconceY, minXZ.y + 2.2),
                                                  float2(0.0, 1.0));
            sconceRaw += EvaluateUnderwaterSconce(cavityPos, cavityNormal, float3(sx, sconceY, maxXZ.y - 2.2),
                                                  float2(0.0, -1.0));
        }
    }

    float sconcePower = 0.26 + 4.20 * env.NightLightIntensity;
    float3 sunDirect = env.KeyLightIrradiance * (sunVis * sunNdotL * InvPI * causticScale);
    float3 skyFill =
        EvaluateSkyAmbient(float3(0.0, 1.0, 0.0), env) * (0.30 * saturate(cavityNormal.y * 0.5 + 0.5) * cavityAo);
    float3 deepAmbientGlow = float3(0.055, 0.165, 0.195) * ((0.12 + 0.24 * env.NightLightIntensity) * cavityAo);

    float3 lightIrr = ambientIrr * (lerp(1.0, ao, 0.45) * 0.70 * cavityAo) + skyFill + sunDirect + extraIrr +
                      sconceRaw * sconcePower + deepAmbientGlow;
    float waterPath = tCavity + depthBelow * 0.65;
    float3 transmittance = exp(-WaterAbsorption * waterPath);
    float scatterAmount = 1.0 - exp(-waterPath * 0.016);
    float sconceScatter = saturate((sconceRaw.r + sconceRaw.g) * (0.18 + 0.95 * env.NightLightIntensity));
    float scatterDrive = saturate(env.KeyLightIrradiance.y * 0.045 * (0.30 + 0.70 * sunVis) + sconceScatter * 0.28);

    return basinAlbedo * lightIrr * transmittance + float3(0.032, 0.125, 0.155) * (scatterAmount * scatterDrive);
}

float3 EvaluateWaterAnalyticalSubsurface(SceneEnvironment env, float3 waterPos, float3 viewDir, float sunVis,
                                         float3 ambientIrr)
{
    float3 refrDir;
    float2 minXZ;
    float2 maxXZ;
    float tCavity;
    float3 cavityPos;
    float3 cavityNormal;
    bool hitPier;
    IntersectPoolBasin(waterPos, float3(0.0, 1.0, 0.0), viewDir, -0.08, refrDir, minXZ, maxXZ, tCavity, cavityPos,
                       cavityNormal, hitPier);

    float effectiveSunVis = 0.0;
    if (sunVis > 0.001 && env.KeyLightDirection.y > 0.02 && dot(cavityNormal, env.KeyLightDirection) > 0.0)
    {
        float3 entryPos = ComputePoolSunEntry(cavityPos, float3(0.0, 1.0, 0.0), env.KeyLightDirection);
        float rimMargin = min(min(entryPos.x - minXZ.x, maxXZ.x - entryPos.x),
                              min(entryPos.z - minXZ.y, maxXZ.y - entryPos.z));
        float basinVis =
            smoothstep(-0.5, 3.5, rimMargin) * (IsOccludedByOuterPoolPier(cavityPos, entryPos) ? 0.0 : 1.0);
        effectiveSunVis = sunVis * basinVis;
    }

    return EvaluatePoolBasinShading(env, cavityPos, cavityNormal, minXZ, maxXZ, tCavity, effectiveSunVis, 1.0,
                                    ambientIrr, 0.0, hitPier, false);
}
