struct VSOutput
{
    float4 Position : SV_POSITION;

    float2 UV : TEXCOORD0;
};

struct Constants
{
    uint Width;

    uint Height;

    uint UseRgba;

    uint Padding;

    DescriptorHandle<Texture2D<float4>> Source;

    DescriptorHandle<RWStructuredBuffer<uint>> Destination;

    DescriptorHandle<SamplerState> Sampler;
};

ConstantBuffer<Constants> constants;

[shader("compute")]
[numthreads(8, 8, 1)]
void BlitBufferCS(uint3 dispatchThreadId: SV_DispatchThreadID)
{
    uint2 pixel = dispatchThreadId.xy;
    if (pixel.x >= constants.Width || pixel.y >= constants.Height)
    {
        return;
    }

    float2 uv = (float2(pixel) + 0.5) / float2(constants.Width, constants.Height);
    float4 color = constants.Source.SampleLevel(constants.Sampler, uv, 0.0);
    uint3 channels = uint3(saturate(color.rgb) * 255.0 + 0.5);
    uint packed = constants.UseRgba != 0u ? (channels.r | (channels.g << 8u) | (channels.b << 16u) | 0xFF000000u)
                                          : (channels.b | (channels.g << 8u) | (channels.r << 16u) | 0xFF000000u);

    constants.Destination[(pixel.y * constants.Width) + pixel.x] = packed;
}

[shader("vertex")]
VSOutput BlitTextureVS(uint vertexId: SV_VertexID)
{
    float2 uv = float2((vertexId << 1u) & 2u, vertexId & 2u);

    VSOutput output;
    output.Position = float4((uv * float2(2.0, -2.0)) + float2(-1.0, 1.0), 0.0, 1.0);
    output.UV = uv;

    return output;
}

[shader("fragment")]
float4 BlitTextureFS(VSOutput input) : SV_TARGET
{
    return float4(constants.Source.SampleLevel(constants.Sampler, input.UV, 0.0).rgb, 1.0);
}
