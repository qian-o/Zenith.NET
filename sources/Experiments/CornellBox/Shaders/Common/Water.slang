#pragma once

#include "Materials.slang"
#include "Sky.slang"

bool IsInOuterPoolColumn(float x)
{
    float ax = abs(x);

    return ax > 475.0 && ax < 780.0;
}

float2 GetOuterPoolPierCenter(float x)
{
    return float2(x >= 0.0 ? 548.0 : -548.0, -690.0);
}

void GetPoolBasinBounds(float2 xz, out float2 minXZ, out float2 maxXZ)
{
    float ax = abs(xz.x);
    if (ax < 200.0)
    {
        minXZ = float2(-138.0, -612.0);
        maxXZ = float2(138.0, -336.0);
    }
    else if (ax > 780.0)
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
    else if (ax > 475.0)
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

float IntersectAxisSlab(float coord, float dir, float minBound, float maxBound)
{
    if (dir > 1e-5)
    {
        return max((maxBound - coord) / dir, 0.0);
    }

    if (dir < -1e-5)
    {
        return max((minBound - coord) / dir, 0.0);
    }

    return 1e6;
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
    float tWallX = IntersectAxisSlab(waterPos.x, refrDir.x, minXZ.x, maxXZ.x);
    float tWallZ = IntersectAxisSlab(waterPos.z, refrDir.z, minXZ.y, maxXZ.y);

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

void SampleWaterWaveField(float2 xz, float elapsedSeconds, float pixelFootprint, float shoreCalm, bool computeHessian,
                          out float2 grad, out float3 hessian, out float unresolvedVar)
{
    static const float2 WaveDirs[6] = { float2(0.9820, 0.1889),  float2(-0.1881, 0.9821), float2(0.7584, 0.6518),
                                        float2(-0.6588, 0.7523), float2(0.3248, 0.9458),  float2(-0.9456, 0.3253) };

    static const float WaveK[6] = { 0.058, 0.076, 0.098, 0.127, 0.164, 0.210 };
    static const float WaveAmp[6] = { 0.48, 0.37, 0.27, 0.195, 0.135, 0.092 };
    static const float WaveSpeed[6] = { 1.50, -1.78, 2.10, -2.46, 2.86, -3.32 };
    static const float SolarBlur[6] = { 1.00, 0.92, 0.80, 0.65, 0.48, 0.30 };

    const float WarpScale = 0.0095;
    const float WarpAmp = 24.0;
    const float WarpGain = WarpScale * WarpAmp;
    float2 wFlow = float2(elapsedSeconds * 0.045, -elapsedSeconds * 0.036);
    float3 wX = QuinticNoiseValAndGrad2D(xz * WarpScale + wFlow);
    float3 wZ = QuinticNoiseValAndGrad2D(xz * WarpScale + float2(19.3, -11.7) - wFlow.yx);
    float2 p = xz + (float2(wX.x, wZ.x) - 0.5) * WarpAmp;

    float jxx = 1.0 + wX.y * WarpGain;
    float jxz = wX.z * WarpGain;
    float jzx = wZ.y * WarpGain;
    float jzz = 1.0 + wZ.z * WarpGain;

    grad = 0.0;
    hessian = 0.0;
    unresolvedVar = 0.0;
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
        float fade = saturate(1.0 - pixelFootprint * WaveK[i] * 0.26);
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

        float slopeAmp = WaveAmp[i] * WaveK[i];
        unresolvedVar += (0.5 * slopeAmp * slopeAmp) * (1.0 - fade * fade);

        prevSin = s;
        prevCos = c;
        prevGradPhi = gPhi;
    }

    float openWaveCalm = lerp(0.28, 1.0, shoreCalm);
    grad *= openWaveCalm;
    hessian *= openWaveCalm;
    unresolvedVar *= openWaveCalm * openWaveCalm;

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
        float weirZ;
        if (xz.y < -116.0)
        {
            weirZ = abs(xz.y + 830.0) < abs(xz.y + 270.0) ? -830.0 : -270.0;
        }
        else
        {
            weirZ = abs(xz.y - 38.0) < abs(xz.y - 698.0) ? 38.0 : 698.0;
        }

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

float3 EvaluateWaterNormal(float3 worldPos, float3 worldNormal, float elapsedSeconds, float pixelFootprint,
                           inout float roughness)
{
    float2 xz = worldPos.xz;
    float shoreCalm = ComputePoolShoreCalm(xz);
    float2 grad;
    float3 unusedHessian;
    float unresolvedVar;
    SampleWaterWaveField(xz, elapsedSeconds, pixelFootprint, shoreCalm, false, grad, unusedHessian, unresolvedVar);

    float capCalm = lerp(0.55, 1.0, shoreCalm);
    float capFadeA = saturate(1.0 - pixelFootprint * 0.075) * capCalm;
    if (capFadeA > 0.01)
    {
        grad += SampleRotatedNoiseGrad2D(xz, float2(0.8339, 0.5519), 0.062,
                                         float2(elapsedSeconds * 0.38, -elapsedSeconds * 0.29)) *
                (0.0110 * capFadeA);
    }

    float capFadeB = saturate(1.0 - pixelFootprint * 0.140) * capCalm;
    if (capFadeB > 0.01)
    {
        grad += SampleRotatedNoiseGrad2D(xz, float2(0.1994, 0.9799), 0.118,
                                         float2(-elapsedSeconds * 0.52, elapsedSeconds * 0.44) + float2(13.7, -9.3)) *
                (0.0075 * capFadeB);
    }

    float lostCapVar =
        (0.00018 * (1.0 - capFadeA * capFadeA) + 0.00009 * (1.0 - capFadeB * capFadeB)) * (capCalm * capCalm);
    roughness = clamp(sqrt(roughness * roughness + (unresolvedVar + lostCapVar) * 2.4), MinimumRoughness, 0.26);

    return normalize(worldNormal - float3(grad.x, 0.0, grad.y));
}

float3 EvaluateUnderwaterCaustics(float2 surfaceXZ, float depthBelow, float elapsedSeconds)
{
    float2 unusedGrad;
    float3 hessian;
    float unusedVar;
    SampleWaterWaveField(surfaceXZ, elapsedSeconds, 0.0, ComputePoolShoreCalm(surfaceXZ), true, unusedGrad, hessian,
                         unusedVar);

    float3 alpha = min(depthBelow * float3(1.50, 1.63, 1.78), float3(54.0));
    float3 det = max((1.0 + alpha * hessian.x) * (1.0 + alpha * hessian.y) - (alpha * hessian.z) * (alpha * hessian.z),
                     float3(0.34));
    float3 raw = 1.0 / det;
    raw = select(raw > 1.65, 1.65 + (raw - 1.65) / (1.0 + (raw - 1.65) * 0.65), raw);

    return clamp(raw, float3(0.48), float3(2.65));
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
    float beam = (0.35 + 0.65 * pow(saturate(dot(inwardXZ, horizDir)), 1.25)) * (0.45 + 0.55 * saturate(L.y + 0.45));
    float nDot = saturate(dot(surfaceNormal, L) * 0.72 + 0.28);
    float atten = beam * nDot / (1.0 + d2 * 0.0012);

    return float3(1.00, 0.85, 0.58) * exp(-float3(0.025, 0.0072, 0.0042) * d) * atten;
}

float3 EvaluatePoolBasinShading(SceneEnvironment env, float3 cavityPos, float3 cavityNormal, float2 minXZ, float2 maxXZ,
                                float tCavity, float sunVis, float ao, float3 ambientIrr, float3 extraIrr, bool hitPier,
                                bool fullStoneDetail, float3 refrDir = float3(0.0, -1.0, 0.0))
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
            float wetRim = lerp(0.74, 1.0, smoothstep(0.0, 3.2, depthBelow));
            basinAlbedo = float3(0.155, 0.198, 0.206) * lerp(0.88, 1.10, strata * 0.65 + grain * 0.35) * wetRim;
            cavityAo = lerp(0.66, 1.0, smoothstep(0.0, 7.0, depthBelow)) *
                       lerp(0.78, 1.0, smoothstep(0.0, 9.0, depthAboveFloor));
        }
        else
        {
            basinAlbedo = float3(0.155, 0.198, 0.206);
        }
    }

    float sunNdotL = saturate(dot(cavityNormal, env.KeyLightDirection));
    float3 sunUnder = refract(-env.KeyLightDirection, float3(0.0, 1.0, 0.0), 1.0 / 1.333);
    float3 causticScale = float3(1.0);
    if (fullStoneDetail && sunVis > 0.001 && sunNdotL > 0.0)
    {
        float2 sunEntryXZ = cavityPos.xz - sunUnder.xz * (depthBelow / max(-sunUnder.y, 0.28));
        float3 rawFlux = EvaluateUnderwaterCaustics(sunEntryXZ, depthBelow, env.ElapsedSeconds);
        float causticMask = (env.IsLunarDisk ? 0.35 : 1.0) * smoothstep(0.6, 5.5, depthBelow);
        causticScale = lerp(float3(1.0), rawFlux, causticMask);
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
            sconceRaw +=
                EvaluateUnderwaterSconce(cavityPos, cavityNormal, float3(minXZ.x + 2.2, sconceY, sz), float2(1.0, 0.0));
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
            sconceRaw +=
                EvaluateUnderwaterSconce(cavityPos, cavityNormal, float3(sx, sconceY, minXZ.y + 2.2), float2(0.0, 1.0));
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
    float scatterAmount = 1.0 - exp(-waterPath * 0.017);
    float sconceScatter = saturate((sconceRaw.r + sconceRaw.g) * (0.18 + 0.95 * env.NightLightIntensity));
    float phaseCos = saturate(dot(refrDir, -sunUnder));
    float forwardPhase = 1.0 + (phaseCos * phaseCos * phaseCos) * (0.85 * sunVis);
    float scatterDrive =
        saturate(env.KeyLightIrradiance.y * 0.048 * (0.30 + 0.70 * sunVis) * forwardPhase + sconceScatter * 0.28);

    return basinAlbedo * lightIrr * transmittance + float3(0.032, 0.132, 0.162) * (scatterAmount * scatterDrive);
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
        float rimMargin =
            min(min(entryPos.x - minXZ.x, maxXZ.x - entryPos.x), min(entryPos.z - minXZ.y, maxXZ.y - entryPos.z));
        float basinVis =
            smoothstep(-0.5, 3.5, rimMargin) * (IsOccludedByOuterPoolPier(cavityPos, entryPos) ? 0.0 : 1.0);
        effectiveSunVis = sunVis * basinVis;
    }

    return EvaluatePoolBasinShading(env, cavityPos, cavityNormal, minXZ, maxXZ, tCavity, effectiveSunVis, 1.0,
                                    ambientIrr, 0.0, hitPier, false, refrDir);
}
