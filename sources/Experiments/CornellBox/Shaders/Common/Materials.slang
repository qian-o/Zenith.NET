#pragma once

#include "Math.slang"

float3 ShadeMarbleVeins(float wave, float contrast, float3 baseAlbedo)
{
    float broadMist = pow(saturate(1.0 - wave), 3.5) * contrast;
    float primaryVein = pow(saturate(1.0 - wave), 13.0) * contrast;
    float secondaryVein = pow(saturate(1.0 - abs(wave - 0.34) * 11.0), 7.0) * contrast;
    float goldThread = pow(saturate(1.0 - abs(wave - 0.14) * 8.5), 9.0) * contrast;

    if (dot(baseAlbedo, float3(0.3333)) > 0.45)
    {
        float3 color = lerp(baseAlbedo, baseAlbedo * float3(0.84, 0.82, 0.79), broadMist * 0.34);
        color = lerp(color, float3(0.46, 0.43, 0.39), secondaryVein * 0.28);
        color = lerp(color, float3(0.32, 0.30, 0.28), primaryVein * 0.52);

        return lerp(color, float3(0.78, 0.58, 0.25), goldThread * 0.44);
    }

    float3 color = lerp(baseAlbedo, float3(0.42, 0.44, 0.48), secondaryVein * 0.26);
    color = lerp(color, float3(0.78, 0.77, 0.74), primaryVein * 0.54);

    return lerp(color, float3(0.82, 0.64, 0.29), goldThread * 0.40);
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
            float2(float(h & 0xFFu) * (1.0 / 255.0), float((h >> 8u) & 0xFFu) * (1.0 / 255.0)) * 5.3 + float2(1.3, 2.7);
        float veinContrast = saturate(1.0 - max(fwMean * 3.2, fwMax * 1.25));
        float3 lightTile = EvaluateMarbleColor(uv * 0.42 + tileShift, veinContrast * 0.45, material.Albedo);
        float3 darkTile = EvaluateMarbleColor(uv * 0.48 + tileShift + float2(2.8, -4.6), veinContrast * 0.42,
                                              float3(0.065, 0.070, 0.080));
        float3 brassSeam = float3(0.72, 0.55, 0.25);

        float2 w = clamp(filterWidth, 1e-4, 2.0);
        float2 checkerSlope = 2.0 * (abs(frac((uv - 0.5 * w) * 0.5) - 0.5) - abs(frac((uv + 0.5 * w) * 0.5) - 0.5)) / w;
        checkerSlope *= 1.0 - smoothstep(0.8, 1.6, w);
        float alt = saturate(0.5 - 0.5 * checkerSlope.x * checkerSlope.y);
        float seam = BoxFilterLinePulse(uv, w, 0.015);
        float grooveBorder = saturate(BoxFilterLinePulse(uv, w, 0.024) - seam);

        float3 tileColor = lerp(lightTile, darkTile, alt) * (1.0 - grooveBorder * 0.10);
        float tileRough = lerp(roughness, clamp(roughness * 0.72, MinimumRoughness, 1.0), alt) + grooveBorder * 0.06;
        albedo = lerp(tileColor, brassSeam, seam);
        roughness = lerp(clamp(tileRough, MinimumRoughness, 1.0), 0.15, seam);
    }
    else if (material.PatternType == PatternGrid)
    {
        int2 cell = int2(floor(uv));
        uint tileHash = PCGHash(uint(cell.x) * 73856093u ^ uint(cell.y) * 19349663u);
        float hashNorm = float(tileHash & 0xFFu) * (1.0 / 255.0);
        float tileTone = lerp(0.86, 1.08, hashNorm);
        float subtleGrain = lerp(0.95, 1.05, ValueNoise2D(uv * 4.5));
        float poreNoise = ValueNoise2D(uv * 9.5);
        float microPore = poreNoise * poreNoise * poreNoise;
        float tileRoughness = lerp(0.14, 0.30, float((tileHash >> 8u) & 0xFFu) * (1.0 / 255.0));
        float2 tile = abs(frac(uv) - 0.5);

        float detailFade = saturate(1.0 - max(fwMean * 2.0, fwMax * 1.15));
        float tone = lerp(0.97, tileTone * subtleGrain * (1.0 - microPore * 0.06), detailFade);
        float inset = max(smoothstep(0.39, 0.41, tile.x), smoothstep(0.39, 0.41, tile.y)) *
                      (1.0 - smoothstep(0.445, 0.465, max(tile.x, tile.y))) * detailFade;
        float grout = BoxFilterLinePulse(uv, filterWidth, 0.026);
        float baseTileRough = lerp(roughness, tileRoughness + microPore * 0.055, detailFade);
        float3 framedTile = lerp(material.Albedo * tone, material.Albedo * (tone * float3(1.045, 1.030, 0.995)), inset);
        albedo = lerp(framedTile, material.Albedo * 0.26, grout);
        roughness = lerp(clamp(baseTileRough - 0.025 * inset, MinimumRoughness, 1.0),
                         clamp(baseTileRough + 0.25, MinimumRoughness, 1.0), grout);
    }
    else if (material.PatternType == PatternStripes)
    {
        float fiber = FbmNoise2D(float2(uv.x * 6.0, uv.y * 0.55));
        float arch = sin(uv.y * 1.4) * 0.85;
        float rings = 0.5 + 0.5 * sin((uv.x * 3.5 + arch + fiber * 2.8) * PI);
        float pores = ValueNoise2D(float2(uv.x * 24.0, uv.y * 2.2));
        float detailScale = saturate(1.0 - filterWidth.x * 1.8);
        rings = lerp(0.5, rings, detailScale);
        float poreDark = lerp(1.0, lerp(0.93, 1.03, pores), detailScale);
        albedo = material.Albedo * lerp(0.74, 1.14, rings) * poreDark;
        roughness =
            clamp(roughness + ((1.0 - rings) * 0.065 + (1.0 - pores) * 0.035 * detailScale), MinimumRoughness, 1.0);
    }
    else if (material.PatternType == PatternMarble)
    {
        float contrast = saturate(1.0 - fwMean * 1.6);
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
            float detailFade = saturate(1.0 - fwMax * 0.35);
            float phi = atan2(objectPos.z, objectPos.x);
            float fluteCount = max(material.PatternScale, 12.0);
            float ridge = cos(phi * fluteCount);
            float groove = pow(saturate(0.5 - 0.5 * ridge), 0.80);
            float fillet = smoothstep(0.86, 0.98, ridge);
            float2 radialDir = objectPos.xz / max(rXZ, 1e-4);
            float grain = lerp(
                0.96, 1.04,
                ValueNoise2D(float2(radialDir.x * 11.0 - radialDir.y * 7.0, objectPos.y * 0.055 + radialDir.y * 5.0)));
            albedo = material.Albedo * lerp(1.02 + fillet * 0.03, 0.90, groove * yFade * detailFade) *
                     lerp(1.0, grain, detailFade);
            roughness =
                clamp(roughness + (groove * 0.055 - fillet * 0.025) * yFade * detailFade, MinimumRoughness, 1.0);
        }
    }
}

