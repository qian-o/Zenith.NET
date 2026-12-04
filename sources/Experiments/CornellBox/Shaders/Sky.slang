#include "Common/Sky.slang"

struct SkyConstants
{
    private uint4 Config;

    SceneEnvironment Environment;

    DescriptorHandle<Texture2D<float4>> SourceMip;

    DescriptorHandle<WTexture2D<float4>> Destination;

    DescriptorHandle<SamplerState> LinearSampler;

    property uint Width
    {
        get {
            return Config.x;
        }
    }

    property uint Height
    {
        get {
            return Config.y;
        }
    }

    property float ConeAngle
    {
        get {
            return asfloat(Config.z);
        }
    }
};

ConstantBuffer<SkyConstants> sky;

[shader("compute")]
[numthreads(8, 8, 1)]
void BakeSkyMip0CS(uint3 dispatchThreadId: SV_DispatchThreadID)
{
    uint2 pixel = dispatchThreadId.xy;
    if (pixel.x >= sky.Width || pixel.y >= sky.Height)
    {
        return;
    }

    float2 uv = (float2(pixel) + 0.5) / float2(sky.Width, sky.Height);
    float3 dir = EquirectUVToDirection(uv);
    float3 color = EvaluateSky(dir, sky.Environment, 0.0, true);
    float luma = Luminance(color);
    if (luma > 28.0)
    {
        color *= (28.0 + 8.0 * (luma - 28.0) / (8.0 + (luma - 28.0))) / luma;
    }

    sky.Destination.Store(pixel, float4(color, 1.0));
}

[shader("compute")]
[numthreads(8, 8, 1)]
void PrefilterSkyMipCS(uint3 dispatchThreadId: SV_DispatchThreadID)
{
    uint2 pixel = dispatchThreadId.xy;
    if (pixel.x >= sky.Width || pixel.y >= sky.Height)
    {
        return;
    }

    float2 uv = (float2(pixel) + 0.5) / float2(sky.Width, sky.Height);
    float3 dir = EquirectUVToDirection(uv);
    float3 tangent;
    float3 bitangent;
    BuildOrthonormalBasis(dir, tangent, bitangent);

    float3 sum = sky.SourceMip.SampleLevel(sky.LinearSampler, uv, 0).rgb * 1.5;
    float weightSum = 1.5;
    float coneSin = sky.ConeAngle;

    [loop]
    for (int i = 0; i < 16; i++)
    {
        float u = (float(i) + 0.5) * (1.0 / 16.0);
        float phi = float(i) * 2.39996323;
        float s = coneSin * sqrt(u);
        float c = sqrt(max(1.0 - s * s, 0.0));
        float3 sampleDir = normalize(dir * c + (tangent * cos(phi) + bitangent * sin(phi)) * s);
        float w = (1.0 - 0.65 * u) * c;
        sum += sky.SourceMip.SampleLevel(sky.LinearSampler, DirectionToEquirectUV(sampleDir), 0).rgb * w;
        weightSum += w;
    }

    sky.Destination.Store(pixel, float4(sum / weightSum, 1.0));
}
