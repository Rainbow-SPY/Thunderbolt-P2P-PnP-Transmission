
namespace Chiimiko.Thunderbolt.PnP.Diagnostics;

public sealed class DiagnosticService
{
    private readonly string _dataDirectory;

    public DiagnosticService(string dataDirectory)
    {
        _dataDirectory = dataDirectory;
        Directory.CreateDirectory(Path.Combine(_dataDirectory, "Diagnostics"));
    }

    public async Task<string> WriteAsync(
        Exception exception,
        CancellationToken cancellationToken = default)
    {
        var directory = Path.Combine(_dataDirectory, "Diagnostics");
        Directory.CreateDirectory(directory);

        var report = new
        {
            Time = DateTimeOffset.UtcNow,
            ExceptionType = exception.GetType().FullName,
            exception.Message,
            exception.StackTrace,
            Context = exception is TbFailureException failure ? failure.Context : null,
            InnerException = exception.InnerException is null
                ? null
                : new
                {
                    Type = exception.InnerException.GetType().FullName,
                    exception.InnerException.Message,
                    exception.InnerException.StackTrace
                },
            Environment = new
            {
                Environment.MachineName,
                Environment.OSVersion,
                Environment.Version,
                Environment.Is64BitOperatingSystem,
                Environment.Is64BitProcess
            }
        };

        var fileName = $"tbpnp-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.json";
        var path = Path.Combine(directory, fileName);

        await File.WriteAllTextAsync(
            path,
            JsonConvert.SerializeObject(report, Formatting.Indented),
            new UTF8Encoding(false),
            cancellationToken);

        return path;
    }
}
