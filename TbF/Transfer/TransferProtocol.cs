namespace Chiimiko.Thunderbolt.PnP.Transfer;

internal static class TransferProtocol
{
    private const int MaximumHeaderLength = 1_048_576;

    internal static async Task WriteJsonAsync<T>(
        Stream stream,
        T value,
        CancellationToken cancellationToken)
    {
        var payload = Encoding.UTF8.GetBytes(
            JsonConvert.SerializeObject(value, JsonDefaults.Settings));
        var header = new byte[sizeof(int)];

        BinaryPrimitives.WriteInt32BigEndian(header, payload.Length);

        await stream.WriteAsync(header.AsMemory(), cancellationToken);
        await stream.WriteAsync(payload.AsMemory(), cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    internal static async Task<T> ReadJsonAsync<T>(
        Stream stream,
        CancellationToken cancellationToken)
    {
        var header = new byte[sizeof(int)];
        await stream.ReadExactlyAsync(header.AsMemory(), cancellationToken);

        var length = BinaryPrimitives.ReadInt32BigEndian(header);

        if (length is <= 0 or > MaximumHeaderLength)
            throw new InvalidDataException("传输协议头长度无效。");

        var payload = new byte[length];
        await stream.ReadExactlyAsync(payload.AsMemory(), cancellationToken);

        var value = JsonConvert.DeserializeObject<T>(
            Encoding.UTF8.GetString(payload),
            JsonDefaults.Settings);

        return value is null
            ? throw new InvalidDataException("传输协议头无法解析。")
            : value;
    }

    internal static async Task WriteByteAsync(
        Stream stream,
        byte value,
        CancellationToken cancellationToken)
    {
        var bytes = new[] { value };

        await stream.WriteAsync(bytes.AsMemory(), cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    internal static async Task<byte> ReadByteAsync(
        Stream stream,
        CancellationToken cancellationToken)
    {
        var bytes = new byte[1];
        await stream.ReadExactlyAsync(bytes.AsMemory(), cancellationToken);
        return bytes[0];
    }
}
