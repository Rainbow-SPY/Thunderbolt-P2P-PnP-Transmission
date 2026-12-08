namespace Chiimiko.Thunderbolt.UI.Data;

public sealed record AppPaths(
    string RootDirectory,
    string DataDirectory,
    string WebView2Directory)
{
    public static AppPaths Create()
    {
        var applicationDirectory = Path.GetFullPath(AppContext.BaseDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        var rootDirectory = Directory.GetParent(applicationDirectory)?.FullName
            ?? applicationDirectory;

        var dataDirectory = CanWrite(rootDirectory)
            ? Path.Combine(rootDirectory, "Data")
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Chiimiko",
                "ThunderboltPnP",
                "Data");

        return new AppPaths(
            rootDirectory,
            dataDirectory,
            Path.Combine(dataDirectory, "WebView2"));
    }

    private static bool CanWrite(string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);

            var path = Path.Combine(directory, $".{Guid.NewGuid():N}.tmp");

            using (new FileStream(
                       path,
                       FileMode.CreateNew,
                       FileAccess.Write,
                       FileShare.None))
            {
            }

            File.Delete(path);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
