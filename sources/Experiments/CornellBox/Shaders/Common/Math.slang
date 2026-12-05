#pragma once

#include "Constants.slang"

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

float Pow5(float x)
{
    float x2 = x * x;

    return x2 * x2 * x;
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

float3 EvaluatePixelRayDirection(float2 pixel, float3 rayTopLeft, float3 rayStepX, float3 rayStepY)
{
    return normalize(rayTopLeft + pixel.x * rayStepX + pixel.y * rayStepY);
}

float ComputeLinearTangentDepthDiff(int2 samplePixel, float sampleDepth, float centerDepth, float3 centerNormal,
                                    float centerNdotR, float3 rayTopLeft, float3 rayStepX, float3 rayStepY)
{
    float3 sampleRayDir = EvaluatePixelRayDirection(float2(samplePixel), rayTopLeft, rayStepX, rayStepY);
    float planeDiff = abs(sampleDepth * dot(centerNormal, sampleRayDir) - centerDepth * centerNdotR);

    return max(planeDiff, abs(sampleDepth - centerDepth) * 0.12);
}

float VisibilitySmithGGX(float NdotV, float NdotL, float roughness)
{
    float a = max(roughness * roughness, 1e-4);
    float a2 = a * a;
    float visV = NdotL * sqrt(NdotV * NdotV * (1.0 - a2) + a2);
    float visL = NdotV * sqrt(NdotL * NdotL * (1.0 - a2) + a2);

    return 0.5 / max(visV + visL, 1e-5);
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

void BuildOrthonormalBasis(float3 n, out float3 tangent, out float3 bitangent)
{
    float3 helper = abs(n.x) > 0.99 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
    tangent = normalize(cross(helper, n));
    bitangent = cross(n, tangent);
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
    float3 tileOffset =
        float3(float(tileHash & 0x3FFu), float((tileHash >> 10u) & 0x3FFu), float((tileHash >> 20u) & 0x3FFu)) *
        (1.0 / 1024.0);
    float h = float(hilbert);
    float frame = float(frameIndex & 1023u);

    return frac(tileOffset + float3(0.8191725134, 0.6710436067, 0.5497004779) * h +
                float3(0.7548776662, 0.5698402910, 0.6180339887) * frame);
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
