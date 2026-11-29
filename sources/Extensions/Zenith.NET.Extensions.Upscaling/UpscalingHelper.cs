using System.Numerics;

namespace Zenith.NET.Extensions.Upscaling;

public static class UpscalingHelper
{
    public static uint JitterPhaseCount(uint renderWidth, uint renderHeight, uint outputWidth, uint outputHeight)
    {
        if (renderWidth is 0 || renderHeight is 0)
        {
            return 8;
        }

        float scaleX = MathF.Max((float)outputWidth / renderWidth, 1.0f);
        float scaleY = MathF.Max((float)outputHeight / renderHeight, 1.0f);

        return Math.Max((uint)MathF.Ceiling(8.0f * scaleX * scaleY), 8);
    }

    public static uint JitterPhaseCount(SuperResolutionDesc desc)
    {
        return JitterPhaseCount(desc.RenderWidth, desc.RenderHeight, desc.OutputWidth, desc.OutputHeight);
    }

    public static uint JitterPhaseCount(RayReconstructionDesc desc)
    {
        return JitterPhaseCount(desc.RenderWidth, desc.RenderHeight, desc.OutputWidth, desc.OutputHeight);
    }

    public static uint JitterPhaseCount(FrameGenerationDesc desc)
    {
        return JitterPhaseCount(desc.RenderWidth, desc.RenderHeight, desc.OutputWidth, desc.OutputHeight);
    }

    public static Vector2 JitterOffset(uint frameIndex, uint phaseCount)
    {
        if (phaseCount is 0)
        {
            return Vector2.Zero;
        }

        uint sampleIndex = (frameIndex % phaseCount) + 1;

        return new(Halton(sampleIndex, 2) - 0.5f, Halton(sampleIndex, 3) - 0.5f);
    }

    public static Vector2 JitterOffset(uint frameIndex, uint renderWidth, uint renderHeight, uint outputWidth, uint outputHeight)
    {
        return JitterOffset(frameIndex, JitterPhaseCount(renderWidth, renderHeight, outputWidth, outputHeight));
    }

    public static Vector2 JitterOffset(uint frameIndex, SuperResolutionDesc desc)
    {
        return JitterOffset(frameIndex, JitterPhaseCount(desc));
    }

    public static Vector2 JitterOffset(uint frameIndex, RayReconstructionDesc desc)
    {
        return JitterOffset(frameIndex, JitterPhaseCount(desc));
    }

    public static Vector2 JitterOffset(uint frameIndex, FrameGenerationDesc desc)
    {
        return JitterOffset(frameIndex, JitterPhaseCount(desc));
    }

    public static Matrix4x4 JitterProjection(Matrix4x4 projection, Vector2 jitterOffset, uint renderWidth, uint renderHeight)
    {
        if (renderWidth is 0 || renderHeight is 0)
        {
            return projection;
        }

        return projection * Matrix4x4.CreateTranslation(-2.0f * jitterOffset.X / renderWidth, 2.0f * jitterOffset.Y / renderHeight, 0.0f);
    }

    public static Matrix4x4 JitterProjection(Matrix4x4 projection, Vector2 jitterOffset, SuperResolutionDesc desc)
    {
        return JitterProjection(projection, jitterOffset, desc.RenderWidth, desc.RenderHeight);
    }

    public static Matrix4x4 JitterProjection(Matrix4x4 projection, Vector2 jitterOffset, RayReconstructionDesc desc)
    {
        return JitterProjection(projection, jitterOffset, desc.RenderWidth, desc.RenderHeight);
    }

    public static Matrix4x4 JitterProjection(Matrix4x4 projection, Vector2 jitterOffset, FrameGenerationDesc desc)
    {
        return JitterProjection(projection, jitterOffset, desc.RenderWidth, desc.RenderHeight);
    }

    public static (uint Width, uint Height) RenderSize(uint outputWidth, uint outputHeight, UpscalingQuality quality)
    {
        float scale = quality switch
        {
            UpscalingQuality.Native => 1.0f,
            UpscalingQuality.Quality => 1.5f,
            UpscalingQuality.Balanced => 1.7f,
            UpscalingQuality.Performance => 2.0f,
            UpscalingQuality.UltraPerformance => 3.0f,
            _ => 1.0f
        };

        return (ScaleDimension(outputWidth, scale), ScaleDimension(outputHeight, scale));
    }

