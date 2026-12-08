namespace Chiimiko.Thunderbolt.PnP.Models;

public enum FailureStage
{
    HardwareInspection,
    IdentityInitialization,
    PeerDiscovery,
    Pairing,
    TransferConnection,
    TransferNegotiation,
    TransferReceive,
    TransferSend,
    Diagnostics
}
