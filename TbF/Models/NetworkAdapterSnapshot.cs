namespace Chiimiko.Thunderbolt.PnP.Models;

public sealed record NetworkAdapterSnapshot(
    string Id,
    string Name,
    string Description,
    string IPv4Address,
    string SubnetMask,
    string BroadcastAddress,
    bool IsOperational);
