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
        var header = new byte[4];

        BinaryPrimitives.WriteInt32BigEndian(header, payload.Length);
        ILogs.Info($"Write payload length to 4-bytes array in header of in the stream: {payload.Length.GetSizeUnit()}",
            "[Memory]",
            "[TransferProtocol]");

        await stream.WriteAsync(header.AsMemory(), cancellationToken);
        ILogs.Info($"Write size of payload as array as header in stream in memory: {header.Length.GetSizeUnit()}",
            "[Memory]", "[TransferProtocol]");
        await stream.WriteAsync(payload.AsMemory(), cancellationToken);
        ILogs.Info($"Write payload body in memory: {payload.Length.GetSizeUnit()}", "[Memory]", "[TransferProtocol]");
        await stream.FlushAsync(cancellationToken);
        ILogs.Info("Flush stream in memory.", "[Memory]", "[TransferProtocol]");
    }

    private static string GetSizeUnit(this int size)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = size;
        var index = 0;

        while (value >= 1024 && units.Length - 1 > index)
        {
            value /= 1024;
            index++;
        }

        return $"{value:0.##} {units[index]}";
    }

    internal static async Task<T> ReadJsonAsync<T>(
        Stream stream,
        CancellationToken cancellationToken)
    {
        var header = new byte[4];
        await stream.ReadExactlyAsync(header.AsMemory(), cancellationToken);
        ILogs.Info("Read 4-bytes array in header of in the stream", "[Memory]", "[TransferProtocol]");
        var length = BinaryPrimitives.ReadInt32BigEndian(header);
        ILogs.Info("Read header array as int32 big endian", "[Memory]", "[TransferProtocol]");
        if (length is <= 0 or > MaximumHeaderLength)
        {
            var a = new InvalidDataException("传输协议头长度无效。");
            ILogs.Error($"TransferProtocol header array is invalid: {a.Message}", "[Memory]", "[TransferProtocol]");
            throw a;
        }

        var payload = new byte[length];
        await stream.ReadExactlyAsync(payload.AsMemory(), cancellationToken);
        ILogs.Info("Read payload body in memory.", "[Memory]", "[TransferProtocol]");
        var value = JsonConvert.DeserializeObject<T>(
            Encoding.UTF8.GetString(payload),
            JsonDefaults.Settings);
        ILogs.Info("Deserialize payload body in memory as camelcase resolver & none formatting.", "[Memory]",
            "[TransferProtocol]");
        
        if (value is not null)
            return value;
        var b = new InvalidDataException("传输协议头无法解析。");
        ILogs.Error($"TransferProtocol header is invalid: {b.Message}", "[Memory]", "[TransferProtocol]");
        throw b;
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