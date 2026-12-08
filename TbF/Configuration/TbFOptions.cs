namespace Chiimiko.Thunderbolt.PnP.Configuration;

public sealed record TbFOptions(
    string DataDirectory,
    int DiscoveryPort = 39841,
    int TransferPort = 39842,
    int DiscoveryTimeoutMilliseconds = 2600,
    int TransferDecisionTimeoutSeconds = 120);
