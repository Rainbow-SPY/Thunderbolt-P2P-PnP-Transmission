namespace Chiimiko.Thunderbolt.PnP.Identity;

public sealed class MachineIdentity(
    Guid machineId,
    string machineName,
    X509Certificate2 certificate,
    string fingerprint)
    : IDisposable
{
    public Guid MachineId { get; } = machineId;
    public string MachineName { get; } = machineName;
    public X509Certificate2 Certificate { get; } = certificate;
    public string Fingerprint { get; } = fingerprint;

    public void Dispose() => Certificate.Dispose();
}
