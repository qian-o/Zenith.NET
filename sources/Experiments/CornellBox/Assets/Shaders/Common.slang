static const float PI = 3.14159265359;
static const float TwoPI = 6.28318530718;
static const float InvPI = 0.31830988618;
static const float RayOffset = 0.05;
static const float RayMinDistance = 0.01;
static const float RayMaxDistance = 50000.0;
static const float MinimumRoughness = 0.035;

static const uint InvalidIndex = 0xFFFFFFFFu;
static const uint RayMaskOpaque = 0x01u;
static const uint RayMaskAll = 0xFFu;
static const uint DarkBronzeMaterialId = 4u;
static const uint BrushedGoldMaterialId = 6u;
static const uint CeilingLightMaterialId = 14u;
static const uint LimestoneMaterialId = 18u;
static const uint WaterMaterialId = 19u;
static const uint LanternCoreMaterialId = 20u;
static const uint RecessedStripMaterialId = 21u;
static const uint MaxMaterialId = 22u;

static const float3 GlassSphereCenter = float3(-168.0, 190.0, 195.0);
static const float GlassSphereRadius = 48.0;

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
static const float RecessedStripWidth = 0.90;

static const uint EnvFlagIsPaused = 1u << 0;
static const uint EnvFlagIsLunarDisk = 1u << 1;

static const uint NightLanternCount = 8u;
static const float NightLanternRange = 760.0;
static const float3 NightLanternFlux = float3(1.00, 0.64, 0.28) * 44000.0;
static const float3 NightLanternPositions[NightLanternCount] = {
    float3(308.0, 133.5, -162.0), float3(-308.0, 133.5, -162.0),
    float3(862.0, 133.5, 284.0),  float3(-862.0, 133.5, 284.0),
    float3(390.0, 133.5, -890.0), float3(-390.0, 133.5, -890.0),
    float3(380.0, 133.5, 790.0),  float3(-380.0, 133.5, 790.0)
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
    return normalize(ReconstructWorldPosition(uv, 0.5, inverseViewProjection) - cameraPosition);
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

float ValueNoise2D(float2 p)
{
    int2 cell = int2(floor(p));
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);

    uint h00 = PCGHash(uint(cell.x) * 374761393u + uint(cell.y) * 668265263u);
    uint h10 = PCGHash(uint(cell.x + 1) * 374761393u + uint(cell.y) * 668265263u);
    uint h01 = PCGHash(uint(cell.x) * 374761393u + uint(cell.y + 1) * 668265263u);
    uint h11 = PCGHash(uint(cell.x + 1) * 374761393u + uint(cell.y + 1) * 668265263u);

    float v00 = float(h00 & 0xFFFFu) * (1.0 / 65535.0);
    float v10 = float(h10 & 0xFFFFu) * (1.0 / 65535.0);
    float v01 = float(h01 & 0xFFFFu) * (1.0 / 65535.0);
    float v11 = float(h11 & 0xFFFFu) * (1.0 / 65535.0);

    return lerp(lerp(v00, v10, u.x), lerp(v01, v11, u.x), u.y);
}

