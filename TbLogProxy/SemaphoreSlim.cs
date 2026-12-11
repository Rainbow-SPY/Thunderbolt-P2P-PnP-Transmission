namespace Chiimiko.Thunderbolt.PnP.LogProxy;

public partial class SemaphoreSlim(int initialCount, int maxCount) : IDisposable
{
    private readonly System.Threading.SemaphoreSlim _inner = new(initialCount, maxCount);

    /// <inheritdoc cref="System.Threading.SemaphoreSlim.Release()"/>
    public int Release()
    {
        ILogs.Info("Release SemaphoreSlim object once.", "[MutiThreads]", "[SemaphoreSlim]");
        return _inner.Release();
    }

    /// <inheritdoc cref="System.Threading.SemaphoreSlim.WaitAsync(CancellationToken)"/>
    public Task WaitAsync(CancellationToken cancellationToken)
        => _inner.WaitAsync(cancellationToken);

    /// <inheritdoc cref="System.Threading.SemaphoreSlim.Dispose()"/> 
    public void Dispose()
    {
        ILogs.Info("Dispose SemaphoreSlim object.", "[MutiThreads]", "[SemaphoreSlim]");
        GC.SuppressFinalize(this);
    }
}