float2 ComputeMetalBrushUV(float3 objectPos, float3 objectNormal)
{
    float rXZ = length(objectPos.xz);
    if (rXZ > 3.5 && abs(objectNormal.y) < 0.82)
    {
        return float2(rXZ * atan2(objectPos.z, objectPos.x) * 0.055, objectPos.y * 0.055);
    }

    return TriplanarCoords(objectPos, objectNormal, 18.0);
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
        float2 uv = ComputeMetalBrushUV(objectPos, objectNormal);
        float patina = lerp(ValueNoise2D(uv * 2.2), FbmNoise2D(uv * 1.1) / 0.875, 0.5);
        float brush = ValueNoise2D(float2(uv.x * 14.0, uv.y * 1.6));
        albedo *= lerp(1.0, lerp(0.962, 1.035, patina * 0.75 + brush * 0.25), detailFade);
        roughness = clamp(roughness + (0.5 - patina * 0.7 - brush * 0.3) * 0.044 * detailFade, MinimumRoughness, 0.45);
    }
    else if (materialId == BrushedGoldMaterialId || materialId == PolishedCopperMaterialId ||
             materialId == CobaltMetalMaterialId)
    {
        float2 uv = ComputeMetalBrushUV(objectPos, objectNormal);
        float brush = ValueNoise2D(float2(uv.x * 18.0, uv.y * 1.6));
        albedo *= lerp(1.0, lerp(0.978, 1.022, brush), detailFade);
        roughness = clamp(roughness + (0.5 - brush) * 0.032 * detailFade, MinimumRoughness, 0.40);
    }
}

