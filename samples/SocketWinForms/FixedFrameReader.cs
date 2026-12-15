using InduLink.Abstractions;
using InduLink.Protocols.Socket;
using InduLink.Transport;

namespace ProtocolSample;

internal sealed class FixedFrameReader : ISocketProtocolAdapter
{
    public async Task<DataValue> ReadAsync(
        ITransportClient transport, ReadRequest request, CancellationToken token)
    {
        // TCP 一次接收可能只有半帧，必须按约定长度读满。
        var bytes = await transport.ReceiveExactAsync(request.Length, token);
        return new DataValue(request.Address, request.DataType, bytes, bytes,
            QualityStatus.Good, DateTimeOffset.UtcNow, null);
    }

    public Task WriteAsync(ITransportClient transport, WriteRequest request, CancellationToken token)
    {
        throw new NotSupportedException("本示例只接收定长帧。");
    }
}
