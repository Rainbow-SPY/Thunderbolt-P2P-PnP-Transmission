namespace Chiimiko.Thunderbolt.PnP.Models;

public sealed record TrustedPeerInfo(
    Guid MachineId,
    string MachineName,
    string Fingerprint,
    DateTimeOffset PairedAt);