void EvaluateSecondaryMaterial(SceneMaterial material, float3 objectPos, float3 objectNormal, float coneWidth,
                               inout float3 albedo, inout float roughness)
{
    if (material.PatternType == PatternSolid)
    {
        return;
    }

    float2 uv = TriplanarCoords(objectPos, objectNormal, material.PatternScale);
    float fw = clamp(coneWidth / max(material.PatternScale, 0.001), 0.005, 1.5);
    float2 w = float2(fw, fw);

    if (material.PatternType == PatternChecker)
    {
        float2 checkerSlope = 2.0 * (abs(frac((uv - 0.5 * w) * 0.5) - 0.5) - abs(frac((uv + 0.5 * w) * 0.5) - 0.5)) / w;
        checkerSlope *= 1.0 - smoothstep(0.8, 1.6, w);
        float alt = saturate(0.5 - 0.5 * checkerSlope.x * checkerSlope.y);
        float seam = BoxFilterLinePulse(uv, w, 0.015);

        float3 lightTile = material.Albedo * 0.96;
        float3 darkTile = float3(0.085, 0.090, 0.100);
        float veinFade = 1.0 - smoothstep(0.08, 0.28, fw);
        if (veinFade > 0.01)
        {
            int2 cell = int2(floor(uv));
            uint h = PCGHash(uint(cell.x) * 73856093u ^ uint(cell.y) * 19349663u);
            float2 tileShift =
                float2(float(h & 0xFFu) * (1.0 / 255.0), float((h >> 8u) & 0xFFu) * (1.0 / 255.0)) * 5.3 +
                float2(1.3, 2.7);
            float2 mUv = uv * 0.45 + tileShift;
            float warp = ValueNoise2D(mUv * 1.35);
            float wave = abs(sin((mUv.x * 1.15 + mUv.y * 0.68 + warp * 1.55) * PI));
            lightTile = ShadeMarbleVeins(wave, veinFade * 0.44, material.Albedo);
            darkTile = ShadeMarbleVeins(abs(sin((mUv.x * 1.05 - mUv.y * 0.82 + warp * 1.45) * PI)), veinFade * 0.40,
                                        float3(0.068, 0.073, 0.083));
        }

        float3 tileColor = lerp(lightTile, darkTile, alt);
        float tileRough = lerp(roughness, clamp(roughness * 0.72, MinimumRoughness, 1.0), alt);
        albedo = lerp(tileColor, float3(0.72, 0.55, 0.25), seam);
        roughness = lerp(tileRough, 0.15, seam);
    }
    else if (material.PatternType == PatternGrid)
    {
        int2 cell = int2(floor(uv));
        uint tileHash = PCGHash(uint(cell.x) * 73856093u ^ uint(cell.y) * 19349663u);
        float tone = lerp(0.97, lerp(0.88, 1.06, float(tileHash & 0xFFu) * (1.0 / 255.0)), saturate(1.0 - fw * 1.8));
        float grout = BoxFilterLinePulse(uv, w, 0.026);
        albedo = lerp(material.Albedo * tone, material.Albedo * 0.28, grout);
        roughness = lerp(roughness, clamp(roughness + 0.22, MinimumRoughness, 1.0), grout);
    }
    else if (material.PatternType == PatternStripes)
    {
        float rings = lerp(0.5, 0.5 + 0.5 * sin(uv.x * 3.5 * PI), saturate(1.0 - fw * 1.8));
        albedo = material.Albedo * lerp(0.78, 1.10, rings);
    }
    else if (material.PatternType == PatternMarble)
    {
        float contrast = saturate(1.0 - fw * 1.8) * 0.72;
        if (contrast > 0.01)
        {
            float warp = ValueNoise2D(uv * 1.3);
            float wave = abs(sin((uv.x * 1.05 + uv.y * 0.72 + warp * 1.55) * PI));
            albedo = ShadeMarbleVeins(wave, contrast, material.Albedo);
        }
    }
    else if (material.PatternType == PatternFluted)
    {
        float rXZ = length(objectPos.xz);
        float yFade = smoothstep(68.0, 84.0, objectPos.y) * (1.0 - smoothstep(512.0, 526.0, objectPos.y));
        if (yFade > 0.001 && rXZ > 5.0)
        {
            float groove =
                saturate(0.5 - 0.5 * cos(atan2(objectPos.z, objectPos.x) * max(material.PatternScale, 12.0)));
            albedo = material.Albedo * lerp(1.01, 0.92, groove * yFade * saturate(1.0 - fw * 0.4));
        }
    }
}