void SampleSpatiotemporalBlueNoise(uint2 pixel, uint frameIndex, out float u, out float v, out float w)
{
    float2 p = float2(pixel);
    float frame = float(frameIndex & 1023u);
    float ign0 = frac(52.9829189 * frac(0.06711056 * p.x + 0.00583715 * p.y));
    float ign1 = frac(52.9829189 * frac(0.00583715 * p.x - 0.06711056 * p.y + 0.38196601));
    float ign2 = frac(52.9829189 * frac(0.06711056 * p.y - 0.00583715 * p.x + 0.75487766));
    u = frac(ign0 + 0.7548776662 * frame);
    v = frac(ign1 + 0.5698402910 * frame);
    w = frac(ign2 + 0.6180339887 * frame);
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

    if (env.IsLunarDisk)
    {
        float lunarCorona = pow(keyAlign, 38.0) * 0.42 + pow(keyAlign, 6.0) * 0.06;
        gradient += float3(0.45, 0.62, 0.96) * (lunarCorona * 0.26);
    }
    else
    {
        float mieGlow = pow(keyAlign, 14.0) * 0.48 + pow(keyAlign, 3.0) * 0.12;
        gradient += env.KeyLightIrradiance * (mieGlow * 0.11);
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
        float veinContrast = fwMax > 0.0 ? saturate(1.0 - fwMean * 3.2) : 1.0;
        float3 lightTile = EvaluateMarbleColor(uv * 0.42 + tileShift, veinContrast * 0.45, material.Albedo);
        float3 darkTile = EvaluateMarbleColor(uv * 0.48 + tileShift + float2(2.8, -4.6), veinContrast * 0.42,
                                              float3(0.065, 0.070, 0.080));
        float3 brassSeam = float3(0.66, 0.50, 0.22);

        if (fwMax > 0.0)
        {
            float2 w = max(filterWidth, 1e-4);
            float2 checkerSlope =
                2.0 * (abs(frac((uv - 0.5 * w) * 0.5) - 0.5) - abs(frac((uv + 0.5 * w) * 0.5) - 0.5)) / w;
            float alt = saturate(0.5 - 0.5 * checkerSlope.x * checkerSlope.y);
            float2 dTile = abs(frac(uv) - 0.5);
            float seam = max(smoothstep(0.484 - w.x * 0.5, 0.484 + w.x * 0.5, dTile.x),
                             smoothstep(0.484 - w.y * 0.5, 0.484 + w.y * 0.5, dTile.y)) *
                         saturate(1.0 - fwMax * 2.5);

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
            float2 w = max(filterWidth, 1e-4);
            float detailFade = saturate(1.0 - fwMean * 2.0);
            float tone = lerp(0.97, tileTone * subtleGrain, detailFade);
            float inset = max(smoothstep(0.39, 0.41, tile.x), smoothstep(0.39, 0.41, tile.y)) *
                          (1.0 - smoothstep(0.445, 0.465, max(tile.x, tile.y))) * detailFade;
            float grout = max(smoothstep(0.474 - w.x * 0.5, 0.474 + w.x * 0.5, tile.x),
                              smoothstep(0.474 - w.y * 0.5, 0.474 + w.y * 0.5, tile.y));
            grout = lerp(0.055, grout, saturate(1.0 - fwMax * 1.5));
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

    if (materialId == LimestoneMaterialId)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, 42.0);
        float strata = 0.5 + 0.5 * sin(objectPos.y * 0.22 + ValueNoise2D(uv * 1.4) * 2.4);
        float grain = ValueNoise2D(uv * 3.8);
        float mottle = FbmNoise2D(uv * 0.85) / 0.875;
        float tone = lerp(0.95, 1.05, strata * 0.42 + grain * 0.30 + mottle * 0.28);
        albedo = lerp(albedo, albedo * tone, detailFade);
        roughness = clamp(roughness + (0.5 - strata * 0.65 - grain * 0.35) * 0.06 * detailFade, 0.30, 0.56);
    }
    else if (materialId == DarkBronzeMaterialId)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, 28.0);
        float patina = lerp(ValueNoise2D(uv * 2.2), FbmNoise2D(uv * 1.1) / 0.875, 0.5);
        albedo *= lerp(1.0, lerp(0.968, 1.032, patina), detailFade);
        roughness = clamp(roughness + (0.5 - patina) * 0.040 * detailFade, MinimumRoughness, 0.45);
    }
    else if (materialId == BrushedGoldMaterialId)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, 18.0);
        float brush = ValueNoise2D(float2(uv.x * 16.0, uv.y * 1.8));
        albedo *= lerp(1.0, lerp(0.982, 1.018, brush), detailFade);
        roughness = clamp(roughness + (0.5 - brush) * 0.028 * detailFade, MinimumRoughness, 0.40);
    }
}

