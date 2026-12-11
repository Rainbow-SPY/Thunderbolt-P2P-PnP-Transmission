namespace Chiimiko.Thunderbolt.PnP.Hardware;

public sealed class PnpDeviceInspector
{
    public static Task<IReadOnlyList<PnpDeviceSnapshot>> InspectAsync(
        CancellationToken cancellationToken = default) =>
        Task.Run(ReadDevices, cancellationToken);

    private static IReadOnlyList<PnpDeviceSnapshot> ReadDevices()
    {
        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, PNPDeviceID, Service, Status, ConfigManagerErrorCode, CompatibleID, HardwareID FROM Win32_PnPEntity");
        ILogs.Info("Enumerating devices from a new Management Server", "[Devices]", "[EnumerateDevices]");
        using var collection = searcher.Get();
        ILogs.Info("Getting devices returned", "[Devices]", "[EnumerateDevices]");
        var devices = new List<PnpDeviceSnapshot>();

        foreach (var entry in collection)
        {
            using var device = (ManagementObject)entry;

            var name = device["Name"] as string ?? string.Empty;
            var instanceId = device["PNPDeviceID"] as string ?? string.Empty;

            if (string.IsNullOrWhiteSpace(instanceId))
                continue;

            var service = device["Service"] as string;
            var status = device["Status"] as string;
            var compatibleIds = device["CompatibleID"] as string[] ?? [];
            var hardwareIds = device["HardwareID"] as string[] ?? [];

            var problemCode = device["ConfigManagerErrorCode"] switch
            {
                uint code => (int)code,
                ushort code => code,
                int code => code,
                short code => code,
                _ => -1
            };

            var isHostRouter =
                string.Equals(service, "Usb4HostRouter", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("USB4 Host Router", StringComparison.OrdinalIgnoreCase);

            var isP2PAdapter =
                compatibleIds.Any(id => string.Equals(id, @"USB4\USB4NET", StringComparison.OrdinalIgnoreCase)) ||
                string.Equals(service, "USB4P2PNetAdapter", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("USB4 P2P", StringComparison.OrdinalIgnoreCase);

            if (!isHostRouter && !isP2PAdapter)
                continue;

            devices.Add(new PnpDeviceSnapshot(
                instanceId,
                name,
                service,
                status,
                problemCode,
                compatibleIds,
                hardwareIds,
                isHostRouter,
                isP2PAdapter));
        }

        return devices;
    }
}