    internal static UpscalingQuality Quality(uint renderWidth, uint renderHeight, uint outputWidth, uint outputHeight)
    {
        float scale = MathF.Sqrt((float)outputWidth * outputHeight / Math.Max(renderWidth * renderHeight, 1));

        if (scale <= 1.25f)
        {
            return UpscalingQuality.Native;
        }

        if (scale <= 1.6f)
        {
            return UpscalingQuality.Quality;
        }

        if (scale <= 1.85f)
        {
            return UpscalingQuality.Balanced;
        }

        if (scale <= 2.5f)
        {
            return UpscalingQuality.Performance;
        }

        return UpscalingQuality.UltraPerformance;
    }

    internal static bool IsFloat(PixelFormat pixelFormat)
    {
        return pixelFormat switch
        {
            PixelFormat.R16Float or
            PixelFormat.R32Float or
            PixelFormat.R16G16Float or
            PixelFormat.R32G32Float or
            PixelFormat.R9G9B9E5Float or
            PixelFormat.R11G11B10Float or
            PixelFormat.R16G16B16A16Float or
            PixelFormat.R32G32B32A32Float or
            PixelFormat.BC6HUFloat or
            PixelFormat.BC6HSFloat or
            PixelFormat.ASTC4x4Float or
            PixelFormat.ASTC5x5Float or
            PixelFormat.ASTC6x6Float or
            PixelFormat.ASTC8x8Float or
            PixelFormat.ASTC10x10Float or
            PixelFormat.ASTC12x12Float => true,

            _ => false
        };
    }

    internal static bool IsHdr(PixelFormat pixelFormat)
    {
        return pixelFormat is PixelFormat.R10G10B10A2UNorm || IsFloat(pixelFormat);
    }

    internal static bool IsDepthReversed(Matrix4x4 projection)
    {
        return DecomposePerspective(projection).DepthReversed;
    }

    internal static bool IsDepthInfinite(Matrix4x4 projection)
    {
        return DecomposePerspective(projection).DepthInfinite;
    }

    internal static bool IsOutputResolutionMotionVectors(Texture motionVectors, uint renderWidth, uint renderHeight)
    {
        return motionVectors.Desc.Width > renderWidth || motionVectors.Desc.Height > renderHeight;
    }

    internal static (Vector3 Position, Vector3 Up, Vector3 Right, Vector3 Forward) DecomposeCamera(Matrix4x4 view, Matrix4x4 projection)
    {
        Matrix4x4.Invert(view, out Matrix4x4 viewToWorld);

        Vector3 position = viewToWorld.Translation;
        Vector3 up = Vector3.Normalize(new(viewToWorld.M21, viewToWorld.M22, viewToWorld.M23));
        Vector3 right = Vector3.Normalize(new(viewToWorld.M11, viewToWorld.M12, viewToWorld.M13));
        Vector3 forward = new(viewToWorld.M31, viewToWorld.M32, viewToWorld.M33);
        forward = Vector3.Normalize(projection.M34 < 0.0f ? -forward : forward);

        return (position, up, right, forward);
    }

    internal static (float NearPlane, float FarPlane, float VerticalFieldOfViewInRadians, float AspectRatio, bool DepthReversed, bool DepthInfinite) DecomposePerspective(Matrix4x4 projection)
    {
        const float Epsilon = 1e-6f;

        float zeroDenominator = -projection.M33;
        float unitDenominator = projection.M34 - projection.M33;

        float zeroDepthDistance = MathF.Abs(zeroDenominator) <= Epsilon ? float.PositiveInfinity : MathF.Abs(projection.M43 / zeroDenominator);
        float unitDepthDistance = MathF.Abs(unitDenominator) <= Epsilon ? float.PositiveInfinity : MathF.Abs(projection.M43 / unitDenominator);

        bool depthReversed = zeroDepthDistance > unitDepthDistance;
        float nearPlane = MathF.Min(zeroDepthDistance, unitDepthDistance);
        float farPlane = MathF.Max(zeroDepthDistance, unitDepthDistance);
        bool depthInfinite = float.IsPositiveInfinity(farPlane);

        if (depthInfinite)
        {
            farPlane = MathF.Max(nearPlane * 10000.0f, 1e6f);
        }

        float verticalFieldOfViewInRadians = 2.0f * MathF.Atan(1.0f / MathF.Abs(projection.M22));
        float aspectRatio = MathF.Abs(projection.M22 / projection.M11);

        return (nearPlane, farPlane, verticalFieldOfViewInRadians, aspectRatio, depthReversed, depthInfinite);
    }

    private static uint ScaleDimension(uint size, float scale)
    {
        return size is 0 ? 0 : Math.Max((uint)MathF.Floor((size / scale) + 0.5f), 1);
    }

    private static float Halton(uint index, uint radix)
    {
        float result = 0.0f;
        float fraction = 1.0f;

        while (index > 0)
        {
            fraction /= radix;
            result += fraction * (index % radix);
            index /= radix;
        }

        return result;
    }
}