float3 EvaluateWaterNormal(float3 worldPos, float3 worldNormal, float elapsedSeconds, float pixelFootprint)
{
    static const float2 WaveDirs[4] = {
        float2(0.848, 0.530),
        float2(-0.469, 0.883),
        float2(0.259, -0.966),
        float2(-0.914, -0.407)
    };

    static const float WaveK[4] = { 0.056, 0.094, 0.165, 0.290 };
    static const float WaveSpeed[4] = { 1.65, 2.15, 2.85, 3.70 };
    static const float WaveSlope[4] = { 0.0090, 0.0070, 0.0052, 0.0038 };

    float2 xz = worldPos.xz;
    float2 grad = 0.0;

    [unroll]
    for (int i = 0; i < 4; i++)
    {
        float k = WaveK[i];
        float octFade = saturate(1.0 - pixelFootprint * k * 0.22);
        if (octFade > 0.01)
        {
            float phase = dot(xz, WaveDirs[i]) * k + elapsedSeconds * WaveSpeed[i];
            float dWave = (cos(phase) + 0.20 * cos(2.0 * phase)) * (WaveSlope[i] * octFade);
            grad += WaveDirs[i] * dWave;
        }
    }

    float capFade = saturate(1.0 - pixelFootprint * 0.10);
    if (capFade > 0.01)
    {
        float2 p = float2(xz.x * 0.032, xz.y * 0.095);
        float2 pA = p + float2(elapsedSeconds * 0.18, elapsedSeconds * 0.22);
        float2 pB = p * 2.1 + float2(-elapsedSeconds * 0.14, elapsedSeconds * 0.28);
        float eps = 0.07;

        float h0 = FbmNoise2D(pA) + 0.55 * ValueNoise2D(pB);
        float hX = FbmNoise2D(pA + float2(eps, 0.0)) + 0.55 * ValueNoise2D(pB + float2(eps, 0.0));
        float hZ = FbmNoise2D(pA + float2(0.0, eps)) + 0.55 * ValueNoise2D(pB + float2(0.0, eps));

        grad += float2((hX - h0) * 0.45, hZ - h0) * ((0.0036 / eps) * capFade);
    }

    if (abs(xz.x) > 475.0 && abs(xz.x) < 780.0 && xz.y < -530.0 && xz.y > -850.0)
    {
        float2 pedestalCenter = float2(xz.x >= 0.0 ? 548.0 : -548.0, -690.0);
        float2 delta = xz - pedestalCenter;
        float dist = length(delta);
        if (dist > 28.0 && dist < 170.0)
        {
            float ringFade = exp(-(dist - 28.0) * 0.022) * saturate(1.0 - pixelFootprint * 0.06);
            float dRing = cos(dist * 0.28 - elapsedSeconds * 3.4) * (0.018 * ringFade);
            grad += (delta / dist) * dRing;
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
            float ringFade = exp(-(dist - 4.0) * 0.030) * saturate(1.0 - pixelFootprint * 0.07);
            float dRing = cos(dist * 0.32 - elapsedSeconds * 3.8) * (0.013 * ringFade);
            grad += (delta / dist) * dRing;
        }
    }

    return normalize(worldNormal - float3(grad.x, 0.0, grad.y));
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
        float eps = 0.035;
        float2 grainUV = uv * 5.5;
        float g0 = ValueNoise2D(grainUV);
        float gX = ValueNoise2D(grainUV + float2(eps, 0.0)) - g0;
        float gY = ValueNoise2D(grainUV + float2(0.0, eps)) - g0;
        float2 bump =
            float2(sign(f.x) * bevelBandX * 0.14 + gX * 0.18, sign(f.y) * bevelBandY * 0.14 + gY * 0.18) * detailFade;

        if (abs(worldNormal.y) >= 0.75)
        {
            return normalize(worldNormal - float3(bump.x, 0.0, bump.y));
        }

        float3 t;
        float3 b;
        BuildOrthonormalBasis(worldNormal, t, b);

        return normalize(worldNormal - (t * bump.x + b * bump.y) * 0.5);
    }

    if (materialId == LimestoneMaterialId)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, 42.0);
        float eps = 0.045;
        float g0 = ValueNoise2D(uv);
        float gX = ValueNoise2D(uv + float2(eps, 0.0)) - g0;
        float gY = ValueNoise2D(uv + float2(0.0, eps)) - g0;
        float3 t;
        float3 b;
        BuildOrthonormalBasis(worldNormal, t, b);

        return normalize(worldNormal - (t * gX + b * gY) * (0.090 * detailFade));
    }

    return worldNormal;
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

    if (materialId == LanternCoreMaterialId)
    {
        float coreAxial = saturate(1.0 - abs(worldPos.y - 133.5) * 0.11);
        float3 coreTint = lerp(float3(1.00, 0.58, 0.22), float3(1.00, 0.76, 0.42), coreAxial);
        float distancePrefilter = lerp(1.0, 0.45, smoothstep(2.0, 7.5, pixelFootprint));

        return coreTint *
               (material.Emission * env.NightLightIntensity * lerp(0.72, 1.16, coreAxial) * distancePrefilter);
    }

    if (materialId == RecessedStripMaterialId)
    {
        float stripCoverage = max(RecessedStripWidth / max(pixelFootprint, RecessedStripWidth), 0.22);

        return float3(1.00, 0.72, 0.36) * (material.Emission * env.NightLightIntensity * stripCoverage);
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

    return accent * env.NightLightIntensity;
}