float3 ApplyTangentNormalOffset(float3 worldNormal, float2 tangentOffset)
{
    float3 tangent;
    float3 bitangent;
    BuildOrthonormalBasis(worldNormal, tangent, bitangent);

    return normalize(worldNormal - (tangent * tangentOffset.x + bitangent * tangentOffset.y));
}

float3 EvaluateProceduralNormal(uint materialId, SceneMaterial material, float3 objectPos, float3 worldNormal,
                                float3 objectNormal, float detailFade, float pixelFootprint, inout float roughness)
{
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
            float fluteVar = (1.0 - detailFade) * (0.014 * yFade);
            roughness = clamp(sqrt(roughness * roughness + fluteVar), MinimumRoughness, 1.0);

            return normalize(worldNormal + tangent * slope);
        }

        return worldNormal;
    }

    if (material.PatternType == PatternGrid)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, material.PatternScale);
        int2 cell = int2(floor(uv));
        uint slabHash = PCGHash(uint(cell.x) * 73856093u ^ uint(cell.y) * 19349663u);
        float2 slabTilt =
            (float2(float(slabHash & 0xFFu), float((slabHash >> 8u) & 0xFFu)) * (1.0 / 255.0) - 0.5) * 0.012;
        float2 f = frac(uv) - 0.5;
        float2 d = abs(f);
        float2 plateau = 1.0 - smoothstep(0.456, 0.486, d);
        float bevelBandX = smoothstep(0.456, 0.472, d.x) * (1.0 - smoothstep(0.472, 0.488, d.x)) * plateau.y;
        float bevelBandY = smoothstep(0.456, 0.472, d.y) * (1.0 - smoothstep(0.472, 0.488, d.y)) * plateau.x;
        float2 grainGrad = QuinticNoiseValAndGrad2D(uv * 5.5).yz;
        float2 bump = float2(sign(f.x) * bevelBandX * 0.14 + grainGrad.x * 0.0065 + slabTilt.x,
                             sign(f.y) * bevelBandY * 0.14 + grainGrad.y * 0.0065 + slabTilt.y) *
                      detailFade;
        float bevelEnergy = (bevelBandX + bevelBandY) * 0.012 * saturate(pixelFootprint * 0.35) +
                            (1.0 - detailFade * detailFade) * 0.0004;
        roughness = clamp(sqrt(roughness * roughness + bevelEnergy), MinimumRoughness, 1.0);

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
        float tileBevelX = smoothstep(0.468, 0.479, d.x) * (1.0 - smoothstep(0.479, 0.487, d.x));
        float tileBevelY = smoothstep(0.468, 0.479, d.y) * (1.0 - smoothstep(0.479, 0.487, d.y));
        float inlayBevelX = smoothstep(0.483, 0.489, d.x) * (1.0 - smoothstep(0.489, 0.496, d.x));
        float inlayBevelY = smoothstep(0.483, 0.489, d.y) * (1.0 - smoothstep(0.489, 0.496, d.y));
        float2 bump = float2(sign(f.x) * (tileBevelX * 0.068 - inlayBevelX * 0.032),
                             sign(f.y) * (tileBevelY * 0.068 - inlayBevelY * 0.032)) *
                      detailFade;
        float bevelEnergy =
            (tileBevelX + tileBevelY + inlayBevelX + inlayBevelY) * 0.006 * saturate(pixelFootprint * 0.35);
        roughness = clamp(sqrt(roughness * roughness + bevelEnergy), MinimumRoughness, 1.0);

        if (abs(worldNormal.y) >= 0.75)
        {
            return normalize(worldNormal - float3(bump.x, 0.0, bump.y));
        }

        return ApplyTangentNormalOffset(worldNormal, bump);
    }

    if (material.PatternType == PatternStripes)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, material.PatternScale);
        float3 g = QuinticNoiseValAndGrad2D(float2(uv.x * 5.5 + sin(uv.y * 1.4) * 0.6, uv.y * 0.65));

        return ApplyTangentNormalOffset(worldNormal, float2(g.y * 0.044, g.z * 0.014) * detailFade);
    }

    if (material.PatternType == PatternMarble)
    {
        float2 uv = TriplanarCoords(objectPos, objectNormal, material.PatternScale);
        float3 g = QuinticNoiseValAndGrad2D(uv * 2.2);
        float3 gVein = QuinticNoiseValAndGrad2D(uv * 4.8 + g.x * 1.2);

        return ApplyTangentNormalOffset(worldNormal, (g.yz * 0.018 + gVein.yz * 0.008) * detailFade);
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
        float2 uv = ComputeMetalBrushUV(objectPos, objectNormal);
        float3 g = QuinticNoiseValAndGrad2D(float2(uv.x * 14.0, uv.y * 1.6));
        float brushVar = (1.0 - detailFade * detailFade) * 0.0012;
        roughness = clamp(sqrt(roughness * roughness + brushVar), MinimumRoughness, 0.45);

        return ApplyTangentNormalOffset(worldNormal, float2(g.y * 0.018, g.z * 0.005) * detailFade);
    }

    return worldNormal;
}

bool IsEmeraldCrystalZone(float3 worldPos)
{
    return (worldPos.x > 350.0 && worldPos.z < -200.0) || (worldPos.x < -750.0 && abs(worldPos.z + 116.0) < 120.0) ||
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

        float distancePrefilter = lerp(1.0, 0.42, smoothstep(2.0, 10.0, pixelFootprint));

        return coreTint * (material.Emission * env.NightLightIntensity * padProfile * distancePrefilter);
    }

    if (materialId == CofferLightMaterialId)
    {
        float3 coveTint = float3(1.00, 0.66, 0.30);
        float stripCoverage = max(1.7 / max(pixelFootprint, 1.7), 0.22);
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
        float stripCoverage = max(WarmAccentStripWidth / max(pixelFootprint, WarmAccentStripWidth), 0.16);
        float ceilingScale = worldPos.y > 500.0 ? 0.52 : 1.0;

        return float3(1.00, 0.68, 0.32) * (material.Emission * env.NightLightIntensity * stripCoverage * ceilingScale);
    }

    return material.Albedo * material.Emission;
}
