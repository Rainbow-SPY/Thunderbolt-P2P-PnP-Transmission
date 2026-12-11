
namespace Chiimiko.Thunderbolt.PnP;

public sealed class TbF : IAsyncDisposable
{
    private readonly TbFOptions _options;
    private readonly SemaphoreSlim _inspectionGate = new(1, 1);
    private readonly HardwareInspectionService _hardware = new();
    private readonly PeerDiscoveryService _discovery = new();
    private readonly DiagnosticService _diagnostics;
    private readonly MachineIdentity _identity;
    private readonly TrustedPeerStore _trustedPeers;
    private readonly TransferService _transfer;
    private readonly ConcurrentDictionary<Guid, PeerSnapshot> _peers = new();

    private HardwareSnapshot? _local;

    public TbF(TbFOptions options)
    {
        _options = options;
        Directory.CreateDirectory(options.DataDirectory);

        _diagnostics = new DiagnosticService(options.DataDirectory);

        try
        {
            _identity = IdentityService.GetOrCreate(options.DataDirectory);
        }
        catch (Exception exception)
        {
            ILogs.Error($"initialize failed: {exception.Message} \r\n\t{exception.StackTrace}\r\n\t{exception.InnerException}","[Initialization]","[Identity]");
            throw new TbFailureException(
                "本机身份初始化失败。",
                FailureContext.Create(
                    FailureStage.IdentityInitialization,
                    nameof(IdentityService.GetOrCreate),
                    ("DataDirectory", options.DataDirectory)),
                exception);
        }

        _trustedPeers = new TrustedPeerStore(options.DataDirectory);

        _transfer = new TransferService(
            _identity,
            _trustedPeers,
            _diagnostics,
            options.DataDirectory,
            options.TransferPort,
            options.TransferDecisionTimeoutSeconds);
    }

    public event EventHandler<IncomingTransferEventArgs>? IncomingTransferRequested
    {
        add => _transfer.IncomingTransferRequested += value;
        remove => _transfer.IncomingTransferRequested -= value;
    }

    public event EventHandler<TransferProgressEventArgs>? TransferProgressChanged
    {
        add => _transfer.TransferProgressChanged += value;
        remove => _transfer.TransferProgressChanged -= value;
    }

    public event EventHandler<TransferCompletedEventArgs>? TransferCompleted
    {
        add => _transfer.TransferCompleted += value;
        remove => _transfer.TransferCompleted -= value;
    }

    public async Task<PreflightResult> InspectAsync(
        CancellationToken cancellationToken = default)
    {
        await _inspectionGate.WaitAsync(cancellationToken);

        try
        {
            await _trustedPeers.InitializeAsync(cancellationToken);

            var local = await _hardware.InspectAsync(cancellationToken);

            await _transfer.EnsureListenersAsync(
                local.NetworkAdapters,
                cancellationToken);

            var peers = local.HasUsb4NetworkInterface
                ? await _discovery.DiscoverAsync(
                    local,
                    _identity,
                    _trustedPeers,
                    _options.DiscoveryPort,
                    _options.TransferPort,
                    _options.DiscoveryTimeoutMilliseconds,
                    cancellationToken)
                : [];

            _local = local;
            _peers.Clear();

            foreach (var peer in peers)
                _peers[peer.MachineId] = peer;

            return new PreflightResult(
                local,
                peers,
                DateTimeOffset.UtcNow);
        }
        catch (TbFailureException exception)
        {
            try
            {
                await _diagnostics.WriteAsync(exception, CancellationToken.None);
            }
            catch
            {
            }

            throw;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var failure = new TbFailureException(
                "设备预检失败。",
                FailureContext.Create(
                    FailureStage.PeerDiscovery,
                    nameof(InspectAsync),
                    ("MachineName", Environment.MachineName)),
                exception);

            try
            {
                await _diagnostics.WriteAsync(failure, CancellationToken.None);
            }
            catch
            {
            }

            throw failure;
        }
        finally
        {
            _inspectionGate.Release();
        }
    }

    public async Task TrustPeerAsync(
        Guid machineId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!_peers.TryGetValue(machineId, out var peer))
                throw new InvalidOperationException("未找到对端设备。");

            if (!peer.IsReady)
                throw new InvalidOperationException("对端设备未通过 USB4 检测。");

            await _trustedPeers.TrustAsync(peer, cancellationToken);
            _peers[machineId] = peer with { IsTrusted = true };
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var failure = new TbFailureException(
                "设备配对失败。",
                FailureContext.Create(
                    FailureStage.Pairing,
                    nameof(TrustPeerAsync),
                    ("PeerMachineId", machineId)),
                exception);

            try
            {
                await _diagnostics.WriteAsync(failure, CancellationToken.None);
            }
            catch
            {
            }

            throw failure;
        }
    }

    public async Task<TransferResult> SendFilesAsync(
        Guid machineId,
        IReadOnlyList<string> paths,
        CancellationToken cancellationToken = default)
    {
        if (_local?.IsReady is not true)
            throw new InvalidOperationException("本机 USB4 检测尚未通过。");

        if (!_peers.TryGetValue(machineId, out var peer) ||
            !peer.IsReady ||
            !peer.IsTrusted)
            throw new InvalidOperationException("对端设备尚未完成检测或配对。");

        try
        {
            return await _transfer.SendAsync(peer, paths, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var failure = new TbFailureException(
                "文件传输失败。",
                FailureContext.Create(
                    FailureStage.TransferSend,
                    nameof(SendFilesAsync),
                    ("PeerMachineId", machineId),
                    ("PeerAddress", peer.IPv4Address)),
                exception);

            try
            {
                await _diagnostics.WriteAsync(failure, CancellationToken.None);
            }
            catch
            {
            }

            throw failure;
        }
    }

    public bool DecideTransfer(Guid transferId, bool accepted) =>
        _transfer.Decide(transferId, accepted);

    public async ValueTask DisposeAsync()
    {
        await _transfer.DisposeAsync();
        _identity.Dispose();
        _inspectionGate.Dispose();
    }
}
