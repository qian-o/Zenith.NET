using System.Numerics;

namespace CornellBox.Models;

internal static class CornellBoxGeometry
{
    public const int DynamicInstanceCount = 19;

    private const byte OpaqueRayMask = 0x01;
    private const byte RefractiveRayMask = 0x02;
    private const MaterialId NoMaterialOverride = (MaterialId)uint.MaxValue;
    private const int DynamicTrefoilSlot = 0;
    private const int DynamicRingOuterSlot = 1;
    private const int DynamicRingMiddleSlot = 2;
    private const int DynamicRingInnerSlot = 3;
    private const int DynamicFloorOrbSlot = 4;
    private const int FirstPendulumSlot = 5;
    private const int PendulumCount = 5;
    private const int DynamicLeftSculptureSlot = FirstPendulumSlot + PendulumCount;
    private const int FirstAstrolabeOuterSlot = DynamicLeftSculptureSlot + 1;
    private const int FirstAstrolabeMiddleSlot = FirstAstrolabeOuterSlot + 2;
    private const int FirstAstrolabeInnerSlot = FirstAstrolabeMiddleSlot + 2;
    private const int FirstAstrolabeCrystalSlot = FirstAstrolabeInnerSlot + 2;

    public static void CreateScene(out SceneVertex[] vertices,
                                   out uint[] indices,
                                   out (uint FirstIndex, uint IndexCount, uint VertexBound)[] meshes,
                                   out (int MeshIndex, Matrix4x4 Transform, bool IsDynamic, MaterialId MaterialOverride, byte VisibilityMask)[] placements,
                                   out int firstDynamicSlot,
                                   out SceneMaterial[] materials)
    {
        MeshBuilder builder = new();

        AddSculptedUrn(builder, Vector3.Zero, 1.0f, MaterialId.PolishedCopper);
        int sculptedUrnMesh = builder.CommitMesh();

        AddClassicalColumn(builder, Vector3.Zero);
        int classicalColumnMesh = builder.CommitMesh();

        AddClassicalLantern(builder, Vector3.Zero);
        int classicalLanternMesh = builder.CommitMesh();

        AddCourtyardBench(builder, Vector3.Zero);
        int courtyardBenchMesh = builder.CommitMesh();

        AddBalustradePier(builder, Vector3.Zero, 28.0f);
        int balustradePierMesh = builder.CommitMesh();

        AddTurnedPedestal(builder, Vector3.Zero, 28.0f, 42.0f);
        AddOrbCradle(builder, new(0.0f, 42.0f, 0.0f), 18.0f);
        int poolPedestalMesh = builder.CommitMesh();

        AddTurnedPedestal(builder, Vector3.Zero, 46.0f, 96.0f);
        int courtyardPedestalMesh = builder.CommitMesh();

        AddTurnedPedestal(builder, Vector3.Zero, 46.0f, 96.0f);
        AddOrbCradle(builder, new(0.0f, 96.0f, 0.0f), 29.0f);
        int courtyardOrbPedestalMesh = builder.CommitMesh();

        AddTurnedPedestal(builder, Vector3.Zero, 46.0f, 102.0f);
        int galleryPedestalMesh = builder.CommitMesh();

        AddTurnedPedestal(builder, Vector3.Zero, 52.0f, 96.0f);
        AddOrbCradle(builder, new(0.0f, 96.0f, 0.0f), 32.0f);
        int northCenterPedestalMesh = builder.CommitMesh();

        builder.AddSphere(Vector3.Zero, 48.0f, MaterialId.ClearGlass, 52, 26);
        int glassSphereMesh = builder.CommitMesh();

        builder.AddTorusKnot(2, 3, 27.0f, 11.5f, 6.2f, MaterialId.BrushedGold, 144, 20);
        int trefoilKnotMesh = builder.CommitMesh();

        builder.AddTorus(82.0f, 3.0f, MaterialId.ChromeMirror, 68, 16);
        int outerRingMesh = builder.CommitMesh();

        builder.AddTorus(69.0f, 2.6f, MaterialId.PolishedCopper, 64, 14);
        int middleRingMesh = builder.CommitMesh();

        builder.AddTorus(56.0f, 2.4f, MaterialId.CobaltMetal, 60, 14);
        int innerRingMesh = builder.CommitMesh();

        builder.AddSphere(Vector3.Zero, 32.0f, MaterialId.ChromeMirror, 44, 22);
        int mirrorOrbMesh = builder.CommitMesh();

        builder.AddSphere(Vector3.Zero, 6.8f, MaterialId.BrushedGold, 20, 12);
        builder.AddLathe(new(0.0f, -165.0f, 0.0f), [new(1.8f, 0.0f), new(1.8f, 159.0f)], MaterialId.DarkBronze, 16, hasBottomCap: false, hasTopCap: false);
        builder.AddSphere(new(0.0f, -180.0f, 0.0f), 16.5f, MaterialId.BrushedGold, 36, 18);
        int pendulumMesh = builder.CommitMesh();

        builder.AddTorusKnot(2, 3, 26.0f, 11.0f, 6.2f, MaterialId.RubyLacquer, 128, 18);
        int rubyKnotMesh = builder.CommitMesh();

        AddTurnedPedestal(builder, Vector3.Zero, 38.0f, 52.0f);
        builder.AddLathe(Vector3.Zero, [new(18.0f, 52.0f), new(15.5f, 54.2f), new(10.0f, 57.5f), new(9.2f, 60.5f)], MaterialId.DarkBronze, 32, hasBottomCap: false, hasTopCap: false);
        builder.AddLathe(Vector3.Zero, [new(11.8f, 55.0f), new(16.2f, 56.4f), new(9.6f, 57.8f)], MaterialId.BrushedGold, 32, hasBottomCap: false, hasTopCap: false);
        builder.AddLathe(Vector3.Zero, [new(9.2f, 60.5f), new(14.2f, 63.4f), new(11.2f, 63.6f), new(6.4f, 66.4f), new(3.4f, 69.6f), new(5.2f, 70.6f), new(0.0f, 69.2f)], MaterialId.BrushedGold, 32, hasBottomCap: false, hasTopCap: false);
        int astrolabeStandMesh = builder.CommitMesh();

        builder.AddTorus(53.0f, 2.6f, MaterialId.BrushedGold, 64, 16);
        int astrolabeOuterRingMesh = builder.CommitMesh();

        builder.AddTorus(43.0f, 2.2f, MaterialId.ChromeMirror, 60, 14);
        int astrolabeMiddleRingMesh = builder.CommitMesh();

        builder.AddTorus(33.5f, 2.0f, MaterialId.PolishedCopper, 56, 14);
        int astrolabeInnerRingMesh = builder.CommitMesh();

        builder.AddDiscCap(new(0.0f, -21.5f, 0.0f), 9.0f, -Vector3.UnitY, 8, MaterialId.ClearGlass);
        AddFacetedFrustum(builder, 8, new(9.0f, -21.5f), new(20.5f, -8.0f), MaterialId.ClearGlass);
        AddFacetedFrustum(builder, 8, new(20.5f, -8.0f), new(20.5f, 8.0f), MaterialId.ClearGlass);
        AddFacetedFrustum(builder, 8, new(20.5f, 8.0f), new(9.0f, 21.5f), MaterialId.ClearGlass);
        builder.AddDiscCap(new(0.0f, 21.5f, 0.0f), 9.0f, Vector3.UnitY, 8, MaterialId.ClearGlass);
        int opticalCrystalMesh = builder.CommitMesh();

        AddTurnedPedestal(builder, Vector3.Zero, 34.0f, 52.0f);
        builder.AddLathe(Vector3.Zero, [new(31.5f, 52.0f), new(32.5f, 53.0f), new(28.5f, 54.4f), new(26.5f, 56.2f), new(24.5f, 56.2f), new(22.5f, 54.2f), new(0.0f, 54.2f)], MaterialId.BrushedGold, 40, hasBottomCap: false, hasTopCap: false);
        for (int i = 0; i < 4; i++)
        {
            float angle = (i * MathF.PI * 0.5f) + (MathF.PI * 0.25f);
            Vector3 start = new(MathF.Cos(angle) * 25.2f, 55.6f, MathF.Sin(angle) * 25.2f);
            Vector3 end = new(MathF.Cos(angle) * 28.5f, 67.6f, MathF.Sin(angle) * 28.5f);
            builder.AddTaperedRod(start, end, 0.85f, 0.70f, MaterialId.DarkBronze, 12);
        }

        builder.AddTorus(new(0.0f, 68.0f, 0.0f), Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI * 0.5f), 28.5f, 1.15f, MaterialId.BrushedGold, 48, 12);
        int prismPedestalMesh = builder.CommitMesh();

        builder.AddDiscCap(Vector3.Zero, 18.0f, -Vector3.UnitY, 8, MaterialId.ClearGlass);
        AddFacetedFrustum(builder, 8, new(18.0f, 0.0f), new(21.2f, 7.0f), MaterialId.ClearGlass);
        AddFacetedFrustum(builder, 8, new(21.2f, 7.0f), new(18.0f, 66.0f), MaterialId.ClearGlass);
        AddFacetedFrustum(builder, 8, new(18.0f, 66.0f), new(13.2f, 78.0f), MaterialId.ClearGlass);
        AddFacetedFrustum(builder, 8, new(13.2f, 78.0f), new(7.2f, 88.0f), MaterialId.ClearGlass);
        builder.AddDiscCap(new(0.0f, 88.0f, 0.0f), 7.2f, Vector3.UnitY, 8, MaterialId.ClearGlass);
        int opticalPrismMesh = builder.CommitMesh();

        BuildSanctuaryShell(builder);
        BuildSanctuaryStaticExhibits(builder);
        int sanctuaryMesh = builder.CommitMesh();

        BuildCourtyardGroundAndPools(builder);
        int courtyardGroundMesh = builder.CommitMesh();

        const float PierHalfSize = 28.0f;
        ReadOnlySpan<float> northPiersX = [-1180.0f, -710.0f, -240.0f, 240.0f, 710.0f, 1180.0f];
        for (int i = 0; i < northPiersX.Length - 1; i++)
        {
            AddBalustradeSpan(builder, 1040.0f, northPiersX[i] + PierHalfSize, northPiersX[i + 1] - PierHalfSize, alongX: true);
        }

        int northPerimeterMesh = builder.CommitMesh();

        ReadOnlySpan<float> sidePiersZ = [-1190.0f, -816.0f, -416.0f, -116.0f, 184.0f, 584.0f, 1040.0f];
        for (int i = 0; i < sidePiersZ.Length - 1; i++)
        {
            AddBalustradeSpan(builder, -1180.0f, sidePiersZ[i] + PierHalfSize, sidePiersZ[i + 1] - PierHalfSize, alongX: false);
        }

        int westPerimeterMesh = builder.CommitMesh();

        for (int i = 0; i < sidePiersZ.Length - 1; i++)
        {
            AddBalustradeSpan(builder, 1180.0f, sidePiersZ[i] + PierHalfSize, sidePiersZ[i + 1] - PierHalfSize, alongX: false);
        }

        int eastPerimeterMesh = builder.CommitMesh();

        BuildSouthPerimeterAndPortico(builder);
        int southPerimeterMesh = builder.CommitMesh();

        BuildColonnadeRoof(builder, 720.0f, 499.0f);
        int rightColonnadeRoofMesh = builder.CommitMesh();

        BuildColonnadeRoof(builder, -720.0f, -499.0f);
        int leftColonnadeRoofMesh = builder.CommitMesh();

        AddGalleryDeck(builder, 548.0f);
        AddTurnedPedestal(builder, new(548.0f, -15.0f, 185.0f), 48.0f, 92.0f);
        builder.AddLathe(new(548.0f, 77.0f, 185.0f), [new(24.0f, 0.0f), new(26.0f, 3.5f), new(18.0f, 6.0f), new(0.0f, 3.5f)], MaterialId.BrushedGold, 36, hasBottomCap: false, hasTopCap: false);
        AddTurnedPedestal(builder, new(548.0f, -15.0f, 425.0f), 44.0f, 98.0f);
        int rightGalleryMesh = builder.CommitMesh();

        AddGalleryDeck(builder, -548.0f);
        builder.AddRoundedBox(new(-548.0f, -2.0f, 80.0f), new(68.0f, 13.0f, 142.0f), 3.0f, 0.0f, MaterialId.NeroMarble);

        foreach (float postX in (ReadOnlySpan<float>)[-600.0f, -496.0f])
        {
            foreach (float postZ in (ReadOnlySpan<float>)[-44.0f, 204.0f])
            {
                builder.AddRoundedBox(new(postX, 12.2f, postZ), new(9.8f, 1.2f, 9.8f), 0.45f, 0.0f, MaterialId.NeroMarble);
                builder.AddRoundedBox(new(postX, 13.85f, postZ), new(9.1f, 0.45f, 9.1f), 0.2f, 0.0f, MaterialId.BrushedGold);
                builder.AddRoundedBox(new(postX, 139.0f, postZ), new(8.0f, 128.0f, 8.0f), 2.0f, 0.0f, MaterialId.DarkBronze);
                builder.AddRoundedBox(new(postX, 266.35f, postZ), new(9.1f, 0.65f, 9.1f), 0.25f, 0.0f, MaterialId.BrushedGold);
            }
        }