float ComputeSanctuaryWallLanternVisibility(float3 worldPos, float3 lanternPos)
{
    float vis = 1.0;

    [unroll]
    for (int side = -1; side <= 1; side += 2)
    {
        float wallX = float(side) * 308.0;
        if ((worldPos.x - wallX) * (lanternPos.x - wallX) < 0.0)
        {
            float t = (wallX - worldPos.x) / (lanternPos.x - worldPos.x);
            float yCross = lerp(worldPos.y, lanternPos.y, t);
            float zCross = lerp(worldPos.z, lanternPos.z, t);
            float yCov = smoothstep(-8.0, 8.0, yCross) * (1.0 - smoothstep(552.0, 568.0, yCross));
            float zCov = smoothstep(-4.0, 12.0, zCross) * (1.0 - smoothstep(580.0, 596.0, zCross));
            vis *= 1.0 - yCov * zCov;
        }
    }

    if ((worldPos.z - 574.0) * (lanternPos.z - 574.0) < 0.0)
    {
        float t = (574.0 - worldPos.z) / (lanternPos.z - worldPos.z);
        float xCross = abs(lerp(worldPos.x, lanternPos.x, t));
        float yCross = lerp(worldPos.y, lanternPos.y, t);
        float wallXCov = 1.0 - smoothstep(316.0, 332.0, xCross);
        float wallYCov = smoothstep(-8.0, 8.0, yCross) * (1.0 - smoothstep(552.0, 568.0, yCross));
        float winXCov = 1.0 - smoothstep(120.0, 128.0, xCross);
        float winYCov = smoothstep(66.0, 74.0, yCross) * (1.0 - smoothstep(446.0, 454.0, yCross));
        float occ = saturate(wallXCov * wallYCov * (1.0 - 0.67 * winXCov * winYCov));
        vis *= 1.0 - occ;
    }

    return vis;
}

float GetLanternShadowTrim(float3 rayDirToLantern)
{
    return lerp(15.5, 29.0, saturate(abs(rayDirToLantern.y)));
}

