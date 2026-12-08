namespace Chiimiko.Thunderbolt.PnP.Models;

public sealed record PreflightResult(
    HardwareSnapshot Local,
    IReadOnlyList<PeerSnapshot> Peers,
    DateTimeOffset CompletedAt)
{
    public bool CanTransfer =>
        Local.IsReady &&
        Peers.Any(peer => peer is { IsReady: true, IsTrusted: true });
}
