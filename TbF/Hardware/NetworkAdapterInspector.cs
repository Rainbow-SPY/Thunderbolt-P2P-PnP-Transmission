
namespace Chiimiko.Thunderbolt.PnP.Hardware;

public sealed class NetworkAdapterInspector
{
    public static IReadOnlyList<NetworkAdapterSnapshot> Inspect(
        IReadOnlyList<PnpDeviceSnapshot> p2pDevices)
    {
        var result = new List<NetworkAdapterSnapshot>();

        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (adapter.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                continue;

            var matchesPnp = p2pDevices.Any(device =>
                !string.IsNullOrWhiteSpace(device.FriendlyName) &&
                (
                    string.Equals(adapter.Description, device.FriendlyName, StringComparison.OrdinalIgnoreCase) ||
                    adapter.Description.Contains(device.FriendlyName, StringComparison.OrdinalIgnoreCase) ||
                    adapter.Name.Contains(device.FriendlyName, StringComparison.OrdinalIgnoreCase)
                ));

            var isUsb4 =
                matchesPnp ||
                adapter.Name.Contains("USB4", StringComparison.OrdinalIgnoreCase) ||
                adapter.Description.Contains("USB4", StringComparison.OrdinalIgnoreCase) ||
                adapter.Description.Contains("Thunderbolt", StringComparison.OrdinalIgnoreCase);

            if (!isUsb4)
                continue;

            try
            {
                var properties = adapter.GetIPProperties();
                var ipv4 = properties.UnicastAddresses.FirstOrDefault(address =>
                    address.Address.AddressFamily == AddressFamily.InterNetwork &&
                    address.Address.GetAddressBytes() is var bytes &&
                    bytes[0] == 169 &&
                    bytes[1] == 254);

                var address = ipv4?.Address;
                var mask = ipv4?.IPv4Mask;
                var isOperational =
                    adapter.OperationalStatus == OperationalStatus.Up &&
                    address is not null;

                result.Add(new NetworkAdapterSnapshot(
                    adapter.Id,
                    adapter.Name,
                    adapter.Description,
                    address?.ToString() ?? string.Empty,
                    mask?.ToString() ?? string.Empty,
                    address is not null && mask is not null
                        ? GetBroadcastAddress(address, mask)
                        : string.Empty,
                    isOperational));
            }
            catch (NetworkInformationException)
            {
            }
        }

        return result;
    }

    private static string GetBroadcastAddress(IPAddress address, IPAddress mask)
    {
        var addressBytes = address.GetAddressBytes();
        var maskBytes = mask.GetAddressBytes();

        if (addressBytes.Length != maskBytes.Length)
            return string.Empty;

        for (var index = 0; index < addressBytes.Length; index++)
            addressBytes[index] = (byte)(addressBytes[index] | (byte)~maskBytes[index]);

        return new IPAddress(addressBytes).ToString();
    }
}
