using System.Numerics;
using System.Runtime.InteropServices;

namespace CornellBox.Models;

[StructLayout(LayoutKind.Explicit, Size = 96)]
internal struct SceneEnvironment
{
    private const uint FlagIsPaused = 1u << 0;
    private const uint FlagIsLunarDisk = 1u << 1;

    [FieldOffset(0)]
    public Vector3 KeyLightDirection;

    [FieldOffset(12)]
    public float KeyLightCosRadius;

    [FieldOffset(16)]
    public Vector3 KeyLightIrradiance;

    [FieldOffset(28)]
    public float SoftKeyCosRadius;

    [FieldOffset(32)]
    public Vector3 SkyZenithColor;

    [FieldOffset(44)]
    public float CloudCoverage;

    [FieldOffset(48)]
    public Vector3 SkyHorizonColor;

    [FieldOffset(60)]
    public float StarIntensity;

    [FieldOffset(64)]
    public Vector3 CeilingLightRadiance;

    [FieldOffset(76)]
    public float NightLightIntensity;

    [FieldOffset(80)]
    public float ElapsedSeconds;

    [FieldOffset(84)]
    public float SunAtmosphereFactor;

    [FieldOffset(88)]
    public float Exposure;

    [FieldOffset(92)]
    public uint EnvironmentFlags;

    public static SceneEnvironment Create(AtmospherePreset preset, float elapsedSeconds, bool isPaused)
    {
        uint flags = isPaused ? FlagIsPaused : 0u;

        return preset switch
        {
            AtmospherePreset.Day => new()
            {
                KeyLightDirection = Vector3.Normalize(new(0.44068358f, 0.52080786f, -0.73113406f)),
                KeyLightCosRadius = 0.9996875f,
                KeyLightIrradiance = new(6.40f, 5.25f, 4.10f),
                SoftKeyCosRadius = 0.9992f,
                SkyZenithColor = new(0.036f, 0.130f, 0.440f),
                CloudCoverage = 0.42f,
                SkyHorizonColor = new(0.30f, 0.50f, 0.78f),
                StarIntensity = 0.0f,
                CeilingLightRadiance = new(11.5f, 11.2f, 10.5f),
                NightLightIntensity = 0.0f,
                ElapsedSeconds = elapsedSeconds,
                SunAtmosphereFactor = 1.0f,
                Exposure = 0.85f,
                EnvironmentFlags = flags
            },

            AtmospherePreset.Sunset => new()
            {
                KeyLightDirection = Vector3.Normalize(new(-0.398f, 0.125f, 0.909f)),
                KeyLightCosRadius = 0.99966f,
                KeyLightIrradiance = new(7.20f, 2.95f, 0.92f),
                SoftKeyCosRadius = 0.9988f,
                SkyZenithColor = new(0.042f, 0.078f, 0.265f),
                CloudCoverage = 0.48f,
                SkyHorizonColor = new(0.88f, 0.36f, 0.13f),
                StarIntensity = 0.08f,
                CeilingLightRadiance = new(18.5f, 15.6f, 11.2f),
                NightLightIntensity = 0.48f,
                ElapsedSeconds = elapsedSeconds,
                SunAtmosphereFactor = 0.42f,
                Exposure = 0.96f,
                EnvironmentFlags = flags
            },

            AtmospherePreset.Night => new()
            {
                KeyLightDirection = Vector3.Normalize(new(0.380f, 0.200f, 0.903f)),
                KeyLightCosRadius = 0.99968f,
                KeyLightIrradiance = new(0.56f, 0.82f, 1.34f),
                SoftKeyCosRadius = 0.99935f,
                SkyZenithColor = new(0.0075f, 0.015f, 0.042f),
                CloudCoverage = 0.22f,
                SkyHorizonColor = new(0.024f, 0.044f, 0.095f),
                StarIntensity = 1.0f,
                CeilingLightRadiance = new(15.0f, 12.2f, 8.6f),
                NightLightIntensity = 1.0f,
                ElapsedSeconds = elapsedSeconds,
                SunAtmosphereFactor = 0.0f,
                Exposure = 1.16f,
                EnvironmentFlags = flags | FlagIsLunarDisk
            },

            _ => default
        };
    }
}
