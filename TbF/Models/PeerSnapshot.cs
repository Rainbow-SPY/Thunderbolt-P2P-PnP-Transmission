namespace Chiimiko.Thunderbolt.PnP.Models;

public sealed record PeerSnapshot(
    Guid MachineId,
    string MachineName,
    string IPv4Address,
    int TransferPort,
    bool HasUsb4HostRouter,
    bool HasUsb4P2PAdapter,
    bool HasUsb4NetworkInterface,
    string CertificateFingerprint,
    string PairingCode,
    bool IsTrusted,
    DateTimeOffset LastSeen)
{
    public bool IsReady =>
        HasUsb4HostRouter &&
        HasUsb4P2PAdapter &&
        HasUsb4NetworkInterface;
}