        builder.AddRoundedBox(new(-548.0f, 274.0f, -44.0f), new(62.0f, 7.0f, 9.5f), 2.0f, 0.0f, MaterialId.DarkBronze);
        builder.AddRoundedBox(new(-548.0f, 274.0f, 204.0f), new(62.0f, 7.0f, 9.5f), 2.0f, 0.0f, MaterialId.DarkBronze);
        builder.AddRoundedBox(new(-600.0f, 274.0f, 80.0f), new(4.5f, 4.5f, 114.5f), 1.4f, 0.0f, MaterialId.DarkBronze);
        builder.AddRoundedBox(new(-496.0f, 274.0f, 80.0f), new(4.5f, 4.5f, 114.5f), 1.4f, 0.0f, MaterialId.DarkBronze);
        builder.AddRoundedBox(new(-548.0f, 274.0f, 80.0f), new(4.2f, 4.2f, 114.5f), 1.5f, 0.0f, MaterialId.BrushedGold);
        int leftGalleryMesh = builder.CommitMesh();

        (vertices, indices, meshes) = builder.ToArrays();

        List<(int MeshIndex, Matrix4x4 Transform, bool IsDynamic, MaterialId MaterialOverride, byte VisibilityMask)> placementList = [with(112)];

        placementList.Add((sanctuaryMesh, Matrix4x4.Identity, false, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((courtyardGroundMesh, Matrix4x4.Identity, false, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((northPerimeterMesh, Matrix4x4.Identity, false, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((westPerimeterMesh, Matrix4x4.Identity, false, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((eastPerimeterMesh, Matrix4x4.Identity, false, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((southPerimeterMesh, Matrix4x4.Identity, false, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((rightColonnadeRoofMesh, Matrix4x4.Identity, false, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((leftColonnadeRoofMesh, Matrix4x4.Identity, false, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((rightGalleryMesh, Matrix4x4.Identity, false, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((leftGalleryMesh, Matrix4x4.Identity, false, NoMaterialOverride, OpaqueRayMask));

        placementList.Add((glassSphereMesh, Matrix4x4.CreateTranslation(-168.0f, 190.0f, 195.0f), false, NoMaterialOverride, RefractiveRayMask));

        placementList.Add((sculptedUrnMesh, Matrix4x4.CreateScale(1.10f) * Matrix4x4.CreateTranslation(-548.0f, 87.2f, 425.0f), false, MaterialId.EmeraldGlass, RefractiveRayMask));
        placementList.Add((sculptedUrnMesh, Matrix4x4.CreateScale(1.04f) * Matrix4x4.CreateTranslation(965.0f, 69.0f, -950.0f), false, MaterialId.PolishedCopper, OpaqueRayMask));
        placementList.Add((sculptedUrnMesh, Matrix4x4.CreateScale(1.04f) * Matrix4x4.CreateTranslation(-965.0f, 69.0f, -950.0f), false, MaterialId.SapphireLacquer, OpaqueRayMask));
        placementList.Add((sculptedUrnMesh, Matrix4x4.CreateScale(1.10f) * Matrix4x4.CreateTranslation(548.0f, 87.0f, -55.0f), false, MaterialId.SapphireLacquer, OpaqueRayMask));
        placementList.Add((sculptedUrnMesh, Matrix4x4.CreateScale(1.02f) * Matrix4x4.CreateTranslation(548.0f, 83.0f, 425.0f), false, MaterialId.PolishedCopper, OpaqueRayMask));

        foreach (float columnX in (ReadOnlySpan<float>)[-390.0f, -155.0f, 155.0f, 390.0f])
        {
            placementList.Add((classicalColumnMesh, Matrix4x4.CreateTranslation(columnX, -27.0f, -1190.0f), false, NoMaterialOverride, OpaqueRayMask));
        }

        for (int i = 0; i < 4; i++)
        {
            float z = -16.0f + (i * 200.0f);
            placementList.Add((classicalColumnMesh, Matrix4x4.CreateTranslation(720.0f, -27.0f, z), false, NoMaterialOverride, OpaqueRayMask));
            placementList.Add((classicalColumnMesh, Matrix4x4.CreateTranslation(-720.0f, -27.0f, z), false, NoMaterialOverride, OpaqueRayMask));
        }

        foreach (float pierX in (ReadOnlySpan<float>)[-1180.0f, -710.0f, -240.0f, 240.0f, 710.0f, 1180.0f])
        {
            placementList.Add((balustradePierMesh, Matrix4x4.CreateTranslation(pierX, -27.0f, 1040.0f), false, NoMaterialOverride, OpaqueRayMask));
        }

        foreach (float sign in (ReadOnlySpan<float>)[1.0f, -1.0f])
        {
            float xWall = sign * 1180.0f;
            foreach (float pierZ in (ReadOnlySpan<float>)[-1190.0f, -816.0f, -416.0f, -116.0f, 184.0f, 584.0f])
            {
                placementList.Add((balustradePierMesh, Matrix4x4.CreateTranslation(xWall, -27.0f, pierZ), false, NoMaterialOverride, OpaqueRayMask));
            }

            placementList.Add((balustradePierMesh, Matrix4x4.CreateTranslation(sign * 530.0f, -27.0f, -1190.0f), false, NoMaterialOverride, OpaqueRayMask));
            placementList.Add((balustradePierMesh, Matrix4x4.CreateTranslation(sign * 855.0f, -27.0f, -1190.0f), false, NoMaterialOverride, OpaqueRayMask));
        }

        foreach (float sign in (ReadOnlySpan<float>)[1.0f, -1.0f])
        {
            float x = sign * 548.0f;
            placementList.Add((poolPedestalMesh, Matrix4x4.CreateTranslation(x, -27.0f, -690.0f), false, NoMaterialOverride, OpaqueRayMask));
            placementList.Add((prismPedestalMesh, Matrix4x4.CreateTranslation(x, -18.6f, -364.0f), false, NoMaterialOverride, OpaqueRayMask));
            placementList.Add((courtyardBenchMesh, Matrix4x4.CreateRotationY(MathF.PI * 0.5f) * Matrix4x4.CreateTranslation(x, -27.0f, 860.0f), false, NoMaterialOverride, OpaqueRayMask));

            float promenadeX = sign * 965.0f;
            placementList.Add((courtyardPedestalMesh, Matrix4x4.CreateTranslation(promenadeX, -27.0f, -950.0f), false, NoMaterialOverride, OpaqueRayMask));
            placementList.Add((astrolabeStandMesh, Matrix4x4.CreateTranslation(promenadeX, -17.6f, -116.0f), false, NoMaterialOverride, OpaqueRayMask));
            placementList.Add((courtyardOrbPedestalMesh, Matrix4x4.CreateTranslation(promenadeX, -27.0f, 845.0f), false, NoMaterialOverride, OpaqueRayMask));

            float benchX = sign * 1068.0f;
            foreach (float benchZ in (ReadOnlySpan<float>)[-550.0f, 210.0f, 526.0f])
            {
                placementList.Add((courtyardBenchMesh, Matrix4x4.CreateTranslation(benchX, -27.0f, benchZ), false, NoMaterialOverride, OpaqueRayMask));
            }
        }

        placementList.Add((opticalPrismMesh, Matrix4x4.CreateRotationY(0.32f) * Matrix4x4.CreateTranslation(548.0f, 35.8f, -364.0f), false, MaterialId.EmeraldGlass, RefractiveRayMask));
        placementList.Add((opticalPrismMesh, Matrix4x4.CreateRotationY(-0.32f) * Matrix4x4.CreateTranslation(-548.0f, 35.8f, -364.0f), false, MaterialId.ClearGlass, RefractiveRayMask));

        placementList.Add((galleryPedestalMesh, Matrix4x4.CreateTranslation(548.0f, -15.0f, -55.0f), false, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((galleryPedestalMesh, Matrix4x4.CreateTranslation(-548.0f, -15.0f, 425.0f), false, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((northCenterPedestalMesh, Matrix4x4.CreateTranslation(0.0f, -27.0f, 815.0f), false, NoMaterialOverride, OpaqueRayMask));

        placementList.Add((mirrorOrbMesh, Matrix4x4.CreateScale(18.0f / 32.0f) * Matrix4x4.CreateTranslation(548.0f, 34.4f, -690.0f), false, MaterialId.BrushedGold, OpaqueRayMask));
        placementList.Add((mirrorOrbMesh, Matrix4x4.CreateScale(18.0f / 32.0f) * Matrix4x4.CreateTranslation(-548.0f, 34.4f, -690.0f), false, MaterialId.PolishedCopper, OpaqueRayMask));
        placementList.Add((mirrorOrbMesh, Matrix4x4.CreateScale(29.0f / 32.0f) * Matrix4x4.CreateTranslation(965.0f, 100.25f, 845.0f), false, MaterialId.BrushedGold, OpaqueRayMask));
        placementList.Add((mirrorOrbMesh, Matrix4x4.CreateScale(29.0f / 32.0f) * Matrix4x4.CreateTranslation(-965.0f, 100.25f, 845.0f), false, MaterialId.ChromeMirror, OpaqueRayMask));
        placementList.Add((mirrorOrbMesh, Matrix4x4.CreateTranslation(0.0f, 103.5f, 815.0f), false, MaterialId.PolishedCopper, OpaqueRayMask));

        foreach (float sign in (ReadOnlySpan<float>)[1.0f, -1.0f])
        {
            placementList.Add((classicalLanternMesh, Matrix4x4.CreateTranslation(sign * 308.0f, -27.0f, -162.0f), false, NoMaterialOverride, OpaqueRayMask));
            placementList.Add((classicalLanternMesh, Matrix4x4.CreateTranslation(sign * 862.0f, -27.0f, 284.0f), false, NoMaterialOverride, OpaqueRayMask));
            placementList.Add((classicalLanternMesh, Matrix4x4.CreateTranslation(sign * 390.0f, -27.0f, -890.0f), false, NoMaterialOverride, OpaqueRayMask));
            placementList.Add((classicalLanternMesh, Matrix4x4.CreateTranslation(sign * 380.0f, -27.0f, 790.0f), false, NoMaterialOverride, OpaqueRayMask));
        }

        placementList.Sort(static (a, b) => a.MeshIndex.CompareTo(b.MeshIndex));

        firstDynamicSlot = placementList.Count;

        placementList.Add((trefoilKnotMesh, Matrix4x4.Identity, true, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((outerRingMesh, Matrix4x4.Identity, true, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((middleRingMesh, Matrix4x4.Identity, true, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((innerRingMesh, Matrix4x4.Identity, true, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((mirrorOrbMesh, Matrix4x4.Identity, true, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((pendulumMesh, Matrix4x4.Identity, true, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((pendulumMesh, Matrix4x4.Identity, true, MaterialId.ChromeMirror, OpaqueRayMask));
        placementList.Add((pendulumMesh, Matrix4x4.Identity, true, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((pendulumMesh, Matrix4x4.Identity, true, MaterialId.ChromeMirror, OpaqueRayMask));
        placementList.Add((pendulumMesh, Matrix4x4.Identity, true, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((rubyKnotMesh, Matrix4x4.Identity, true, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((astrolabeOuterRingMesh, Matrix4x4.Identity, true, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((astrolabeOuterRingMesh, Matrix4x4.Identity, true, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((astrolabeMiddleRingMesh, Matrix4x4.Identity, true, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((astrolabeMiddleRingMesh, Matrix4x4.Identity, true, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((astrolabeInnerRingMesh, Matrix4x4.Identity, true, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((astrolabeInnerRingMesh, Matrix4x4.Identity, true, NoMaterialOverride, OpaqueRayMask));
        placementList.Add((opticalCrystalMesh, Matrix4x4.Identity, true, MaterialId.ClearGlass, RefractiveRayMask));
        placementList.Add((opticalCrystalMesh, Matrix4x4.Identity, true, MaterialId.EmeraldGlass, RefractiveRayMask));

        placements = [.. placementList];
        materials =
        [
            SceneMaterial.Coated(new(0.82f, 0.79f, 0.73f), 0.16f, 0.90f, 0.04f, MaterialPattern.Checker, 58.0f),
            SceneMaterial.Coated(new(0.76f, 0.72f, 0.66f), 0.48f, 0.24f, 0.16f),
            SceneMaterial.Coated(new(0.68f, 0.058f, 0.052f), 0.42f, 0.30f, 0.095f),
            SceneMaterial.Coated(new(0.085f, 0.45f, 0.115f), 0.42f, 0.30f, 0.095f),
            SceneMaterial.Metal(new(0.40f, 0.28f, 0.18f), 0.15f),
            SceneMaterial.Coated(new(0.40f, 0.22f, 0.10f), 0.36f, 0.48f, 0.11f, MaterialPattern.Stripes, 38.0f),
            SceneMaterial.Metal(new(0.98f, 0.78f, 0.35f), 0.12f),
            SceneMaterial.Metal(new(0.96f, 0.97f, 0.98f), 0.035f),
            SceneMaterial.Metal(new(0.96f, 0.56f, 0.40f), 0.11f),
            SceneMaterial.Metal(new(0.18f, 0.40f, 0.92f), 0.12f),
            SceneMaterial.Coated(new(0.62f, 0.025f, 0.045f), 0.20f, 1.0f, 0.035f) with { Metallic = 0.30f },
            SceneMaterial.Coated(new(0.032f, 0.10f, 0.44f), 0.18f, 1.0f, 0.035f),
            SceneMaterial.Glass(new(0.96f, 0.99f, 1.00f), 1.52f, 0.02f),
            SceneMaterial.Glass(new(0.38f, 0.92f, 0.66f), 1.50f, 0.025f),
            SceneMaterial.Emissive(new(1.00f, 0.91f, 0.76f), 36.0f),
            SceneMaterial.Coated(new(0.048f, 0.052f, 0.060f), 0.16f, 0.92f, 0.038f, MaterialPattern.Marble, 68.0f),
            SceneMaterial.Coated(new(0.83f, 0.79f, 0.72f), 0.18f, 0.90f, 0.042f, MaterialPattern.Marble, 84.0f),
            SceneMaterial.Coated(new(0.52f, 0.49f, 0.44f), 0.28f, 0.40f, 0.12f, MaterialPattern.Grid, 128.0f),
            SceneMaterial.Coated(new(0.73f, 0.68f, 0.59f), 0.44f, 0.22f, 0.16f),
            SceneMaterial.Matte(new(0.018f, 0.055f, 0.068f), 0.068f) with { Ior = 1.333f },
            SceneMaterial.Coated(new(0.94f, 0.91f, 0.84f), 0.22f, 0.88f, 0.045f) with { Emission = 78.0f },
            SceneMaterial.Coated(new(0.16f, 0.14f, 0.12f), 0.20f, 0.75f, 0.06f) with { Emission = 34.0f },
            SceneMaterial.Coated(new(0.76f, 0.71f, 0.63f), 0.34f, 0.26f, 0.15f, MaterialPattern.Fluted, 20.0f)
        ];
    }

    public static void WriteTransforms(float elapsedSeconds, Span<Matrix4x4> dynamicTransforms)
    {
        float armillaryBob = 4.0f * MathF.Sin(elapsedSeconds * 1.10f);
        Matrix4x4 ringTranslation = Matrix4x4.CreateTranslation(new(0.0f, 250.0f + armillaryBob, 305.0f));

        dynamicTransforms[DynamicTrefoilSlot] = Matrix4x4.CreateRotationX(0.30f * MathF.Sin(elapsedSeconds * 0.72f)) * Matrix4x4.CreateRotationY(elapsedSeconds * 0.85f) * ringTranslation;

        Matrix4x4 outerRotation = Matrix4x4.CreateRotationY(elapsedSeconds * 0.62f) * Matrix4x4.CreateRotationZ(0.22f);
        Matrix4x4 middleRotation = Matrix4x4.CreateRotationX(elapsedSeconds * 1.02f) * outerRotation;
        Matrix4x4 innerRotation = Matrix4x4.CreateRotationY(elapsedSeconds * 1.54f) * middleRotation;

        dynamicTransforms[DynamicRingOuterSlot] = outerRotation * ringTranslation;
        dynamicTransforms[DynamicRingMiddleSlot] = middleRotation * ringTranslation;
        dynamicTransforms[DynamicRingInnerSlot] = innerRotation * ringTranslation;

        dynamicTransforms[DynamicFloorOrbSlot] = Matrix4x4.CreateTranslation(new(38.0f + (72.0f * MathF.Cos(elapsedSeconds * 0.78f)), 32.0f, 108.0f + (28.0f * MathF.Sin(elapsedSeconds * 0.78f))));

        for (int i = 0; i < PendulumCount; i++)
        {
            float z = -4.0f + (i * 42.0f);
            float frequency = 1.95f + (i * 0.13f);
            float swing = 0.145f * MathF.Sin(elapsedSeconds * frequency);
            dynamicTransforms[FirstPendulumSlot + i] = Matrix4x4.CreateRotationZ(swing) * Matrix4x4.CreateTranslation(-548.0f, 274.0f, z);
        }

        float leftBob = 4.5f * MathF.Sin((elapsedSeconds * 1.05f) + 1.2f);
        dynamicTransforms[DynamicLeftSculptureSlot] = Matrix4x4.CreateRotationZ(0.22f) * Matrix4x4.CreateRotationY(-elapsedSeconds * 0.72f) * Matrix4x4.CreateTranslation(548.0f, 148.0f + leftBob, 185.0f);

        for (int i = 0; i < 2; i++)
        {
            float sign = i is 0 ? 1.0f : -1.0f;
            float phase = i is 0 ? 0.65f : 2.25f;
            float astrolabeBob = 3.0f * MathF.Sin((elapsedSeconds * 1.04f) + phase);
            Matrix4x4 astrolabeTranslation = Matrix4x4.CreateTranslation(new(sign * 965.0f, 114.0f + astrolabeBob, -116.0f));

            Matrix4x4 astrolabeOuter = Matrix4x4.CreateRotationY((sign * elapsedSeconds * 0.58f) + phase) * Matrix4x4.CreateRotationZ(sign * 0.22f);
            Matrix4x4 astrolabeMiddle = Matrix4x4.CreateRotationX((elapsedSeconds * 0.96f) + phase) * astrolabeOuter;
            Matrix4x4 astrolabeInner = Matrix4x4.CreateRotationY((sign * elapsedSeconds * 1.46f) + phase) * astrolabeMiddle;
            Matrix4x4 crystalRotation = Matrix4x4.CreateRotationX(0.18f * MathF.Sin((elapsedSeconds * 0.68f) + phase)) * Matrix4x4.CreateRotationY((-sign * elapsedSeconds * 0.74f) + phase);

            dynamicTransforms[FirstAstrolabeOuterSlot + i] = astrolabeOuter * astrolabeTranslation;
            dynamicTransforms[FirstAstrolabeMiddleSlot + i] = astrolabeMiddle * astrolabeTranslation;
            dynamicTransforms[FirstAstrolabeInnerSlot + i] = astrolabeInner * astrolabeTranslation;
            dynamicTransforms[FirstAstrolabeCrystalSlot + i] = crystalRotation * astrolabeTranslation;
        }
    }

    private static void BuildSanctuaryShell(MeshBuilder builder)
    {
        builder.AddQuad(new(290.0f, 0.0f, 1.0f), new(-290.0f, 0.0f, 1.0f), new(-290.0f, 0.0f, 560.0f), new(290.0f, 0.0f, 560.0f), MaterialId.CheckerFloor);
        builder.AddRoundedBox(new(0.0f, 0.55f, -0.5f), new(288.5f, 0.55f, 2.0f), 0.25f, 0.0f, MaterialId.BrushedGold);

        builder.AddQuad(new(290.0f, 0.0f, 1.0f), new(290.0f, 0.0f, 560.0f), new(290.0f, 560.0f, 560.0f), new(290.0f, 560.0f, 1.0f), MaterialId.CrimsonWall);
        builder.AddBox(new(293.5f, 0.0f, 4.0f), new(324.0f, 563.5f, 588.0f), MaterialId.TravertineStone);

        builder.AddQuad(new(-290.0f, 0.0f, 560.0f), new(-290.0f, 0.0f, 1.0f), new(-290.0f, 560.0f, 1.0f), new(-290.0f, 560.0f, 560.0f), MaterialId.JadeWall);
        builder.AddBox(new(-324.0f, 0.0f, 4.0f), new(-293.5f, 563.5f, 588.0f), MaterialId.TravertineStone);

        builder.AddQuad(new(290.0f, 0.0f, 560.0f), new(130.0f, 0.0f, 560.0f), new(130.0f, 560.0f, 560.0f), new(290.0f, 560.0f, 560.0f), MaterialId.SanctuaryPlaster);
        builder.AddQuad(new(-130.0f, 0.0f, 560.0f), new(-290.0f, 0.0f, 560.0f), new(-290.0f, 560.0f, 560.0f), new(-130.0f, 560.0f, 560.0f), MaterialId.SanctuaryPlaster);
        builder.AddQuad(new(130.0f, 0.0f, 560.0f), new(-130.0f, 0.0f, 560.0f), new(-130.0f, 64.0f, 560.0f), new(130.0f, 64.0f, 560.0f), MaterialId.SanctuaryPlaster);
        builder.AddQuad(new(130.0f, 456.0f, 560.0f), new(-130.0f, 456.0f, 560.0f), new(-130.0f, 560.0f, 560.0f), new(130.0f, 560.0f, 560.0f), MaterialId.SanctuaryPlaster);

        builder.AddBox(new(130.0f, 0.0f, 563.5f), new(293.5f, 563.5f, 588.0f), MaterialId.TravertineStone);
        builder.AddBox(new(-293.5f, 0.0f, 563.5f), new(-130.0f, 563.5f, 588.0f), MaterialId.TravertineStone);
        builder.AddBox(new(-130.0f, 0.0f, 563.5f), new(130.0f, 64.0f, 588.0f), MaterialId.TravertineStone);
        builder.AddBox(new(-130.0f, 456.0f, 563.5f), new(130.0f, 563.5f, 588.0f), MaterialId.TravertineStone);

        builder.AddRoundedBox(new(0.0f, 453.0f, 574.0f), new(130.0f, 3.0f, 15.5f), 1.0f, 0.0f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(0.0f, 67.0f, 574.0f), new(130.0f, 3.0f, 15.5f), 1.0f, 0.0f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(127.0f, 260.0f, 574.0f), new(3.0f, 192.0f, 15.5f), 1.0f, 0.0f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(-127.0f, 260.0f, 574.0f), new(3.0f, 192.0f, 15.5f), 1.0f, 0.0f, MaterialId.BrushedGold);

        for (int i = -5; i <= 5; i++)
        {
            builder.AddRoundedBox(new(i * 20.5f, 260.0f, 574.0f), new(3.4f, 190.0f, 8.5f), 1.2f, 0.34f, MaterialId.WalnutWood);
        }

        foreach (float sign in (ReadOnlySpan<float>)[1.0f, -1.0f])
        {
            builder.AddRoundedBox(new(sign * 308.5f, 281.75f, -7.0f), new(20.0f, 281.75f, 11.0f), 2.5f, 0.0f, MaterialId.DarkBronze);
            builder.AddRoundedBox(new(sign * 308.5f, 6.0f, -7.0f), new(22.5f, 6.0f, 13.5f), 1.5f, 0.0f, MaterialId.NeroMarble);
            builder.AddRoundedBox(new(sign * 308.5f, 12.8f, -7.0f), new(21.4f, 0.8f, 12.4f), 0.35f, 0.0f, MaterialId.BrushedGold);
            builder.AddRoundedBox(new(sign * 308.5f, 546.0f, -7.0f), new(21.2f, 1.4f, 12.2f), 0.45f, 0.0f, MaterialId.BrushedGold);
            builder.AddRoundedBox(new(sign * 308.5f, 281.75f, 595.0f), new(20.0f, 281.75f, 7.0f), 2.5f, 0.0f, MaterialId.DarkBronze);
            builder.AddRoundedBox(new(sign * 308.5f, 6.0f, 596.25f), new(22.5f, 6.0f, 8.25f), 1.5f, 0.0f, MaterialId.NeroMarble);
            builder.AddRoundedBox(new(sign * 308.5f, 12.8f, 595.7f), new(21.4f, 0.8f, 7.7f), 0.35f, 0.0f, MaterialId.BrushedGold);
            builder.AddRoundedBox(new(sign * 308.5f, 546.0f, 595.6f), new(21.2f, 1.4f, 7.6f), 0.45f, 0.0f, MaterialId.BrushedGold);

            builder.AddRoundedBox(new(sign * 289.1f, 2.4f, 281.1f), new(0.9f, 2.4f, 277.1f), 0.35f, 0.0f, MaterialId.NeroMarble);
            builder.AddRoundedBox(new(sign * 289.18f, 5.15f, 281.1f), new(0.82f, 0.35f, 277.1f), 0.2f, 0.0f, MaterialId.BrushedGold);
            builder.AddRoundedBox(new(sign * 288.4f, 558.2f, 280.4f), new(1.6f, 1.8f, 276.4f), 0.45f, 0.0f, MaterialId.DarkBronze);
            builder.AddRoundedBox(new(sign * 288.8f, 556.05f, 280.4f), new(1.2f, 0.35f, 276.4f), 0.2f, 0.0f, MaterialId.BrushedGold);
        }

        builder.AddRoundedBox(new(0.0f, 2.4f, 559.1f), new(289.9f, 2.4f, 0.9f), 0.35f, 0.0f, MaterialId.NeroMarble);
        builder.AddRoundedBox(new(0.0f, 5.15f, 559.18f), new(289.9f, 0.35f, 0.82f), 0.2f, 0.0f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(0.0f, 558.2f, 558.4f), new(289.9f, 1.8f, 1.6f), 0.45f, 0.0f, MaterialId.DarkBronze);
        builder.AddRoundedBox(new(0.0f, 556.05f, 558.8f), new(289.9f, 0.35f, 1.2f), 0.2f, 0.0f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(0.0f, 558.2f, 2.6f), new(286.8f, 1.8f, 1.6f), 0.45f, 0.0f, MaterialId.DarkBronze);
        builder.AddRoundedBox(new(0.0f, 556.05f, 2.2f), new(287.6f, 0.35f, 1.2f), 0.2f, 0.0f, MaterialId.BrushedGold);

        builder.AddQuad(new(290.0f, 560.0f, 1.0f), new(290.0f, 560.0f, 560.0f), new(-290.0f, 560.0f, 560.0f), new(-290.0f, 560.0f, 1.0f), MaterialId.SanctuaryPlaster);
        builder.AddBox(new(-293.5f, 560.0f, 1.0f), new(293.5f, 563.5f, 4.0f), MaterialId.TravertineStone);
        builder.AddRoundedBox(new(0.0f, 559.0f, -6.5f), new(288.5f, 4.0f, 10.5f), 1.4f, 0.0f, MaterialId.TravertineStone);
        builder.AddRoundedBox(new(0.0f, 554.55f, -6.5f), new(286.0f, 0.45f, 4.5f), 0.2f, 0.0f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(0.0f, 577.5f, 290.0f), new(332.0f, 14.5f, 312.0f), 3.0f, 0.0f, MaterialId.DarkBronze);
        builder.AddRoundedBox(new(0.0f, 592.0f, 290.0f), new(334.5f, 0.85f, 314.5f), 0.35f, 0.0f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(0.0f, 601.85f, 290.0f), new(346.0f, 9.0f, 322.0f), 2.5f, 0.0f, MaterialId.TravertineStone);

        builder.AddRoundedBox(new(98.0f, 556.0f, 275.0f), new(5.0f, 4.0f, 93.0f), 1.2f, 0.0f, MaterialId.DarkBronze);
        builder.AddRoundedBox(new(-98.0f, 556.0f, 275.0f), new(5.0f, 4.0f, 93.0f), 1.2f, 0.0f, MaterialId.DarkBronze);
        builder.AddRoundedBox(new(0.0f, 556.0f, 187.0f), new(93.0f, 4.0f, 5.0f), 1.2f, 0.0f, MaterialId.DarkBronze);
        builder.AddRoundedBox(new(0.0f, 556.0f, 363.0f), new(93.0f, 4.0f, 5.0f), 1.2f, 0.0f, MaterialId.DarkBronze);
        builder.AddRoundedBox(new(92.4f, 552.95f, 275.0f), new(0.55f, 0.95f, 83.0f), 0.28f, 0.0f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(-92.4f, 552.95f, 275.0f), new(0.55f, 0.95f, 83.0f), 0.28f, 0.0f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(0.0f, 552.95f, 192.6f), new(91.85f, 0.95f, 0.55f), 0.28f, 0.0f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(0.0f, 552.95f, 357.4f), new(91.85f, 0.95f, 0.55f), 0.28f, 0.0f, MaterialId.BrushedGold);
        builder.AddQuad(new(93.0f, 554.8f, 192.0f), new(93.0f, 554.8f, 358.0f), new(-93.0f, 554.8f, 358.0f), new(-93.0f, 554.8f, 192.0f), MaterialId.CeilingLight);

        foreach (float mullionX in (ReadOnlySpan<float>)[-31.0f, 31.0f])
        {
            builder.AddRoundedBox(new(mullionX, 554.42f, 275.0f), new(1.15f, 0.38f, 82.6f), 0.22f, 0.0f, MaterialId.DarkBronze);
            builder.AddRoundedBox(new(mullionX, 553.95f, 275.0f), new(0.46f, 0.12f, 82.4f), 0.08f, 0.0f, MaterialId.BrushedGold);
        }

        foreach (float mullionZ in (ReadOnlySpan<float>)[247.33f, 302.67f])
        {
            builder.AddRoundedBox(new(0.0f, 554.45f, mullionZ), new(92.6f, 0.35f, 1.15f), 0.20f, 0.0f, MaterialId.DarkBronze);
            builder.AddRoundedBox(new(0.0f, 553.99f, mullionZ), new(92.4f, 0.09f, 0.46f), 0.07f, 0.0f, MaterialId.BrushedGold);
        }
    }

    private static void BuildSanctuaryStaticExhibits(MeshBuilder builder)
    {
        builder.AddRoundedBox(new(172.0f, 4.0f, 392.0f), new(56.0f, 4.0f, 56.0f), 1.5f, -0.30f, MaterialId.NeroMarble);
        builder.AddRoundedBox(new(172.0f, 10.0f, 392.0f), new(53.0f, 2.0f, 53.0f), 0.8f, -0.30f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(172.0f, 166.0f, 392.0f), new(50.0f, 154.0f, 50.0f), 6.0f, -0.30f, MaterialId.CreamMarble);
        builder.AddRoundedBox(new(172.0f, 321.2f, 392.0f), new(46.5f, 1.2f, 46.5f), 0.45f, -0.30f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(172.0f, 324.0f, 392.0f), new(44.5f, 1.6f, 44.5f), 0.55f, -0.30f, MaterialId.NeroMarble);

        builder.AddRoundedBox(new(-168.0f, 4.0f, 195.0f), new(56.0f, 4.0f, 56.0f), 1.5f, 0.28f, MaterialId.NeroMarble);
        builder.AddRoundedBox(new(-168.0f, 10.0f, 195.0f), new(53.5f, 2.0f, 53.5f), 0.8f, 0.28f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(-168.0f, 72.0f, 195.0f), new(51.5f, 60.0f, 51.5f), 5.0f, 0.28f, MaterialId.CreamMarble);
        builder.AddRoundedBox(new(-168.0f, 134.0f, 195.0f), new(53.0f, 2.0f, 53.0f), 0.8f, 0.28f, MaterialId.NeroMarble);
        ReadOnlySpan<Vector2> sphereCradleProfile =
        [
            new(32.0f, 0.0f),
            new(33.5f, 3.0f),
            new(30.5f, 8.0f),
            new(26.5f, 11.6f),
            new(22.6f, 11.4f),
            new(15.0f, 8.2f),
            new(7.5f, 6.3f),
            new(0.0f, 5.75f)
        ];
        builder.AddLathe(new(-168.0f, 136.0f, 195.0f), sphereCradleProfile, MaterialId.BrushedGold, 44, hasBottomCap: false, hasTopCap: false);

        ReadOnlySpan<Vector2> daisProfile =
        [
            new(78.0f, 0.0f),
            new(78.0f, 9.0f),
            new(68.0f, 15.0f),
            new(56.0f, 22.0f),
            new(53.0f, 48.0f),
            new(62.0f, 55.0f),
            new(64.0f, 60.0f)
        ];
        builder.AddLathe(new(0.0f, 0.0f, 305.0f), daisProfile, MaterialId.NeroMarble, 48, hasBottomCap: false, hasTopCap: false);
        builder.AddLathe(new(0.0f, 60.0f, 305.0f), [new(64.0f, 0.0f), new(66.5f, 3.0f), new(60.0f, 6.0f)], MaterialId.BrushedGold, 48, hasBottomCap: false, hasTopCap: true);

        ReadOnlySpan<Vector2> finialProfile =
        [
            new(20.0f, 0.0f),
            new(14.0f, 8.0f),
            new(6.5f, 28.0f),
            new(5.0f, 52.0f),
            new(11.0f, 66.0f),
            new(16.5f, 72.0f),
            new(12.0f, 72.0f),
            new(0.0f, 67.0f)
        ];
        builder.AddLathe(new(0.0f, 66.0f, 305.0f), finialProfile, MaterialId.BrushedGold, 36, hasBottomCap: false, hasTopCap: false);
    }

    private static void BuildCourtyardGroundAndPools(MeshBuilder builder)
    {
        builder.AddBox(new(-1240.0f, -33.0f, -1260.0f), new(1240.0f, -27.0f, 1080.0f), MaterialId.CourtyardPaver);
        builder.AddBox(new(-1246.0f, -37.0f, -1266.0f), new(1246.0f, -33.0f, 1086.0f), MaterialId.DarkBronze);
        builder.AddBox(new(-1246.0f, -33.0f, -1266.0f), new(-1240.0f, -27.0f, 1086.0f), MaterialId.DarkBronze);
        builder.AddBox(new(1240.0f, -33.0f, -1266.0f), new(1246.0f, -27.0f, 1086.0f), MaterialId.DarkBronze);
        builder.AddBox(new(-1240.0f, -33.0f, -1266.0f), new(1240.0f, -27.0f, -1260.0f), MaterialId.DarkBronze);
        builder.AddBox(new(-1240.0f, -33.0f, 1080.0f), new(1240.0f, -27.0f, 1086.0f), MaterialId.DarkBronze);

        builder.AddRoundedBox(new(0.0f, -14.5f, 292.0f), new(342.0f, 12.5f, 316.0f), 2.5f, 0.0f, MaterialId.DarkBronze);
        builder.AddBox(new(-338.0f, -2.0f, -22.0f), new(338.0f, 0.0f, 1.0f), MaterialId.TravertineStone);
        builder.AddBox(new(-338.0f, -2.0f, 588.0f), new(338.0f, 0.0f, 606.0f), MaterialId.TravertineStone);
        builder.AddBox(new(324.0f, -2.0f, 1.0f), new(338.0f, 0.0f, 588.0f), MaterialId.TravertineStone);
        builder.AddBox(new(-338.0f, -2.0f, 1.0f), new(-324.0f, 0.0f, 588.0f), MaterialId.TravertineStone);

        for (int i = 0; i < 3; i++)
        {
            float yTop = -20.25f + (i * 6.75f);
            float zFront = -178.0f + (i * 52.0f);
            float zBack = zFront + (i < 2 ? 54.0f : 52.0f);
            float halfWidth = 264.0f - (i * 12.0f);
            float yCenter = (-27.0f + yTop) * 0.5f;
            float yHalf = (yTop + 27.0f) * 0.5f;

            builder.AddRoundedBox(new(0.0f, yCenter, (zFront + zBack) * 0.5f), new(halfWidth, yHalf, (zBack - zFront) * 0.5f), 1.6f, 0.0f, MaterialId.TravertineStone);
            builder.AddRoundedBox(new(0.0f, yTop + 0.55f, zFront + 1.4f), new(halfWidth - 3.0f, 0.95f, 2.6f), 0.45f, 0.0f, MaterialId.BrushedGold);
            builder.AddRoundedBox(new(0.0f, yTop - 1.95f, zFront - 0.35f), new(halfWidth - 9.0f, 0.45f, 0.48f), 0.18f, 0.0f, MaterialId.WarmAccentStrip);
        }

        AddReflectingPool(builder, new(0.0f, -474.0f), new(138.0f, 138.0f));

        foreach (float sign in (ReadOnlySpan<float>)[1.0f, -1.0f])
        {
            builder.AddOpenBottomBox(new((sign * 254.0f) - 10.0f, -27.5f, -1240.0f), new((sign * 254.0f) + 10.0f, -25.6f, -182.0f), MaterialId.NeroMarble);
            builder.AddOpenBottomBox(new((sign * 241.0f) - 2.0f, -27.5f, -1240.0f), new((sign * 241.0f) + 2.0f, -25.5f, -182.0f), MaterialId.BrushedGold);

            AddReflectingPool(builder, new(sign * 406.0f, 200.0f), new(46.0f, 382.0f));
            AddReflectingPool(builder, new(sign * 548.0f, -690.0f), new(56.0f, 152.0f));

            float promenadeX = sign * 965.0f;
            AddReflectingPool(builder, new(promenadeX, -550.0f), new(44.0f, 280.0f));
            AddReflectingPool(builder, new(promenadeX, 368.0f), new(44.0f, 330.0f));
            AddChannelWeir(builder, promenadeX, -834.5f, 1.0f);
            AddChannelWeir(builder, promenadeX, -265.5f, -1.0f);
            AddChannelWeir(builder, promenadeX, 33.5f, 1.0f);
            AddChannelWeir(builder, promenadeX, 702.5f, -1.0f);

            builder.AddRoundedBox(new(promenadeX, -23.0f, -116.0f), new(66.0f, 4.0f, 106.0f), 1.6f, 0.0f, MaterialId.NeroMarble);
            builder.AddRoundedBox(new(promenadeX, -18.75f, -116.0f), new(61.5f, 0.30f, 101.5f), 0.15f, 0.0f, MaterialId.BrushedGold);
            builder.AddRoundedBox(new(promenadeX, -18.1f, -116.0f), new(59.0f, 0.50f, 99.0f), 0.25f, 0.0f, MaterialId.CreamMarble);

            foreach (float pointerSign in (ReadOnlySpan<float>)[-1.0f, 1.0f])
            {
                builder.AddRoundedBox(new(promenadeX, -17.50f, -116.0f + (pointerSign * 73.0f)), new(1.6f, 0.18f, 20.0f), 0.08f, 0.0f, MaterialId.BrushedGold);
            }

            builder.AddAnnulusRing(new(promenadeX, -17.6f, -116.0f), 45.0f, 48.0f, 0.32f, MaterialId.BrushedGold, 48);
            builder.AddAnnulusRing(new(promenadeX, -17.6f, -116.0f), 47.95f, 52.0f, 0.26f, MaterialId.NeroMarble, 48, hasInnerWall: false);

            builder.AddRoundedBox(new(sign * 548.0f, -23.5f, -364.0f), new(54.0f, 3.5f, 54.0f), 1.4f, 0.0f, MaterialId.NeroMarble);
            builder.AddRoundedBox(new(sign * 548.0f, -19.75f, -364.0f), new(50.0f, 0.30f, 50.0f), 0.15f, 0.0f, MaterialId.BrushedGold);
            builder.AddRoundedBox(new(sign * 548.0f, -19.1f, -364.0f), new(47.5f, 0.50f, 47.5f), 0.25f, 0.0f, MaterialId.CreamMarble);
            builder.AddAnnulusRing(new(sign * 548.0f, -18.6f, -364.0f), 40.0f, 43.0f, 0.28f, MaterialId.BrushedGold, 48);

            float innerX = sign * 825.0f;
            float outerX = sign * 1124.0f;
            float goldPinX = sign * 812.0f;
            builder.AddOpenBottomBox(new(innerX - 8.0f, -27.5f, -1052.0f), new(innerX + 8.0f, -25.6f, 932.0f), MaterialId.NeroMarble);
            builder.AddOpenBottomBox(new(goldPinX - 1.8f, -27.5f, -1052.0f), new(goldPinX + 1.8f, -25.5f, 932.0f), MaterialId.BrushedGold);
            builder.AddOpenBottomBox(new(outerX - 8.0f, -27.5f, -1052.0f), new(outerX + 8.0f, -25.6f, 932.0f), MaterialId.NeroMarble);

            float minEdgeX = MathF.Min(innerX, outerX) - 8.0f;
            float maxEdgeX = MathF.Max(innerX, outerX) + 8.0f;
            builder.AddOpenBottomBox(new(minEdgeX, -27.5f, -1068.0f), new(maxEdgeX, -25.6f, -1052.0f), MaterialId.NeroMarble);
            builder.AddOpenBottomBox(new(minEdgeX, -27.5f, 932.0f), new(maxEdgeX, -25.6f, 948.0f), MaterialId.NeroMarble);

            AddFloorMedallion(builder, new(sign * 548.0f, -27.0f, -965.0f), 44.0f);
        }

        AddFloorMedallion(builder, new(0.0f, -27.0f, -900.0f), 68.0f);
        builder.AddAnnulusRing(new(0.0f, -27.0f, -900.0f), 76.0f, 80.0f, 1.4f, MaterialId.BrushedGold, 56);
        AddFloorMedallion(builder, new(0.0f, -27.0f, -248.0f), 54.0f);
        builder.AddAnnulusRing(new(0.0f, -27.0f, -248.0f), 60.0f, 63.0f, 1.4f, MaterialId.BrushedGold, 52);
        builder.AddAnnulusRing(new(0.0f, -27.0f, 815.0f), 60.0f, 82.0f, 1.4f, MaterialId.BrushedGold, 48);
    }

    private static void BuildSouthPerimeterAndPortico(MeshBuilder builder)
    {
        const float PierHalfSize = 28.0f;

        foreach (float sign in (ReadOnlySpan<float>)[1.0f, -1.0f])
        {
            AddBalustradeSpan(builder, -1190.0f, MathF.Min(sign * 530.0f, sign * 855.0f) + PierHalfSize, MathF.Max(sign * 530.0f, sign * 855.0f) - PierHalfSize, alongX: true);
            AddBalustradeSpan(builder, -1190.0f, MathF.Min(sign * 855.0f, sign * 1180.0f) + PierHalfSize, MathF.Max(sign * 855.0f, sign * 1180.0f) - PierHalfSize, alongX: true);
        }

        builder.AddRoundedBox(new(0.0f, 576.0f, -1190.0f), new(447.0f, 16.0f, 54.0f), 3.0f, 0.0f, MaterialId.TravertineStone);
        builder.AddRoundedBox(new(0.0f, 592.0f, -1190.0f), new(450.0f, 0.8f, 56.5f), 0.35f, 0.0f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(0.0f, 598.8f, -1190.0f), new(457.0f, 6.0f, 62.0f), 2.0f, 0.0f, MaterialId.DarkBronze);
        builder.AddRoundedBox(new(0.0f, 560.5f, -1236.0f), new(443.0f, 2.0f, 3.5f), 0.8f, 0.0f, MaterialId.DarkBronze);
        builder.AddRoundedBox(new(0.0f, 560.5f, -1144.0f), new(443.0f, 2.0f, 3.5f), 0.8f, 0.0f, MaterialId.DarkBronze);

        foreach (float cofferX in (ReadOnlySpan<float>)[-272.5f, 0.0f, 272.5f])
        {
            float halfW = cofferX is 0.0f ? 72.0f : 54.0f;
            float goldHalfW = cofferX is 0.0f ? 30.0f : 22.0f;
            builder.AddRoundedBox(new(cofferX, 559.5f, -1190.0f), new(halfW, 1.5f, 26.0f), 0.5f, 0.0f, MaterialId.DarkBronze);
            builder.AddRoundedBox(new(cofferX, 558.2f, -1190.0f), new(goldHalfW, 1.0f, 10.0f), 0.4f, 0.0f, MaterialId.BrushedGold);
        }
    }

    private static void BuildColonnadeRoof(MeshBuilder builder, float sideX, float beamX)
    {
        builder.AddRoundedBox(new(sideX, 576.0f, 284.0f), new(54.0f, 16.0f, 356.0f), 3.0f, 0.0f, MaterialId.TravertineStone);
        builder.AddRoundedBox(new(sideX, 592.0f, 284.0f), new(56.5f, 0.8f, 358.5f), 0.35f, 0.0f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(sideX, 598.8f, 284.0f), new(62.0f, 6.0f, 364.0f), 2.0f, 0.0f, MaterialId.DarkBronze);
        builder.AddRoundedBox(new(sideX - 46.0f, 560.5f, 284.0f), new(3.5f, 2.0f, 352.0f), 0.8f, 0.0f, MaterialId.DarkBronze);
        builder.AddRoundedBox(new(sideX + 46.0f, 560.5f, 284.0f), new(3.5f, 2.0f, 352.0f), 0.8f, 0.0f, MaterialId.DarkBronze);

        foreach (float cofferZ in (ReadOnlySpan<float>)[84.0f, 284.0f, 484.0f])
        {
            builder.AddRoundedBox(new(sideX, 559.5f, cofferZ), new(26.0f, 1.5f, 52.0f), 0.5f, 0.0f, MaterialId.DarkBronze);
            builder.AddRoundedBox(new(sideX, 558.2f, cofferZ), new(10.0f, 1.0f, 20.0f), 0.4f, 0.0f, MaterialId.BrushedGold);
        }

        for (int i = 0; i <= 10; i++)
        {
            float z = -16.0f + (i * 60.0f);
            builder.AddRoundedBox(new(beamX, 578.0f, z), new(167.0f, 10.0f, 7.0f), 1.8f, 0.0f, MaterialId.TravertineStone);
            builder.AddRoundedBox(new(beamX, 567.2f, z), new(164.0f, 0.8f, 4.2f), 0.35f, 0.0f, MaterialId.DarkBronze);
        }
    }

    private static void AddReflectingPool(MeshBuilder builder, Vector2 centerXZ, Vector2 halfSizeXZ)
    {
        float cx = centerXZ.X;
        float cz = centerXZ.Y;
        float hx = halfSizeXZ.X;
        float hz = halfSizeXZ.Y;

        builder.AddQuad(new(cx + hx, -22.5f, cz - hz), new(cx - hx, -22.5f, cz - hz), new(cx - hx, -22.5f, cz + hz), new(cx + hx, -22.5f, cz + hz), MaterialId.ReflectingWater);

        foreach (float sign in (ReadOnlySpan<float>)[-1.0f, 1.0f])
        {
            builder.AddRoundedBox(new(cx + (sign * (hx + 3.5f)), -23.7f, cz), new(3.5f, 3.3f, hz + 7.0f), 0.9f, 0.0f, MaterialId.CreamMarble);
            builder.AddRoundedBox(new(cx, -23.7f, cz + (sign * (hz + 3.5f))), new(hx, 3.3f, 3.5f), 0.9f, 0.0f, MaterialId.CreamMarble);
            builder.AddRoundedBox(new(cx + (sign * (hx + 8.0f)), -25.8f, cz), new(1.0f, 1.2f, hz + 9.0f), 0.35f, 0.0f, MaterialId.DarkBronze);
            builder.AddRoundedBox(new(cx, -25.8f, cz + (sign * (hz + 8.0f))), new(hx + 7.0f, 1.2f, 1.0f), 0.35f, 0.0f, MaterialId.DarkBronze);
            builder.AddRoundedBox(new(cx + (sign * (hx + 5.0f)), -20.3f, cz), new(0.6f, 0.25f, hz + 5.6f), 0.12f, 0.0f, MaterialId.BrushedGold);
            builder.AddRoundedBox(new(cx, -20.3f, cz + (sign * (hz + 5.0f))), new(hx + 4.4f, 0.25f, 0.6f), 0.12f, 0.0f, MaterialId.BrushedGold);
        }
    }

    private static void AddChannelWeir(MeshBuilder builder, float centerX, float rimZ, float inwardDirZ)
    {
        builder.AddRoundedBox(new(centerX, -19.2f, rimZ + (inwardDirZ * 1.0f)), new(18.5f, 1.6f, 3.4f), 0.5f, 0.0f, MaterialId.NeroMarble);
        builder.AddRoundedBox(new(centerX, -17.35f, rimZ + (inwardDirZ * 2.5f)), new(9.6f, 0.35f, 4.5f), 0.16f, 0.0f, MaterialId.BrushedGold);

        foreach (float cheekSign in (ReadOnlySpan<float>)[-1.0f, 1.0f])
        {
            builder.AddRoundedBox(new(centerX + (cheekSign * 11.4f), -17.1f, rimZ + (inwardDirZ * 1.8f)), new(1.8f, 0.65f, 4.0f), 0.25f, 0.0f, MaterialId.DarkBronze);
        }
    }

    private static void AddGalleryDeck(MeshBuilder builder, float centerX)
    {
        builder.AddRoundedBox(new(centerX, -21.6f, 200.0f), new(76.0f, 5.4f, 390.0f), 1.8f, 0.0f, MaterialId.NeroMarble);
        builder.AddRoundedBox(new(centerX, -15.9f, 200.0f), new(71.0f, 0.3f, 385.0f), 0.15f, 0.0f, MaterialId.BrushedGold);
        builder.AddRoundedBox(new(centerX, -15.3f, 200.0f), new(68.0f, 0.3f, 382.0f), 0.15f, 0.0f, MaterialId.CreamMarble);
    }

    private static void AddOrbCradle(MeshBuilder builder, Vector3 baseCenter, float orbRadius)
    {
        float scale = orbRadius / 48.0f;
        ReadOnlySpan<Vector2> cradleProfile =
        [
            new(30.0f * scale, 0.0f),
            new(31.5f * scale, 2.8f * scale),
            new(26.0f * scale, 9.6f * scale),
            new(22.6f * scale, 9.4f * scale),
            new(12.0f * scale, 5.3f * scale),
            new(0.0f, 4.0f * scale)
        ];
        builder.AddLathe(baseCenter, cradleProfile, MaterialId.BrushedGold, 40, hasBottomCap: false, hasTopCap: false);
    }

    private static void AddBalustradeSpan(MeshBuilder builder, float fixedCoord, float start, float end, bool alongX)
    {
        float spanLength = end - start;
        float spanHalf = spanLength * 0.5f;
        float mid = (start + end) * 0.5f;

        Vector3 plinthCenter = alongX ? new(mid, -21.0f, fixedCoord) : new(fixedCoord, -21.0f, mid);
        Vector3 plinthHalf = alongX ? new(spanHalf, 6.0f, 19.0f) : new(19.0f, 6.0f, spanHalf);
        builder.AddRoundedBox(plinthCenter, plinthHalf, 1.5f, 0.0f, MaterialId.TravertineStone);

        Vector3 sillCenter = alongX ? new(mid, -14.0f, fixedCoord) : new(fixedCoord, -14.0f, mid);
        Vector3 sillHalf = alongX ? new(spanHalf, 1.0f, 20.5f) : new(20.5f, 1.0f, spanHalf);
        builder.AddRoundedBox(sillCenter, sillHalf, 0.45f, 0.0f, MaterialId.DarkBronze);

        ReadOnlySpan<Vector2> balusterProfile =
        [
            new(6.2f, 5.0f),
            new(6.4f, 7.2f),
            new(4.2f, 9.6f),
            new(5.8f, 13.8f),
            new(6.5f, 18.2f),
            new(5.2f, 23.0f),
            new(3.9f, 26.8f),
            new(4.5f, 28.4f),
            new(3.8f, 30.2f),
            new(4.8f, 34.5f),
            new(3.9f, 38.6f),
            new(5.6f, 41.0f)
        ];

        int balusterCount = Math.Max(2, (int)MathF.Round(spanLength / 34.0f) - 1);
        float step = spanLength / (balusterCount + 1);
        for (int i = 1; i <= balusterCount; i++)
        {
            float coord = start + (i * step);
            Vector3 balusterBase = alongX ? new(coord, -13.0f, fixedCoord) : new(fixedCoord, -13.0f, coord);

            builder.AddBox(balusterBase + new Vector3(-7.0f, 0.0f, -7.0f), balusterBase + new Vector3(7.0f, 5.0f, 7.0f), MaterialId.TravertineStone);
            builder.AddLathe(balusterBase, balusterProfile, MaterialId.TravertineStone, 16, hasBottomCap: false, hasTopCap: false);
            builder.AddLathe(balusterBase, [new(3.85f, 26.5f), new(4.95f, 27.6f), new(4.30f, 28.5f)], MaterialId.BrushedGold, 16, hasBottomCap: false, hasTopCap: false);
            builder.AddBox(balusterBase + new Vector3(-7.0f, 41.0f, -7.0f), balusterBase + new Vector3(7.0f, 46.0f, 7.0f), MaterialId.TravertineStone);
        }

        Vector3 subRailCenter = alongX ? new(mid, 34.8f, fixedCoord) : new(fixedCoord, 34.8f, mid);
        Vector3 subRailHalf = alongX ? new(spanHalf, 1.8f, 19.0f) : new(19.0f, 1.8f, spanHalf);
        builder.AddRoundedBox(subRailCenter, subRailHalf, 0.8f, 0.0f, MaterialId.TravertineStone);

        Vector3 inlayCenter = alongX ? new(mid, 36.8f, fixedCoord) : new(fixedCoord, 36.8f, mid);
        Vector3 inlayHalf = alongX ? new(spanHalf, 0.35f, 20.4f) : new(20.4f, 0.35f, spanHalf);
        builder.AddRoundedBox(inlayCenter, inlayHalf, 0.15f, 0.0f, MaterialId.BrushedGold);

        Vector3 copingCenter = alongX ? new(mid, 40.1f, fixedCoord) : new(fixedCoord, 40.1f, mid);
        Vector3 copingHalf = alongX ? new(spanHalf, 3.0f, 23.0f) : new(23.0f, 3.0f, spanHalf);
        builder.AddRoundedBox(copingCenter, copingHalf, 1.4f, 0.0f, MaterialId.DarkBronze);
    }

    private static void AddFloorMedallion(MeshBuilder builder, Vector3 baseCenter, float outerRadius)
    {
        builder.AddAnnulusRing(baseCenter, outerRadius * 0.848f, outerRadius, 1.4f, MaterialId.NeroMarble, 48, hasInnerWall: false);
        builder.AddAnnulusRing(baseCenter, outerRadius * 0.78f, outerRadius * 0.85f, 1.6f, MaterialId.BrushedGold, 48);
        builder.AddAnnulusRing(baseCenter, outerRadius * 0.358f, outerRadius * 0.782f, 1.5f, MaterialId.TravertineStone, 48, hasInnerWall: false, hasOuterWall: false);
        builder.AddAnnulusRing(baseCenter, outerRadius * 0.278f, outerRadius * 0.36f, 1.6f, MaterialId.BrushedGold, 48, hasInnerWall: false);
        builder.AddAnnulusRing(baseCenter, 0.0f, outerRadius * 0.28f, 1.7f, MaterialId.NeroMarble, 48);
    }

    private static void AddBalustradePier(MeshBuilder builder, Vector3 baseCenter, float halfSize)
    {
        builder.AddRoundedBox(baseCenter + new Vector3(0.0f, 4.5f, 0.0f), new(halfSize + 2.2f, 4.5f, halfSize + 2.2f), 1.2f, 0.0f, MaterialId.NeroMarble);
        builder.AddRoundedBox(baseCenter + new Vector3(0.0f, 9.6f, 0.0f), new(halfSize + 1.2f, 0.6f, halfSize + 1.2f), 0.25f, 0.0f, MaterialId.BrushedGold);
        builder.AddRoundedBox(baseCenter + new Vector3(0.0f, 45.1f, 0.0f), new(halfSize, 34.9f, halfSize), 2.5f, 0.0f, MaterialId.TravertineStone);
        builder.AddRoundedBox(baseCenter + new Vector3(0.0f, 75.5f, 0.0f), new(halfSize + 0.9f, 0.65f, halfSize + 0.9f), 0.25f, 0.0f, MaterialId.BrushedGold);
        builder.AddRoundedBox(baseCenter + new Vector3(0.0f, 83.0f, 0.0f), new(halfSize + 3.0f, 3.0f, halfSize + 3.0f), 1.0f, 0.0f, MaterialId.DarkBronze);
        builder.AddLathe(baseCenter + new Vector3(0.0f, 86.0f, 0.0f), [new(12.0f, 0.0f), new(12.6f, 2.4f), new(8.2f, 5.8f), new(9.2f, 8.2f)], MaterialId.BrushedGold, 28, hasBottomCap: false, hasTopCap: false);
        builder.AddSphere(baseCenter + new Vector3(0.0f, 103.0f, 0.0f), 13.0f, MaterialId.BrushedGold, 24, 14);
    }

    private static void AddClassicalColumn(MeshBuilder builder, Vector3 baseCenter)
    {
        builder.AddRoundedBox(baseCenter + new Vector3(0.0f, 13.0f, 0.0f), new(50.0f, 13.0f, 50.0f), 3.0f, 0.0f, MaterialId.DarkBronze);

        ReadOnlySpan<Vector2> lowerShaft =
        [
            new(45.0f, 26.0f),
            new(47.0f, 34.0f),
            new(41.0f, 42.0f),
            new(37.0f, 50.0f),
            new(40.0f, 58.0f),
            new(35.0f, 66.0f),
            new(34.5f, 220.0f),
            new(32.5f, 385.0f),
            new(30.0f, 530.0f)
        ];
        builder.AddLathe(baseCenter, lowerShaft, MaterialId.FlutedLimestone, 40, hasBottomCap: false, hasTopCap: false);
        builder.AddLathe(baseCenter, [new(30.0f, 530.0f), new(34.5f, 534.0f), new(30.5f, 538.0f)], MaterialId.BrushedGold, 40, hasBottomCap: false, hasTopCap: false);
        builder.AddLathe(baseCenter, [new(30.5f, 538.0f), new(32.0f, 545.0f), new(44.0f, 562.0f), new(46.0f, 569.0f)], MaterialId.TravertineStone, 40, hasBottomCap: false, hasTopCap: false);
        builder.AddRoundedBox(baseCenter + new Vector3(0.0f, 578.0f, 0.0f), new(52.0f, 9.0f, 52.0f), 2.2f, 0.0f, MaterialId.TravertineStone);
    }

    private static void AddTurnedPedestal(MeshBuilder builder, Vector3 baseCenter, float radius, float height)
    {
        ReadOnlySpan<Vector2> bodyProfile =
        [
            new(radius * 1.10f, 0.0f),
            new(radius * 1.10f, 10.0f),
            new(radius * 0.95f, 18.0f),
            new(radius * 0.83f, 24.0f),
            new(radius * 0.81f, height - 16.0f),
            new(radius * 0.96f, height - 8.0f),
            new(radius * 1.02f, height - 4.0f)
        ];
        builder.AddLathe(baseCenter, bodyProfile, MaterialId.NeroMarble, 40, hasBottomCap: false, hasTopCap: false);
        builder.AddLathe(baseCenter + new Vector3(0.0f, height - 4.0f, 0.0f), [new(radius * 1.02f, 0.0f), new(radius * 1.05f, 2.0f), new(radius * 1.03f, 4.0f)], MaterialId.BrushedGold, 40, hasBottomCap: false, hasTopCap: true);
    }

    private static void AddSculptedUrn(MeshBuilder builder, Vector3 baseCenter, float scale, MaterialId materialId)
    {
        const int BodySampleCount = 30;
        Span<Vector2> profile = stackalloc Vector2[BodySampleCount + 7];

        profile[0] = new Vector2(20.5f, 0.0f) * scale;
        profile[1] = new Vector2(23.0f, 4.5f) * scale;
        profile[2] = new Vector2(13.5f, 12.0f) * scale;

        for (int i = 0; i < BodySampleCount; i++)
        {
            float t = (float)i / (BodySampleCount - 1);
            float y = 16.0f + (t * 126.0f);
            float belly = 26.0f * MathF.Exp(-MathF.Pow((t - 0.44f) / 0.28f, 2.0f));
            float neckPinch = -5.5f * MathF.Exp(-MathF.Pow((t - 0.86f) / 0.10f, 2.0f));
            float flare = 10.5f * MathF.Pow(Math.Max(0.0f, (t - 0.84f) / 0.16f), 2.2f);
            profile[3 + i] = new Vector2(13.0f + belly + neckPinch + flare, y) * scale;
        }

        profile[3 + BodySampleCount] = new Vector2(21.5f, 144.0f) * scale;
        profile[4 + BodySampleCount] = new Vector2(16.5f, 143.5f) * scale;
        profile[5 + BodySampleCount] = new Vector2(10.5f, 134.0f) * scale;
        profile[6 + BodySampleCount] = new Vector2(0.0f, 129.0f) * scale;

        builder.AddLathe(baseCenter, profile, materialId, 48, hasBottomCap: true, hasTopCap: false);
    }

    private static void AddCourtyardBench(MeshBuilder builder, Vector3 baseCenter)
    {
        foreach (float legZ in (ReadOnlySpan<float>)[-74.0f, 74.0f])
        {
            builder.AddRoundedBox(baseCenter + new Vector3(0.0f, 1.2f, legZ), new(29.2f, 1.2f, 11.2f), 0.5f, 0.0f, MaterialId.BrushedGold);
            builder.AddRoundedBox(baseCenter + new Vector3(0.0f, 11.2f, legZ), new(28.0f, 8.8f, 10.0f), 2.0f, 0.0f, MaterialId.DarkBronze);
        }

        builder.AddRoundedBox(baseCenter + new Vector3(0.0f, 18.2f, 0.0f), new(24.5f, 1.4f, 3.2f), 0.5f, 0.0f, MaterialId.DarkBronze);

        foreach (float railX in (ReadOnlySpan<float>)[-16.5f, 16.5f])
        {
            builder.AddRoundedBox(baseCenter + new Vector3(railX, 19.1f, 0.0f), new(1.6f, 1.1f, 84.0f), 0.4f, 0.0f, MaterialId.DarkBronze);
        }

        for (int i = 0; i < 4; i++)
        {
            builder.AddRoundedBox(baseCenter + new Vector3(-21.0f + (i * 14.0f), 23.5f, 0.0f), new(5.6f, 3.5f, 92.0f), 1.2f, 0.0f, MaterialId.WalnutWood);
        }
    }

    private static void AddClassicalLantern(MeshBuilder builder, Vector3 baseCenter)
    {
        builder.AddRoundedBox(baseCenter + new Vector3(0.0f, 4.5f, 0.0f), new(12.5f, 4.5f, 12.5f), 2.2f, 0.0f, MaterialId.NeroMarble);
        builder.AddLathe(baseCenter, [new(11.4f, 9.0f), new(11.6f, 10.2f), new(9.8f, 11.8f)], MaterialId.NeroMarble, 32, hasBottomCap: false, hasTopCap: false);
        builder.AddLathe(baseCenter, [new(9.8f, 11.8f), new(10.3f, 12.6f), new(8.8f, 13.5f)], MaterialId.BrushedGold, 32, hasBottomCap: false, hasTopCap: true);

        ReadOnlySpan<Vector2> postProfile =
        [
            new(8.4f, 13.5f),
            new(8.6f, 17.5f),
            new(6.4f, 23.0f),
            new(4.6f, 31.0f),
            new(4.1f, 76.0f),
            new(3.8f, 82.0f),
            new(3.4f, 132.0f),
            new(4.8f, 139.0f),
            new(7.4f, 145.0f),
            new(8.2f, 147.5f)
        ];
        builder.AddLathe(baseCenter, postProfile, MaterialId.DarkBronze, 32, hasBottomCap: false, hasTopCap: false);
        builder.AddLathe(baseCenter, [new(4.1f, 76.0f), new(5.3f, 78.2f), new(5.3f, 79.8f), new(3.8f, 82.0f)], MaterialId.BrushedGold, 32, hasBottomCap: false, hasTopCap: false);
        builder.AddLathe(baseCenter, [new(8.2f, 147.5f), new(9.2f, 149.0f), new(8.6f, 150.4f)], MaterialId.BrushedGold, 32, hasBottomCap: false, hasTopCap: true);

        builder.AddLathe(baseCenter, [new(3.4f, 150.4f), new(3.8f, 151.8f), new(2.5f, 153.5f), new(3.1f, 154.6f)], MaterialId.BrushedGold, 28, hasBottomCap: false, hasTopCap: true);

        ReadOnlySpan<Vector2> coreProfile =
        [
            new(2.7f, 154.4f),
            new(3.9f, 156.5f),
            new(4.1f, 160.8f),
            new(3.5f, 164.8f),
            new(1.8f, 166.4f),
            new(0.0f, 166.8f)
        ];
        builder.AddLathe(baseCenter, coreProfile, MaterialId.LanternCore, 28, hasBottomCap: false, hasTopCap: false);
        builder.AddLathe(baseCenter, [new(2.1f, 166.2f), new(2.5f, 166.8f), new(0.8f, 167.8f), new(0.0f, 168.0f)], MaterialId.BrushedGold, 24, hasBottomCap: false, hasTopCap: false);

        for (int i = 0; i < 6; i++)
        {
            float angle = i * MathF.Tau / 6.0f;
            float cos = MathF.Cos(angle);
            float sin = MathF.Sin(angle);
            Vector3 start = baseCenter + new Vector3(cos * 8.1f, 150.0f, sin * 8.1f);
            Vector3 end = baseCenter + new Vector3(cos * 9.8f, 173.8f, sin * 9.8f);
            builder.AddTaperedRod(start, end, 0.56f, 0.52f, MaterialId.DarkBronze, 10);
        }

        builder.AddLathe(baseCenter, [new(9.8f, 171.6f), new(10.8f, 172.5f), new(10.3f, 173.6f)], MaterialId.BrushedGold, 32, hasBottomCap: true, hasTopCap: false);

        ReadOnlySpan<Vector2> capProfile =
        [
            new(13.2f, 173.6f),
            new(13.6f, 174.6f),
            new(10.8f, 176.5f),
            new(6.8f, 179.8f),
            new(3.0f, 182.6f),
            new(2.2f, 183.6f)
        ];
        builder.AddLathe(baseCenter, capProfile, MaterialId.DarkBronze, 32, hasBottomCap: true, hasTopCap: false);

        ReadOnlySpan<Vector2> finialProfile =
        [
            new(2.2f, 183.6f),
            new(2.8f, 184.5f),
            new(1.5f, 186.0f),
            new(2.3f, 187.4f),
            new(1.2f, 189.2f),
            new(0.0f, 190.5f)
        ];
        builder.AddLathe(baseCenter, finialProfile, MaterialId.BrushedGold, 24, hasBottomCap: false, hasTopCap: false);
    }

    private static void AddFacetedFrustum(MeshBuilder builder, int sides, Vector2 bottom, Vector2 top, MaterialId materialId)
    {
        for (int i = 0; i < sides; i++)
        {
            float phi0 = i * MathF.Tau / sides;
            float phi1 = (i + 1) * MathF.Tau / sides;
            Vector3 b0 = new(MathF.Cos(phi0) * bottom.X, bottom.Y, MathF.Sin(phi0) * bottom.X);
            Vector3 t0 = new(MathF.Cos(phi0) * top.X, top.Y, MathF.Sin(phi0) * top.X);
            Vector3 t1 = new(MathF.Cos(phi1) * top.X, top.Y, MathF.Sin(phi1) * top.X);
            Vector3 b1 = new(MathF.Cos(phi1) * bottom.X, bottom.Y, MathF.Sin(phi1) * bottom.X);

            builder.AddQuad(b0, t0, t1, b1, materialId);
        }
    }

    private class MeshBuilder
    {
        private readonly List<SceneVertex> vertices = [with(131072)];
        private readonly List<uint> indices = [with(524288)];
        private readonly List<(uint FirstIndex, uint IndexCount, uint VertexBound)> meshes = [with(32)];

        private uint currentMeshStartIndex;

        public int CommitMesh()
        {
            uint count = (uint)indices.Count - currentMeshStartIndex;
            int meshIndex = meshes.Count;
            meshes.Add((currentMeshStartIndex, count, (uint)vertices.Count));
            currentMeshStartIndex = (uint)indices.Count;

            return meshIndex;
        }

        public (SceneVertex[] Vertices, uint[] Indices, (uint FirstIndex, uint IndexCount, uint VertexBound)[] Meshes) ToArrays()
        {
            return ([.. vertices], [.. indices], [.. meshes]);
        }

        public void AddQuad(Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3, MaterialId materialId)
        {
            Vector3 normal = Vector3.Normalize(Vector3.Cross(v1 - v0, v2 - v0));
            uint start = (uint)vertices.Count;
            uint materialIndex = (uint)materialId;

            vertices.Add(new()
            {
                Position = v0,
                Normal = normal,
                MaterialId = materialIndex
            });
            vertices.Add(new()
            {
                Position = v1,
                Normal = normal,
                MaterialId = materialIndex
            });
            vertices.Add(new()
            {
                Position = v2,
                Normal = normal,
                MaterialId = materialIndex
            });
            vertices.Add(new()
            {
                Position = v3,
                Normal = normal,
                MaterialId = materialIndex
            });

            indices.Add(start);
            indices.Add(start + 1);
            indices.Add(start + 2);
            indices.Add(start);
            indices.Add(start + 2);
            indices.Add(start + 3);
        }

        public void AddBox(Vector3 min, Vector3 max, MaterialId materialId)
        {
            AddOpenBottomBox(min, max, materialId);
            AddQuad(min, new(max.X, min.Y, min.Z), new(max.X, min.Y, max.Z), new(min.X, min.Y, max.Z), materialId);
        }

        public void AddOpenBottomBox(Vector3 min, Vector3 max, MaterialId materialId)
        {
            AddQuad(new(min.X, max.Y, min.Z), new(min.X, max.Y, max.Z), max, new(max.X, max.Y, min.Z), materialId);
            AddQuad(min, new(min.X, max.Y, min.Z), new(max.X, max.Y, min.Z), new(max.X, min.Y, min.Z), materialId);
            AddQuad(new(min.X, min.Y, max.Z), new(max.X, min.Y, max.Z), max, new(min.X, max.Y, max.Z), materialId);
            AddQuad(min, new(min.X, min.Y, max.Z), new(min.X, max.Y, max.Z), new(min.X, max.Y, min.Z), materialId);
            AddQuad(new(max.X, min.Y, min.Z), new(max.X, max.Y, min.Z), max, new(max.X, min.Y, max.Z), materialId);
        }

        public void AddAnnulusRing(Vector3 baseCenter, float innerRadius, float outerRadius, float height, MaterialId materialId, int segments = 48, bool hasInnerWall = true, bool hasOuterWall = true)
        {
            float topY = baseCenter.Y + height;
            uint materialIndex = (uint)materialId;

            if (hasOuterWall)
            {
                uint outerStart = (uint)vertices.Count;

                for (int i = 0; i <= segments; i++)
                {
                    float phi = i * MathF.Tau / segments;
                    float cosPhi = MathF.Cos(phi);
                    float sinPhi = MathF.Sin(phi);
                    Vector3 radialNormal = new(cosPhi, 0.0f, sinPhi);

                    vertices.Add(new()
                    {
                        Position = new(baseCenter.X + (cosPhi * outerRadius), baseCenter.Y, baseCenter.Z + (sinPhi * outerRadius)),
                        Normal = radialNormal,
                        MaterialId = materialIndex
                    });
                    vertices.Add(new()
                    {
                        Position = new(baseCenter.X + (cosPhi * outerRadius), topY, baseCenter.Z + (sinPhi * outerRadius)),
                        Normal = radialNormal,
                        MaterialId = materialIndex
                    });
                }

                for (int i = 0; i < segments; i++)
                {
                    uint b0 = outerStart + (uint)(i * 2);
                    uint t0 = b0 + 1;
                    uint b1 = b0 + 2;
                    uint t1 = b0 + 3;

                    indices.Add(b0);
                    indices.Add(t0);
                    indices.Add(t1);
                    indices.Add(b0);
                    indices.Add(t1);
                    indices.Add(b1);
                }
            }

            if (innerRadius <= 0.001f)
            {
                AddDiscCap(new(baseCenter.X, topY, baseCenter.Z), outerRadius, Vector3.UnitY, segments, materialId);

                return;
            }

            uint topStart = (uint)vertices.Count;

            for (int i = 0; i <= segments; i++)
            {
                float phi = i * MathF.Tau / segments;
                float cosPhi = MathF.Cos(phi);
                float sinPhi = MathF.Sin(phi);

                vertices.Add(new()
                {
                    Position = new(baseCenter.X + (cosPhi * outerRadius), topY, baseCenter.Z + (sinPhi * outerRadius)),
                    Normal = Vector3.UnitY,
                    MaterialId = materialIndex
                });
                vertices.Add(new()
                {
                    Position = new(baseCenter.X + (cosPhi * innerRadius), topY, baseCenter.Z + (sinPhi * innerRadius)),
                    Normal = Vector3.UnitY,
                    MaterialId = materialIndex
                });
            }

            for (int i = 0; i < segments; i++)
            {
                uint o0 = topStart + (uint)(i * 2);
                uint n0 = o0 + 1;
                uint o1 = o0 + 2;
                uint n1 = o0 + 3;

                indices.Add(o0);
                indices.Add(n0);
                indices.Add(n1);
                indices.Add(o0);
                indices.Add(n1);
                indices.Add(o1);
            }

            if (hasInnerWall)
            {
                uint innerStart = (uint)vertices.Count;

                for (int i = 0; i <= segments; i++)
                {
                    float phi = i * MathF.Tau / segments;
                    float cosPhi = MathF.Cos(phi);
                    float sinPhi = MathF.Sin(phi);
                    Vector3 innerNormal = new(-cosPhi, 0.0f, -sinPhi);

                    vertices.Add(new()
                    {
                        Position = new(baseCenter.X + (cosPhi * innerRadius), baseCenter.Y, baseCenter.Z + (sinPhi * innerRadius)),
                        Normal = innerNormal,
                        MaterialId = materialIndex
                    });
                    vertices.Add(new()
                    {
                        Position = new(baseCenter.X + (cosPhi * innerRadius), topY, baseCenter.Z + (sinPhi * innerRadius)),
                        Normal = innerNormal,
                        MaterialId = materialIndex
                    });
                }

                for (int i = 0; i < segments; i++)
                {
                    uint b0 = innerStart + (uint)(i * 2);
                    uint t0 = b0 + 1;
                    uint b1 = b0 + 2;
                    uint t1 = b0 + 3;

                    indices.Add(b0);
                    indices.Add(t1);
                    indices.Add(t0);
                    indices.Add(b0);
                    indices.Add(b1);
                    indices.Add(t1);
                }
            }
        }

        public void AddRoundedBox(Vector3 center, Vector3 halfExtents, float bevel, float yawInRadians, MaterialId materialId)
        {
            float maxBevel = MathF.Min(halfExtents.X, MathF.Min(halfExtents.Y, halfExtents.Z)) * 0.48f;
            float bevelRadius = Math.Clamp(bevel, 0.0f, maxBevel);
            Vector3 inner = halfExtents - new Vector3(bevelRadius);
            Matrix4x4 rotation = Matrix4x4.CreateRotationY(yawInRadians);

            Span<float> xStops = stackalloc float[6];
            Span<float> yStops = stackalloc float[6];
            Span<float> zStops = stackalloc float[6];
            FillStops(inner.X, bevelRadius, xStops);
            FillStops(inner.Y, bevelRadius, yStops);
            FillStops(inner.Z, bevelRadius, zStops);

            EmitRoundedFace(center, inner, bevelRadius, rotation, xStops, zStops, halfExtents.Y, Vector3.UnitY, 0, useFlippedWinding: false, materialId);
            EmitRoundedFace(center, inner, bevelRadius, rotation, xStops, zStops, -halfExtents.Y, -Vector3.UnitY, 0, useFlippedWinding: true, materialId);
            EmitRoundedFace(center, inner, bevelRadius, rotation, xStops, yStops, -halfExtents.Z, -Vector3.UnitZ, 1, useFlippedWinding: false, materialId);
            EmitRoundedFace(center, inner, bevelRadius, rotation, xStops, yStops, halfExtents.Z, Vector3.UnitZ, 1, useFlippedWinding: true, materialId);
            EmitRoundedFace(center, inner, bevelRadius, rotation, zStops, yStops, -halfExtents.X, -Vector3.UnitX, 2, useFlippedWinding: true, materialId);
            EmitRoundedFace(center, inner, bevelRadius, rotation, zStops, yStops, halfExtents.X, Vector3.UnitX, 2, useFlippedWinding: false, materialId);

            static void FillStops(float innerHalf, float radius, Span<float> stops)
            {
                stops[0] = -(innerHalf + radius);
                stops[1] = -(innerHalf + (radius * 0.55f));
                stops[2] = -innerHalf;
                stops[3] = innerHalf;
                stops[4] = innerHalf + (radius * 0.55f);
                stops[5] = innerHalf + radius;
            }
        }

        public void AddSphere(Vector3 center, float radius, MaterialId materialId, int segments = 40, int rings = 20)
        {
            uint startIndex = (uint)vertices.Count;
            uint materialIndex = (uint)materialId;

            for (int i = 0; i <= rings; i++)
            {
                float theta = i * MathF.PI / rings;
                float sinTheta = MathF.Sin(theta);
                float cosTheta = MathF.Cos(theta);

                for (int j = 0; j <= segments; j++)
                {
                    float phi = j * MathF.Tau / segments;
                    Vector3 normal = new(sinTheta * MathF.Cos(phi), cosTheta, sinTheta * MathF.Sin(phi));

                    vertices.Add(new()
                    {
                        Position = center + (normal * radius),
                        Normal = normal,
                        MaterialId = materialIndex
                    });
                }
            }

            for (int i = 0; i < rings; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    uint top = startIndex + (uint)((i * (segments + 1)) + j);
                    uint bottom = top + (uint)segments + 1;

                    if (i > 0)
                    {
                        indices.Add(top);
                        indices.Add(top + 1);
                        indices.Add(bottom + 1);
                    }

                    if (i < (rings - 1))
                    {
                        indices.Add(top);
                        indices.Add(bottom + 1);
                        indices.Add(bottom);
                    }
                }
            }
        }

        public void AddLathe(Vector3 baseCenter, ReadOnlySpan<Vector2> profile, MaterialId materialId, int radialSegments = 44, bool hasBottomCap = true, bool hasTopCap = true)
        {
            int count = profile.Length;
            uint materialIndex = (uint)materialId;
            Span<Vector2> radialNormals = stackalloc Vector2[count];

            for (int i = 0; i < count; i++)
            {
                Vector2 previous = profile[Math.Max(i - 1, 0)];
                Vector2 next = profile[Math.Min(i + 1, count - 1)];
                Vector2 tangent = next - previous;
                if (tangent.LengthSquared() < 0.000001f)
                {
                    radialNormals[i] = new(1.0f, 0.0f);
                }
                else
                {
                    tangent = Vector2.Normalize(tangent);
                    radialNormals[i] = new(tangent.Y, -tangent.X);
                }
            }

            for (int i = 0; i < count - 1; i++)
            {
                Vector2 p0 = profile[i];
                Vector2 p1 = profile[i + 1];
                Vector2 segmentDelta = p1 - p0;
                if (segmentDelta.LengthSquared() < 0.000001f)
                {
                    continue;
                }

                Vector2 segmentTangent = Vector2.Normalize(segmentDelta);
                Vector2 flatNormal = new(segmentTangent.Y, -segmentTangent.X);
                Vector2 n0 = Vector2.Dot(radialNormals[i], flatNormal) > 0.52f ? radialNormals[i] : flatNormal;
                Vector2 n1 = Vector2.Dot(radialNormals[i + 1], flatNormal) > 0.52f ? radialNormals[i + 1] : flatNormal;

                uint ringStart = (uint)vertices.Count;

                for (int j = 0; j <= radialSegments; j++)
                {
                    float phi = j * MathF.Tau / radialSegments;
                    float cosPhi = MathF.Cos(phi);
                    float sinPhi = MathF.Sin(phi);

                    vertices.Add(new()
                    {
                        Position = baseCenter + new Vector3(cosPhi * p0.X, p0.Y, sinPhi * p0.X),
                        Normal = Vector3.Normalize(new(cosPhi * n0.X, n0.Y, sinPhi * n0.X)),
                        MaterialId = materialIndex
                    });
                    vertices.Add(new()
                    {
                        Position = baseCenter + new Vector3(cosPhi * p1.X, p1.Y, sinPhi * p1.X),
                        Normal = Vector3.Normalize(new(cosPhi * n1.X, n1.Y, sinPhi * n1.X)),
                        MaterialId = materialIndex
                    });
                }

                for (int j = 0; j < radialSegments; j++)
                {
                    uint b0 = ringStart + (uint)(j * 2);
                    uint t0 = b0 + 1;
                    uint b1 = b0 + 2;
                    uint t1 = b0 + 3;

                    if (p1.X > 0.0001f)
                    {
                        indices.Add(b0);
                        indices.Add(t0);
                        indices.Add(t1);
                    }

                    if (p0.X > 0.0001f)
                    {
                        indices.Add(b0);
                        indices.Add(t1);
                        indices.Add(b1);
                    }
                }
            }

            if (hasBottomCap && profile[0].X > 0.001f)
            {
                AddDiscCap(baseCenter + new Vector3(0.0f, profile[0].Y, 0.0f), profile[0].X, -Vector3.UnitY, radialSegments, materialId);
            }

            if (hasTopCap && profile[^1].X > 0.001f)
            {
                AddDiscCap(baseCenter + new Vector3(0.0f, profile[^1].Y, 0.0f), profile[^1].X, Vector3.UnitY, radialSegments, materialId);
            }
        }

        public void AddTaperedRod(Vector3 start, Vector3 end, float startRadius, float endRadius, MaterialId materialId, int segments = 10)
        {
            Vector3 delta = end - start;
            float length = delta.Length();
            if (length < 0.0001f)
            {
                return;
            }

            Vector3 axis = delta / length;
            Vector3 helper = MathF.Abs(axis.X) > 0.99f ? Vector3.UnitY : Vector3.UnitX;
            Vector3 tangent = Vector3.Normalize(Vector3.Cross(helper, axis));
            Vector3 bitangent = Vector3.Cross(axis, tangent);
            uint ringStart = (uint)vertices.Count;
            uint materialIndex = (uint)materialId;

            for (int i = 0; i <= segments; i++)
            {
                float phi = i * MathF.Tau / segments;
                Vector3 radial = (tangent * MathF.Cos(phi)) + (bitangent * MathF.Sin(phi));
                Vector3 normal = Vector3.Normalize((radial * length) + (axis * (startRadius - endRadius)));

                vertices.Add(new()
                {
                    Position = start + (radial * startRadius),
                    Normal = normal,
                    MaterialId = materialIndex
                });
                vertices.Add(new()
                {
                    Position = end + (radial * endRadius),
                    Normal = normal,
                    MaterialId = materialIndex
                });
            }

            for (int i = 0; i < segments; i++)
            {
                uint b0 = ringStart + (uint)(i * 2);
                uint t0 = b0 + 1;
                uint b1 = b0 + 2;
                uint t1 = b0 + 3;

                indices.Add(b0);
                indices.Add(b1);
                indices.Add(t1);
                indices.Add(b0);
                indices.Add(t1);
                indices.Add(t0);
            }
        }

        public void AddTorus(float majorRadius, float minorRadius, MaterialId materialId, int majorSegments = 64, int minorSegments = 16)
        {
            AddTorus(Vector3.Zero, Quaternion.Identity, majorRadius, minorRadius, materialId, majorSegments, minorSegments);
        }

        public void AddTorus(Vector3 center, Quaternion orientation, float majorRadius, float minorRadius, MaterialId materialId, int majorSegments = 64, int minorSegments = 16)
        {
            uint startIndex = (uint)vertices.Count;
            uint materialIndex = (uint)materialId;

            for (int i = 0; i <= majorSegments; i++)
            {
                float majorAngle = i * MathF.Tau / majorSegments;
                Vector3 direction = new(MathF.Cos(majorAngle), MathF.Sin(majorAngle), 0.0f);
                Vector3 ringCenter = direction * majorRadius;

                for (int j = 0; j <= minorSegments; j++)
                {
                    float minorAngle = j * MathF.Tau / minorSegments;
                    Vector3 localNormal = (direction * MathF.Cos(minorAngle)) + (Vector3.UnitZ * MathF.Sin(minorAngle));
                    Vector3 localPosition = ringCenter + (localNormal * minorRadius);

                    vertices.Add(new()
                    {
                        Position = Vector3.Transform(localPosition, orientation) + center,
                        Normal = Vector3.Normalize(Vector3.Transform(localNormal, orientation)),
                        MaterialId = materialIndex
                    });
                }
            }

            for (int i = 0; i < majorSegments; i++)
            {
                for (int j = 0; j < minorSegments; j++)
                {
                    uint current = startIndex + (uint)((i * (minorSegments + 1)) + j);
                    uint next = current + (uint)minorSegments + 1;

                    indices.Add(current);
                    indices.Add(next);
                    indices.Add(next + 1);
                    indices.Add(current);
                    indices.Add(next + 1);
                    indices.Add(current + 1);
                }
            }
        }

        public void AddTorusKnot(int p, int q, float majorRadius, float minorRadius, float tubeRadius, MaterialId materialId, int pathSegments = 144, int tubeSegments = 20)
        {
            const float Epsilon = 0.002f;

            uint startIndex = (uint)vertices.Count;
            uint materialIndex = (uint)materialId;

            for (int i = 0; i <= pathSegments; i++)
            {
                float t = (i % pathSegments) * MathF.Tau / pathSegments;
                Vector3 center = EvaluateCurve(p, q, majorRadius, minorRadius, t);
                Vector3 previous = EvaluateCurve(p, q, majorRadius, minorRadius, t - Epsilon);
                Vector3 next = EvaluateCurve(p, q, majorRadius, minorRadius, t + Epsilon);

                Vector3 tangent = Vector3.Normalize(next - previous);
                Vector3 radialHint = Vector3.Normalize(center + new Vector3(0.0f, majorRadius * 0.35f, 0.0f));
                Vector3 binormal = Vector3.Normalize(Vector3.Cross(tangent, radialHint));
                Vector3 normal = Vector3.Normalize(Vector3.Cross(binormal, tangent));

                for (int j = 0; j <= tubeSegments; j++)
                {
                    float phi = (j % tubeSegments) * MathF.Tau / tubeSegments;
                    Vector3 ringNormal = (normal * MathF.Cos(phi)) + (binormal * MathF.Sin(phi));

                    vertices.Add(new()
                    {
                        Position = center + (ringNormal * tubeRadius),
                        Normal = ringNormal,
                        MaterialId = materialIndex
                    });
                }
            }

            for (int i = 0; i < pathSegments; i++)
            {
                for (int j = 0; j < tubeSegments; j++)
                {
                    uint current = startIndex + (uint)((i * (tubeSegments + 1)) + j);
                    uint next = current + (uint)tubeSegments + 1;

                    indices.Add(current);
                    indices.Add(next + 1);
                    indices.Add(next);
                    indices.Add(current);
                    indices.Add(current + 1);
                    indices.Add(next + 1);
                }
            }

            static Vector3 EvaluateCurve(int knotP, int knotQ, float majorRadius, float minorRadius, float t)
            {
                float radius = majorRadius + (minorRadius * MathF.Cos(knotQ * t));

                return new(radius * MathF.Cos(knotP * t), minorRadius * MathF.Sin(knotQ * t), radius * MathF.Sin(knotP * t));
            }
        }

        public void AddDiscCap(Vector3 center, float radius, Vector3 normal, int segments, MaterialId materialId)
        {
            uint centerIndex = (uint)vertices.Count;
            uint materialIndex = (uint)materialId;

            vertices.Add(new()
            {
                Position = center,
                Normal = normal,
                MaterialId = materialIndex
            });

            for (int i = 0; i <= segments; i++)
            {
                float phi = i * MathF.Tau / segments;

                vertices.Add(new()
                {
                    Position = center + new Vector3(MathF.Cos(phi) * radius, 0.0f, MathF.Sin(phi) * radius),
                    Normal = normal,
                    MaterialId = materialIndex
                });
            }

            bool isFacingUp = normal.Y > 0.0f;
            for (int i = 0; i < segments; i++)
            {
                uint r0 = centerIndex + 1 + (uint)i;
                uint r1 = r0 + 1;

                if (isFacingUp)
                {
                    indices.Add(centerIndex);
                    indices.Add(r1);
                    indices.Add(r0);
                }
                else
                {
                    indices.Add(centerIndex);
                    indices.Add(r0);
                    indices.Add(r1);
                }
            }
        }

        private void EmitRoundedFace(Vector3 center,
                                     Vector3 inner,
                                     float radius,
                                     Matrix4x4 rotation,
                                     ReadOnlySpan<float> uStops,
                                     ReadOnlySpan<float> vStops,
                                     float fixedCoordinate,
                                     Vector3 fallbackNormal,
                                     int axisMode,
                                     bool useFlippedWinding,
                                     MaterialId materialId)
        {
            uint baseVertex = (uint)vertices.Count;
            uint materialIndex = (uint)materialId;
            int uCount = uStops.Length;
            int vCount = vStops.Length;

            for (int i = 0; i < vCount; i++)
            {
                for (int j = 0; j < uCount; j++)
                {
                    Vector3 raw = axisMode switch
                    {
                        0 => new(uStops[j], fixedCoordinate, vStops[i]),
                        1 => new(uStops[j], vStops[i], fixedCoordinate),
                        2 => new(fixedCoordinate, vStops[i], uStops[j]),
                        _ => default
                    };

                    Vector3 core = Vector3.Clamp(raw, -inner, inner);
                    Vector3 offset = raw - core;
                    Vector3 localNormal = offset.LengthSquared() > 0.000001f ? Vector3.Normalize(offset) : fallbackNormal;
                    Vector3 localPosition = core + (localNormal * radius);

                    vertices.Add(new()
                    {
                        Position = Vector3.Transform(localPosition, rotation) + center,
                        Normal = Vector3.Normalize(Vector3.TransformNormal(localNormal, rotation)),
                        MaterialId = materialIndex
                    });
                }
            }

            for (int i = 0; i < vCount - 1; i++)
            {
                for (int j = 0; j < uCount - 1; j++)
                {
                    uint v00 = baseVertex + (uint)((i * uCount) + j);
                    uint v10 = v00 + 1;
                    uint v01 = v00 + (uint)uCount;
                    uint v11 = v01 + 1;

                    if (useFlippedWinding)
                    {
                        indices.Add(v00);
                        indices.Add(v10);
                        indices.Add(v11);
                        indices.Add(v00);
                        indices.Add(v11);
                        indices.Add(v01);
                    }
                    else
                    {
                        indices.Add(v00);
                        indices.Add(v01);
                        indices.Add(v11);
                        indices.Add(v00);
                        indices.Add(v11);
                        indices.Add(v10);
                    }
                }
            }
        }
    }
}
