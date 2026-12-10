namespace Chiimiko.Thunderbolt.PnP.LogProxy;

/// <inheritdoc cref="System.Threading.PeriodicTimer" />
public class PeriodicTimer : IDisposable
{
    private readonly System.Threading.PeriodicTimer _inner;

    /// <inheritdoc cref="System.Threading.PeriodicTimer"/>
    public PeriodicTimer(TimeSpan period)
    {
        ILogs.Info("", "[PeriodicTimer]", $"[Constructor] period={period}");
        _inner = new System.Threading.PeriodicTimer(period);
    }

    /// <inheritdoc cref="System.Threading.PeriodicTimer.Period"/>
    public TimeSpan Period => _inner.Period;

    /// <inheritdoc cref="System.Threading.PeriodicTimer.WaitForNextTickAsync"/>
    public ValueTask<bool> WaitForNextTickAsync(CancellationToken cancellationToken = default)
        => _inner.WaitForNextTickAsync(cancellationToken);

    /// <inheritdoc cref="IDisposable.Dispose"/>
    public void Dispose()
    {
        ILogs.Info("", "[PeriodicTimer]", "[Dispose]");
        GC.SuppressFinalize(this);
    }
}