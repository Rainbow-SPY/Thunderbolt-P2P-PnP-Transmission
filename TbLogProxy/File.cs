namespace Chiimiko.Thunderbolt.PnP.LogProxy;

/// <inheritdoc cref="System.IO.File"/>
public class File : ILogs
{
    /// <inheritdoc cref="System.IO.File.WriteAllText(string,string,Encoding)"/>
    public static void WriteAllText(string path, string? content, Encoding encoding)
    {
        ArgumentNullException.ThrowIfNull(encoding);
        ILogs.Info($"Write texts in \"{path}\" with \"{encoding.WebName}\" encoding", "[FileSystem]", "[Write]");
        System.IO.File.WriteAllText(path, content, encoding);
    }

    /// <inheritdoc cref="System.IO.File.WriteAllTextAsync(string,string,Encoding,CancellationToken)"/>
    public static Task WriteAllTextAsync(string path, string? content, Encoding encoding,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(encoding);
        ILogs.Info($"Async write texts in \"{path}\" with \"{encoding.WebName}\" encoding", "[FileSystem]", "[Write]");
        return System.IO.File.WriteAllTextAsync(path, content, encoding, cancellationToken);
    }

    /// <inheritdoc cref="System.IO.File.ReadAllText(string)"/>
    public static string ReadAllText(string path)
    {
        ILogs.Info("", "[FileSystem]", "[Read]");
        return System.IO.File.ReadAllText(path);
    }

    /// <inheritdoc cref="System.IO.File.ReadAllTextAsync(string,CancellationToken)"/>
    public static async Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken)
    {
        ILogs.Info("", "[FileSystem]", "[ReadAsync]");
        return await System.IO.File.ReadAllTextAsync(path, cancellationToken);
    }

    /// <inheritdoc cref="System.IO.File.Exists(string)"/>
    public static bool Exists(string path)
    {
        ILogs.Info("", "[FileSystem]", "[Exists]");
        return System.IO.File.Exists(path);
    }

    /// <inheritdoc cref="System.IO.File.Delete(string)"/>
    public static void Delete(string path)
    {
        ILogs.Info("", "[FileSystem]", "[Delete]");
        System.IO.File.Delete(path);
    }

    /// <inheritdoc cref="System.IO.File.Move(string,string)"/>
    public static void Move(string source, string destination)
    {
        ILogs.Info("", "[FileSystem]", "[Move]");
        System.IO.File.Move(source, destination);
    }
}