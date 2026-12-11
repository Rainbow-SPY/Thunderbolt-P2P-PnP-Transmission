namespace Chiimiko.Thunderbolt.PnP.Hardware;

public sealed class HardwareInspectionService
{
    private readonly PnpDeviceInspector _pnp = new();
    private readonly NetworkAdapterInspector _network = new();

    public async Task<HardwareSnapshot> InspectAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var devices = await PnpDeviceInspector.InspectAsync(cancellationToken);
            var p2pDevices = devices.Where(device => device.IsUsb4P2PAdapter).ToArray();
            var adapters = NetworkAdapterInspector.Inspect(p2pDevices);

            return new HardwareSnapshot(
                DateTimeOffset.UtcNow,
                devices,
                adapters);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            ILogs.Error("USB device inspection failed", "[Device]");
            throw new TbFailureException(
                "USB4 设备检查失败。",
                FailureContext.Create(
                    FailureStage.HardwareInspection,
                    nameof(InspectAsync),
                    ("MachineName", Environment.MachineName)),
                exception);
        }
    }
}
