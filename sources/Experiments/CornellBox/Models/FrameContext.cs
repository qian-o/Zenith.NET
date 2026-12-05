using System.Numerics;
using CornellBox.Handlers;
using Zenith.NET.Extensions.Upscaling;

namespace CornellBox.Models;

internal readonly struct FrameContext
{
    public Matrix4x4 View { get; init; }

    public Matrix4x4 Projection { get; init; }

    public Matrix4x4 ViewProjection { get; init; }

    public Matrix4x4 PreviousViewProjection { get; init; }

    public Matrix4x4 InverseViewProjection { get; init; }

    public Matrix4x4 InverseJitteredViewProjection { get; init; }

    public SceneEnvironment Environment { get; init; }

    public Vector3 CameraPosition { get; init; }

    public Vector3 PreviousCameraPosition { get; init; }

    public Vector3 CameraForward { get; init; }

    public Vector3 CameraRayTopLeft { get; init; }

    public Vector3 CameraRayStepX { get; init; }

    public Vector3 CameraRayStepY { get; init; }

    public Vector2 JitterOffset { get; init; }

    public Vector2 JitterDelta { get; init; }

    public Vector2 PreviousJitterUV { get; init; }

    public Vector2 ClipJitter { get; init; }

    public float PixelFootprintScale { get; init; }

    public float DeltaTimeInSeconds { get; init; }

    public uint FrameIndex { get; init; }

    public bool Reset { get; init; }

    public bool ResetLighting { get; init; }

    public static FrameContext Create(CameraHandler camera,
                                      SceneEnvironment environment,
                                      Matrix4x4 previousViewProjection,
                                      Vector3 previousCameraPosition,
                                      Vector2 previousJitterOffset,
                                      uint frameIndex,
                                      uint renderWidth,
                                      uint renderHeight,
                                      uint outputWidth,
                                      uint outputHeight,
                                      float deltaTimeInSeconds,
                                      bool isUpscalingEnabled,
                                      bool reset,
                                      bool resetLighting)
    {
        Matrix4x4 view = camera.View;
        Matrix4x4 projection = camera.Projection;
        Matrix4x4 viewProjection = view * projection;
        Matrix4x4 effectivePreviousViewProjection = reset ? viewProjection : previousViewProjection;
        Vector3 effectivePreviousCameraPosition = reset ? camera.Position : previousCameraPosition;
        Vector2 jitterOffset = isUpscalingEnabled ? UpscalingHelper.JitterOffset(frameIndex, renderWidth, renderHeight, outputWidth, outputHeight) : Vector2.Zero;
        Vector2 effectivePreviousJitterOffset = reset ? jitterOffset : previousJitterOffset;
        Vector2 inverseRenderSize = new(1.0f / renderWidth, 1.0f / renderHeight);
        Vector2 jitterDelta = (jitterOffset - effectivePreviousJitterOffset) * inverseRenderSize;
        Vector2 previousJitterUV = effectivePreviousJitterOffset * inverseRenderSize;
        Vector2 clipJitter = isUpscalingEnabled ? new(-2.0f * jitterOffset.X * inverseRenderSize.X, 2.0f * jitterOffset.Y * inverseRenderSize.Y) : Vector2.Zero;
        float pixelFootprintScale = 2.0f / (MathF.Abs(projection.M22) * Math.Max(renderHeight, 1u));

        Matrix4x4.Invert(view, out Matrix4x4 inverseView);
        Matrix4x4.Invert(projection, out Matrix4x4 inverseProjection);
        Matrix4x4 inverseViewProjection = inverseProjection * inverseView;
        Matrix4x4 inverseJitteredViewProjection = isUpscalingEnabled ? Matrix4x4.CreateTranslation(-clipJitter.X, -clipJitter.Y, 0.0f) * inverseViewProjection : inverseViewProjection;

        Vector2 inverseProjectionScale = new(1.0f / projection.M11, 1.0f / projection.M22);
        Vector2 topLeftRayScale = new((inverseRenderSize.X - 1.0f - clipJitter.X) * inverseProjectionScale.X, (1.0f - inverseRenderSize.Y - clipJitter.Y) * inverseProjectionScale.Y);
        Vector3 cameraRayTopLeft = camera.Forward + (camera.Right * topLeftRayScale.X) + (camera.Up * topLeftRayScale.Y);
        Vector3 cameraRayStepX = camera.Right * (2.0f * inverseRenderSize.X * inverseProjectionScale.X);
        Vector3 cameraRayStepY = -camera.Up * (2.0f * inverseRenderSize.Y * inverseProjectionScale.Y);

        return new()
        {
            View = view,
            Projection = projection,
            ViewProjection = viewProjection,
            PreviousViewProjection = effectivePreviousViewProjection,
            InverseViewProjection = inverseViewProjection,
            InverseJitteredViewProjection = inverseJitteredViewProjection,
            Environment = environment,
            CameraPosition = camera.Position,
            PreviousCameraPosition = effectivePreviousCameraPosition,
            CameraForward = camera.Forward,
            CameraRayTopLeft = cameraRayTopLeft,
            CameraRayStepX = cameraRayStepX,
            CameraRayStepY = cameraRayStepY,
            JitterOffset = jitterOffset,
            JitterDelta = jitterDelta,
            PreviousJitterUV = previousJitterUV,
            ClipJitter = clipJitter,
            PixelFootprintScale = pixelFootprintScale,
            DeltaTimeInSeconds = deltaTimeInSeconds,
            FrameIndex = frameIndex,
            Reset = reset,
            ResetLighting = resetLighting
        };
    }
}
