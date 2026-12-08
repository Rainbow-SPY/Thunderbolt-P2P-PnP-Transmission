namespace Chiimiko.Thunderbolt.PnP.Models;

public sealed record HardwareSnapshot(
    DateTimeOffset InspectedAt,
    IReadOnlyList<PnpDeviceSnapshot> Devices,
    IReadOnlyList<NetworkAdapterSnapshot> NetworkAdapters)
{
    public IReadOnlyList<PnpDeviceSnapshot> Usb4HostRouters =>
        [.. Devices.Where(device => device.IsUsb4HostRouter)];

    public IReadOnlyList<PnpDeviceSnapshot> Usb4P2PAdapters =>
        [.. Devices.Where(device => device.IsUsb4P2PAdapter)];

    public bool HasUsb4HostRouter =>
        Usb4HostRouters.Any(device => device.IsHealthy);

    public bool HasUsb4P2PAdapter =>
        Usb4P2PAdapters.Any(device => device.IsHealthy);

    public bool HasUsb4NetworkInterface =>
        NetworkAdapters.Any(adapter => adapter.IsOperational);

    public bool IsReady =>
        HasUsb4HostRouter &&
        HasUsb4P2PAdapter &&
        HasUsb4NetworkInterface;
}