float ComputeLanternAttenuation(float3 worldPos, float3 lanternPos, out float3 L, out float dist)
{
    float3 toLight = lanternPos - worldPos;
    float distSq = dot(toLight, toLight);
    if (distSq >= NightLanternRange * NightLanternRange || distSq < 144.0)
    {
        L = 0.0;
        dist = 0.0;

        return 0.0;
    }

    float wallVis = ComputeSanctuaryWallLanternVisibility(worldPos, lanternPos);
    if (wallVis <= 1e-4)
    {
        L = 0.0;
        dist = 0.0;

        return 0.0;
    }

    float invDist = rsqrt(distSq);
    dist = distSq * invDist;
    L = toLight * invDist;

    float rangeFade = saturate(1.0 - dist / NightLanternRange);
    float coreFade = saturate((dist - 12.0) / 8.0);
    float hoodFade = 1.0 - smoothstep(0.32, 0.68, -L.y);

    return (rangeFade * rangeFade) * coreFade * hoodFade * wallVis / (distSq + 1200.0);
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

    float diffuseSum = 0.0;
    for (uint i = 0u; i < NightLanternCount; i++)
    {
        float3 L;
        float dist;
        float atten = ComputeLanternAttenuation(worldPos, NightLanternPositions[i], L, dist);
        if (atten > 0.0)
        {
            float NdotL = saturate(dot(shadingNormal, L));
            diffuseSum += atten * NdotL;
        }
    }

    diffuseSum *= exteriorFactor;
    float3 lanternIrr = NightLanternFlux * (env.NightLightIntensity * diffuseSum * InvPI);
    float3 accentIrr = EvaluateNightAccentIrradiance(env, worldPos, shadingNormal) * InvPI;

    return diffuseAlbedo * (lanternIrr + accentIrr);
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

float EvaluateUnderwaterCaustics(float2 xz, float elapsedSeconds)
{
    float2 pA = xz * 0.095 + float2(elapsedSeconds * 0.24, elapsedSeconds * 0.16);
    float2 pB = xz * 0.115 + float2(-elapsedSeconds * 0.19, elapsedSeconds * 0.27);
    float2 pC = float2(xz.x * 0.075 - xz.y * 0.085, xz.x * 0.085 + xz.y * 0.075) +
                float2(elapsedSeconds * 0.15, -elapsedSeconds * 0.21);

    float wA = abs(sin(pA.x + sin(pA.y * 1.3 + elapsedSeconds * 0.9)));
    float wB = abs(sin(pB.y + cos(pB.x * 1.2 - elapsedSeconds * 1.1)));
    float wC = abs(cos(pC.x + sin(pC.y * 1.1 + elapsedSeconds * 0.7)));

    float net1 = pow(saturate(1.0 - min(wA, wB)), 4.5);
    float net2 = pow(saturate(1.0 - wC), 5.0);

    return saturate(net1 * 0.85 + net2 * 0.55);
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

    if (abs(waterPos.x) > 475.0 && abs(waterPos.x) < 780.0)
    {
        float2 pierXZ = float2(waterPos.x >= 0.0 ? 548.0 : -548.0, -690.0);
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
    if (abs(startPos.x) <= 475.0 || abs(startPos.x) >= 780.0)
    {
        return false;
    }

    float2 pierXZ = float2(startPos.x >= 0.0 ? 548.0 : -548.0, -690.0);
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
        float2 pierXZ = float2(cavityPos.x >= 0.0 ? 548.0 : -548.0, -690.0);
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
    else if (fullStoneDetail)
    {
        if (abs(cavityNormal.y) > 0.5)
        {
            float2 slabUv = cavityPos.xz * (1.0 / 36.0);
            int2 slabCell = int2(floor(slabUv));
            uint slabHash = PCGHash(uint(slabCell.x) * 73856093u ^ uint(slabCell.y) * 19349663u);
            float slabTone = lerp(0.88, 1.12, float(slabHash & 0xFFu) * (1.0 / 255.0));
            float vein = lerp(0.90, 1.12, FbmNoise2D(cavityPos.xz * 0.042));
            float2 slabEdge = abs(frac(slabUv) - 0.5);
            float slabGrout = max(smoothstep(0.472, 0.492, slabEdge.x), smoothstep(0.472, 0.492, slabEdge.y));

            float3 slabAlbedo = float3(0.145, 0.190, 0.198) * (slabTone * vein);
            float3 groutAlbedo = float3(0.072, 0.098, 0.106);
            basinAlbedo = lerp(slabAlbedo, groutAlbedo, slabGrout);

            float borderMask = smoothstep(14.2, 15.0, wallDist) * (1.0 - smoothstep(18.2, 19.0, wallDist));
            float3 borderStone = float3(0.29, 0.26, 0.19) * vein;
            basinAlbedo = lerp(basinAlbedo, borderStone, borderMask * (1.0 - slabGrout * 0.6));
            cavityAo = lerp(0.72, 1.0, smoothstep(0.0, 14.0, wallDist));

            if (abs(cavityPos.x) > 475.0 && abs(cavityPos.x) < 780.0)
            {
                float2 pierXZ = float2(cavityPos.x >= 0.0 ? 548.0 : -548.0, -690.0);
                float pierDist = max(length(cavityPos.xz - pierXZ) - OuterPoolFootRadius, 0.0);
                cavityAo *= lerp(0.58, 1.0, smoothstep(0.0, 14.0, pierDist));
            }
        }
        else
        {
            float along = abs(cavityNormal.x) > 0.5 ? cavityPos.z : cavityPos.x;
            float row = floor(depthBelow * 0.1);
            float stagger = (int(row) & 1) != 0 ? 24.0 : 0.0;
            float2 wallUv = float2((along + stagger) * (1.0 / 48.0), depthBelow * 0.1);
            int2 wallCell = int2(floor(wallUv));
            uint wallHash = PCGHash(uint(wallCell.x) * 73856093u ^ uint(wallCell.y) * 19349663u);
            float wallTone = lerp(0.90, 1.10, float(wallHash & 0xFFu) * (1.0 / 255.0));
            float2 wallEdge = abs(frac(wallUv) - 0.5);
            float wallGrout = max(smoothstep(0.470, 0.492, wallEdge.x), smoothstep(0.455, 0.488, wallEdge.y));

            float3 wallStone = float3(0.200, 0.235, 0.240) * wallTone;
            float3 wallMortar = float3(0.095, 0.125, 0.135);
            basinAlbedo = lerp(wallStone, wallMortar, wallGrout);
            cavityAo = lerp(0.65, 1.0, smoothstep(0.0, 6.0, depthBelow)) *
                       lerp(0.80, 1.0, smoothstep(0.0, 8.0, depthAboveFloor));
        }
    }
    else
    {
        basinAlbedo = abs(cavityNormal.y) > 0.5 ? float3(0.150, 0.195, 0.202) : float3(0.195, 0.230, 0.236);
        if (abs(cavityNormal.y) > 0.5)
        {
            float borderMask = smoothstep(14.2, 15.0, wallDist) * (1.0 - smoothstep(18.2, 19.0, wallDist));
            basinAlbedo = lerp(basinAlbedo, float3(0.28, 0.25, 0.19), borderMask);
            if (abs(cavityPos.x) > 475.0 && abs(cavityPos.x) < 780.0)
            {
                float2 pierXZ = float2(cavityPos.x >= 0.0 ? 548.0 : -548.0, -690.0);
                float pierDist = max(length(cavityPos.xz - pierXZ) - OuterPoolFootRadius, 0.0);
                cavityAo *= lerp(0.58, 1.0, smoothstep(0.0, 14.0, pierDist));
            }
        }
    }

    float caustics = EvaluateUnderwaterCaustics(cavityPos.xz, env.ElapsedSeconds);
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

    float sconcePower = (0.28 + 3.80 * env.NightLightIntensity) * (0.80 + 0.48 * caustics);
    float sunNdotL = saturate(dot(cavityNormal, env.KeyLightDirection));
    float3 sunDirect = env.KeyLightIrradiance * (sunVis * sunNdotL * InvPI * (0.78 + 1.55 * caustics));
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
