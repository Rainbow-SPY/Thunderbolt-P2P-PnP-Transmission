
namespace Chiimiko.Thunderbolt.PnP.Identity;

public sealed class TrustedPeerStore
{
    private readonly string _path;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _sync = new();
    private Dictionary<Guid, TrustedPeerInfo> _peers = [];
    private bool _initialized;

    public TrustedPeerStore(string dataDirectory) =>
        _path = Path.Combine(dataDirectory, "Config", "TrustedPeers.json");

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            if (_initialized)
                return;

            if (File.Exists(_path))
            {
                var json = await File.ReadAllTextAsync(_path, cancellationToken);
                var peers = JsonConvert.DeserializeObject<Dictionary<Guid, TrustedPeerInfo>>(
                    json,
                    JsonDefaults.Settings);

                lock (_sync)
                    _peers = peers ?? [];
            }

            _initialized = true;
        }
        finally
        {
            _gate.Release();
        }
    }

    public bool IsTrusted(Guid machineId, string fingerprint)
    {
        lock (_sync)
            return _peers.TryGetValue(machineId, out var peer) &&
                   peer.Fingerprint.Equals(fingerprint, StringComparison.OrdinalIgnoreCase);
    }

    public bool IsTrustedFingerprint(string fingerprint)
    {
        lock (_sync)
            return _peers.Values.Any(peer =>
                peer.Fingerprint.Equals(fingerprint, StringComparison.OrdinalIgnoreCase));
    }

    public async Task TrustAsync(
        PeerSnapshot peer,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var snapshot = new Dictionary<Guid, TrustedPeerInfo>();

            lock (_sync)
            {
                _peers[peer.MachineId] = new TrustedPeerInfo(
                    peer.MachineId,
                    peer.MachineName,
                    peer.CertificateFingerprint,
                    DateTimeOffset.UtcNow);

                snapshot = new Dictionary<Guid, TrustedPeerInfo>(_peers);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

            await File.WriteAllTextAsync(
                _path,
                JsonConvert.SerializeObject(snapshot, JsonDefaults.Settings),
                new UTF8Encoding(false),
                cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }
}
