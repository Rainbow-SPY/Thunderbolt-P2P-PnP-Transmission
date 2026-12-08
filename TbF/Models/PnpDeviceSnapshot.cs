namespace Chiimiko.Thunderbolt.PnP.Models;

public sealed record PnpDeviceSnapshot(
    string InstanceId,
    string FriendlyName,
    string? ServiceName,
    string? Status,
    int ProblemCode,
    string[] CompatibleIds,
    string[] HardwareIds,
    bool IsUsb4HostRouter,
    bool IsUsb4P2PAdapter)
{
    public bool IsHealthy =>
        ProblemCode == 0 &&
        (Status is null || Status.Equals("OK", StringComparison.OrdinalIgnoreCase));
}
