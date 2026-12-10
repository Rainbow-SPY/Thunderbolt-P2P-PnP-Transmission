namespace Chiimiko.Thunderbolt.PnP.LogProxy;

/// <inheritdoc cref="System.Net.NetworkInformation.NetworkInterface"/>
public class NetworkInterface
{
    /// <inheritdoc cref="System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces"/>
    public static System.Net.NetworkInformation.NetworkInterface[] GetAllNetworkInterfaces()
    {
        ILogs.Info("", "[NetworkInterface]", "[GetInterfaces]");
        return System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces();
    }
}