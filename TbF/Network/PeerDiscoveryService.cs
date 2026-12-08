
namespace Chiimiko.Thunderbolt.PnP.Network;

public sealed class PeerDiscoveryService
{
    private static readonly IPAddress MulticastGroup = IPAddress.Parse("239.255.83.84");

    public async Task<IReadOnlyList<PeerSnapshot>> DiscoverAsync(
        HardwareSnapshot local,
        MachineIdentity identity,
        TrustedPeerStore trustedPeers,
        int discoveryPort,
        int transferPort,
        int timeoutMilliseconds,
        CancellationToken cancellationToken = default)
    {
        var adapters = local.NetworkAdapters
            .Where(adapter =>
                adapter.IsOperational &&
                !string.IsNullOrWhiteSpace(adapter.IPv4Address))
            .ToArray();

        if (adapters.Length == 0)
            return [];

        using var listener = new UdpClient(AddressFamily.InterNetwork);
        listener.Client.SetSocketOption(
            SocketOptionLevel.Socket,
            SocketOptionName.ReuseAddress,
            true);

        listener.Client.Bind(new IPEndPoint(IPAddress.Any, discoveryPort));
        listener.Ttl = 1;
        listener.MulticastLoopback = false;

        var joined = 0;

        foreach (var adapter in adapters)
        {
            try
            {
                listener.JoinMulticastGroup(
                    MulticastGroup,
                    IPAddress.Parse(adapter.IPv4Address));

                joined++;
            }
            catch (SocketException)
            {
            }
        }

        if (joined == 0)
            return [];

        var senders = new List<(UdpClient Sender, string IPv4Address)>();

        foreach (var adapter in adapters)
        {
            var sender = new UdpClient(
                new IPEndPoint(IPAddress.Parse(adapter.IPv4Address), 0))
            {
                Ttl = 1,
                MulticastLoopback = false
            };

            senders.Add((sender, adapter.IPv4Address));
        }

        var peers = new ConcurrentDictionary<Guid, PeerSnapshot>();

        using var discoveryCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var receiveTask = ReceiveLoopAsync(
            listener,
            local,
            identity,
            trustedPeers,
            discoveryPort,
            transferPort,
            peers,
            discoveryCancellation.Token);

        try
        {
            var deadline = DateTimeOffset.UtcNow.AddMilliseconds(timeoutMilliseconds);

            while (DateTimeOffset.UtcNow < deadline)
            {
                foreach (var sender in senders)
                {
                    var packet = CreatePacket(
                        "probe",
                        local,
                        identity,
                        sender.IPv4Address,
                        discoveryPort,
                        transferPort);

                    var bytes = Encoding.UTF8.GetBytes(
                        JsonConvert.SerializeObject(packet, JsonDefaults.Settings));

                    await sender.Sender.SendAsync(
                        bytes.AsMemory(),
                        new IPEndPoint(MulticastGroup, discoveryPort),
                        cancellationToken);
                }

                await Task.Delay(450, cancellationToken);
            }
        }
        finally
        {
            discoveryCancellation.Cancel();

            foreach (var sender in senders)
                sender.Sender.Dispose();

            listener.Dispose();

            try
            {
                await receiveTask;
            }
            catch (OperationCanceledException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (SocketException) when (discoveryCancellation.IsCancellationRequested)
            {
            }
        }

        return peers.Values
            .OrderBy(peer => peer.MachineName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static async Task ReceiveLoopAsync(
        UdpClient listener,
        HardwareSnapshot local,
        MachineIdentity identity,
        TrustedPeerStore trustedPeers,
        int discoveryPort,
        int transferPort,
        ConcurrentDictionary<Guid, PeerSnapshot> peers,
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            UdpReceiveResult received;

            try
            {
                received = await listener.ReceiveAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (SocketException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            var remoteAddress = received.RemoteEndPoint.Address;
            var remoteBytes = remoteAddress.GetAddressBytes();

            if (remoteAddress.AddressFamily is not AddressFamily.InterNetwork ||
                remoteBytes[0] != 169 ||
                remoteBytes[1] != 254)
                continue;

            var packet = DeserializePacket(received.Buffer);

            if (packet is null ||
                packet.ProtocolVersion != 1 ||
                packet.MachineId == identity.MachineId)
                continue;

            if (packet.Type == "probe")
            {
                var localAddress = local.NetworkAdapters
                    .FirstOrDefault(adapter => adapter.IsOperational)?.IPv4Address ?? string.Empty;

                var response = CreatePacket(
                    "response",
                    local,
                    identity,
                    localAddress,
                    discoveryPort,
                    transferPort);

                var responseBytes = Encoding.UTF8.GetBytes(
                    JsonConvert.SerializeObject(response, JsonDefaults.Settings));

                var replyPort = packet.ReplyPort is > 0 and <= 65535
                    ? packet.ReplyPort
                    : discoveryPort;

                await listener.SendAsync(
                    responseBytes.AsMemory(),
                    new IPEndPoint(received.RemoteEndPoint.Address, replyPort),
                    cancellationToken);

                continue;
            }

            if (packet.Type is not "response" ||
                string.IsNullOrWhiteSpace(packet.CertificateFingerprint) ||
                packet.CertificateFingerprint.Length != 64 ||
                !packet.CertificateFingerprint.All(Uri.IsHexDigit) ||
                packet.TransferPort is < 1 or > 65535)
                continue;

            var peer = new PeerSnapshot(
                packet.MachineId,
                packet.MachineName,
                remoteAddress.ToString(),
                packet.TransferPort,
                packet.HasUsb4HostRouter,
                packet.HasUsb4P2PAdapter,
                packet.HasUsb4NetworkInterface,
                packet.CertificateFingerprint,
                PairingCode.Create(identity.Fingerprint, packet.CertificateFingerprint),
                trustedPeers.IsTrusted(packet.MachineId, packet.CertificateFingerprint),
                packet.Timestamp);

            peers.AddOrUpdate(
                peer.MachineId,
                peer,
                (_, current) => peer.LastSeen >= current.LastSeen ? peer : current);
        }
    }

    private static DiscoveryPacket? DeserializePacket(byte[] buffer)
    {
        try
        {
            return JsonConvert.DeserializeObject<DiscoveryPacket>(
                Encoding.UTF8.GetString(buffer),
                JsonDefaults.Settings);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static DiscoveryPacket CreatePacket(
        string type,
        HardwareSnapshot local,
        MachineIdentity identity,
        string ipv4Address,
        int discoveryPort,
        int transferPort) =>
        new(
            1,
            type,
            identity.MachineId,
            identity.MachineName,
            local.HasUsb4HostRouter,
            local.HasUsb4P2PAdapter,
            local.HasUsb4NetworkInterface,
            ipv4Address,
            discoveryPort,
            transferPort,
            identity.Fingerprint,
            DateTimeOffset.UtcNow);

    private sealed record DiscoveryPacket(
        int ProtocolVersion,
        string Type,
        Guid MachineId,
        string MachineName,
        bool HasUsb4HostRouter,
        bool HasUsb4P2PAdapter,
        bool HasUsb4NetworkInterface,
        string IPv4Address,
        int ReplyPort,
        int TransferPort,
        string CertificateFingerprint,
        DateTimeOffset Timestamp);
}
