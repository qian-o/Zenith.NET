#pragma once

#include "Math.slang"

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

    if (abs(worldPos.x) > 336.0 || worldPos.z < -320.0 || worldPos.z > 760.0)
    {
        return false;
    }

    if (abs(worldPos.x) > 296.0 && worldPos.z > 6.0 && worldPos.z < 558.0 && worldPos.y >= -28.0)
    {
        return false;
    }

    return true;
}

float3 OffsetRayOrigin(float3 position, float3 geometricNormal, float3 direction)
{
    float signValue = dot(geometricNormal, direction) >= 0.0 ? 1.0 : -1.0;

    return position + geometricNormal * (RayOffset * signValue);
}

float ComputeBoundedRayMaxDistance(float3 origin, float3 direction, float maxDistance)
{
    float bounded = min(maxDistance, RayMaxDistance);
    if (direction.y > 1e-3 && origin.y < SceneRoofTopY)
    {
        bounded = min(bounded, (SceneRoofTopY - origin.y) / direction.y + 1.0);
    }

    return bounded;
}

bool TraceVisibilityRay(RaytracingAccelerationStructure scene, float3 origin, float3 direction, float maxDistance)
{
    float boundedMax = ComputeBoundedRayMaxDistance(origin, direction, maxDistance);
    if (boundedMax <= RayMinDistance + RayOffset)
    {
        return true;
    }

    RayDesc ray;
    ray.Origin = origin;
    ray.Direction = direction;
    ray.TMin = RayMinDistance;
    ray.TMax = boundedMax - RayOffset;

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
    ray.TMax = ComputeBoundedRayMaxDistance(origin, direction, RayMaxDistance);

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
