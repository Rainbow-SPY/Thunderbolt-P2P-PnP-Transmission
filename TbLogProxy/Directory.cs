namespace Chiimiko.Thunderbolt.PnP.LogProxy;

/// <inheritdoc cref="System.IO.Directory"/>
public class Directory : ILogs
{
    /// <inheritdoc cref="System.IO.Directory.GetParent"/>
    public static DirectoryInfo? GetParent(string path)
    {
        ILogs.Info("Get parent directory information", "[FileSystem]", "[GetDirectory]");
        return System.IO.Directory.GetParent(path);
    }

    /// <inheritdoc cref="System.IO.Directory.CreateDirectory(string)"/>
    public static DirectoryInfo CreateDirectory(string path)
    {
        var exists = Path.Exists(path);
        ILogs.Info(exists ? $"Open directory: {path}" : $"Create directory: {path}", "[FileSystem]",
            exists ? "[OpenDirectory]" : "[CreateDirectory]");
        return System.IO.Directory.CreateDirectory(path);
    }
}