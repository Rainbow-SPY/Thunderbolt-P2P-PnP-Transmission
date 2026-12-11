namespace Chiimiko.Thunderbolt.PnP.Transfer;

public sealed class TransferService(
    MachineIdentity identity,
    TrustedPeerStore trustedPeers,
    DiagnosticService diagnostics,
    string dataDirectory,
    int port,
    int decisionTimeoutSeconds)
    : IAsyncDisposable
{
    private const int BufferSize = 1024 * 1024;
    private const int MaximumFileCount = 128;
    private const long MaximumFileLength = 4L * 1024 * 1024 * 1024 * 1024;

    private readonly CancellationTokenSource _lifetime = new();

    private readonly ConcurrentDictionary<string, ListenerState> _listeners =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly ConcurrentDictionary<Guid, TaskCompletionSource<bool>> _pending = new();

    public event EventHandler<IncomingTransferEventArgs>? IncomingTransferRequested;
    public event EventHandler<TransferProgressEventArgs>? TransferProgressChanged;
    public event EventHandler<TransferCompletedEventArgs>? TransferCompleted;

    public async Task EnsureListenersAsync(
        IReadOnlyList<NetworkAdapterSnapshot> adapters,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var currentAddresses = adapters
            .Where(adapter => adapter.IsOperational && !string.IsNullOrWhiteSpace(adapter.IPv4Address))
            .Select(adapter => adapter.IPv4Address)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in _listeners.ToArray())
        {
            if (currentAddresses.Contains(entry.Key) && !entry.Value.Worker.IsCompleted)
                continue;

            if (!_listeners.TryRemove(entry.Key, out var stale))
                continue;

            await stale.Cancellation.CancelAsync();
            stale.Listener.Stop();

            try
            {
                await stale.Worker;
            }
            catch
            {
            }

            stale.Cancellation.Dispose();
        }

        foreach (var adapter in adapters.Where(adapter =>
                     adapter.IsOperational &&
                     !string.IsNullOrWhiteSpace(adapter.IPv4Address)))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (_listeners.ContainsKey(adapter.IPv4Address))
                continue;

            var listener = new TcpListener(IPAddress.Parse(adapter.IPv4Address), port);

            try
            {
                listener.Start(8);
            }
            catch (SocketException)
            {
                listener.Stop();
                continue;
            }

            var source = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
            var worker = AcceptLoopAsync(listener, source.Token);
            var state = new ListenerState(listener, source, worker);

            if (_listeners.TryAdd(adapter.IPv4Address, state))
                continue;

            await source.CancelAsync();
            listener.Stop();

            try
            {
                await worker;
            }
            catch
            {
            }

            source.Dispose();
        }
    }

    public bool Decide(Guid transferId, bool accepted) =>
        _pending.TryGetValue(transferId, out var decision) &&
        decision.TrySetResult(accepted);

    public async Task<TransferResult> SendAsync(
        PeerSnapshot peer,
        IReadOnlyList<string> paths,
        CancellationToken cancellationToken = default)
    {
        if (!peer.IsReady || !peer.IsTrusted)
        {
            var e = new InvalidOperationException("对端设备尚未完成检测或配对。");
            ILogs.Error($"Not connected to peer: {e.Message}", "[Connection]", "[TransferService]");
            throw e;
        }

        if (paths.Count is < 1 or > MaximumFileCount)
        {
            var e = new ArgumentOutOfRangeException(nameof(paths));
            ILogs.Error($"Count of ready-to-send files is zero or out of maximum file count: {e.Message}",
                "[FileSystem]", "[TransferService]");
            throw e;
        }

        var sources = new List<(string Path, TransferFileDescriptor Descriptor)>();
        var totalBytes = 0L;

        foreach (var path in paths)
        {
            var fullPath = Path.GetFullPath(path);
            var info = new FileInfo(fullPath);

            if (!info.Exists)
            {
                ILogs.Error($"Files not found: {fullPath}", "[FileSystem]", "[TransferService]");
                throw new FileNotFoundException("待发送文件不存在。", fullPath);
            }

            if (info.Length > MaximumFileLength)
            {
                ILogs.Error("Size of files are out of 4,398,046,511,104 bytes", "[FileSystem]");
                throw new InvalidDataException($"文件过大：{info.Name}");
            }

            await using var input = new FileStream(
                fullPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                BufferSize,
                FileOptions.Asynchronous | FileOptions.SequentialScan);

            var hash = Convert.ToHexString(
                await SHA256.HashDataAsync(input, cancellationToken));

            sources.Add((
                fullPath,
                new TransferFileDescriptor(info.Name, info.Length, hash)));

            totalBytes = checked(totalBytes + info.Length);
        }

        var transferId = Guid.NewGuid();

        var offer = new TransferOffer(
            transferId,
            identity.MachineId,
            identity.MachineName,
            [.. sources.Select(source => source.Descriptor)],
            totalBytes);

        using var client = new TcpClient(AddressFamily.InterNetwork);
        client.NoDelay = true;

        ILogs.Info("Connect...", "[Connection]", "[TransferService]");
        await client.ConnectAsync(
            IPAddress.Parse(peer.IPv4Address),
            peer.TransferPort,
            cancellationToken);

        await using var ssl = new SslStream(
            client.GetStream(),
            false,
            (_, certificate, _, _) =>
                certificate is not null &&
                IdentityService.GetFingerprint(certificate).Equals(
                    peer.CertificateFingerprint,
                    StringComparison.OrdinalIgnoreCase));
        
        ILogs.Info("Wait authentication", "[Authentication]", "[TransferService]");
        await ssl.AuthenticateAsClientAsync(
            new SslClientAuthenticationOptions
            {
                TargetHost = peer.MachineName,
                ClientCertificates = new X509CertificateCollection { identity.Certificate },
                EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                CertificateRevocationCheckMode = X509RevocationMode.NoCheck
            },
            cancellationToken);

        await TransferProtocol.WriteJsonAsync(ssl, offer, cancellationToken);

        var accepted = await TransferProtocol.ReadByteAsync(ssl, cancellationToken);

        if (accepted != 1)
            throw new InvalidOperationException("接收方拒绝了传输请求。");

        var offsets = await TransferProtocol.ReadJsonAsync<long[]>(ssl, cancellationToken);

        if (offsets.Length != sources.Count)
            throw new InvalidDataException("续传偏移列表无效。");

        if (offsets.Where((t, index) => t < 0 || t > sources[index].Descriptor.Length).Any())
            throw new InvalidDataException("续传偏移超出文件长度。");

        var transferred = offsets.Sum();

        for (var index = 0; index < sources.Count; index++)
        {
            var source = sources[index];

            await using var input = new FileStream(
                source.Path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                BufferSize,
                FileOptions.Asynchronous | FileOptions.SequentialScan);

            if (input.Length != source.Descriptor.Length)
                throw new IOException($"文件长度已变化：{source.Descriptor.Name}");

            input.Position = offsets[index];

            var buffer = ArrayPool<byte>.Shared.Rent(BufferSize);

            try
            {
                var remaining = source.Descriptor.Length - offsets[index];

                while (remaining > 0)
                {
                    var requested = (int)Math.Min(buffer.Length, remaining);
                    var read = await input.ReadAsync(buffer.AsMemory(0, requested), cancellationToken);

                    if (read == 0)
                        throw new EndOfStreamException($"文件读取提前结束：{source.Descriptor.Name}");

                    await ssl.WriteAsync(buffer.AsMemory(0, read), cancellationToken);

                    remaining -= read;
                    transferred += read;

                    TransferProgressChanged?.Invoke(
                        this,
                        new TransferProgressEventArgs(
                            transferId,
                            source.Descriptor.Name,
                            transferred,
                            totalBytes,
                            true));
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }

        var completed = await TransferProtocol.ReadByteAsync(ssl, cancellationToken);

        if (completed != 1)
            throw new InvalidDataException("接收端文件校验失败。");

        TransferCompleted?.Invoke(
            this,
            new TransferCompletedEventArgs(
                transferId,
                [],
                totalBytes,
                true));

        return new TransferResult(
            transferId,
            sources.Count,
            totalBytes,
            DateTimeOffset.UtcNow);
    }

    private async Task AcceptLoopAsync(
        TcpListener listener,
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            TcpClient client;

            try
            {
                client = await listener.AcceptTcpClientAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (SocketException)
            {
                return;
            }

            try
            {
                await HandleClientAsync(client, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    private async Task HandleClientAsync(
        TcpClient client,
        CancellationToken cancellationToken)
    {
        using var clientScope = client;
        client.NoDelay = true;

        await using var ssl = new SslStream(
            client.GetStream(),
            false,
            (_, certificate, _, _) =>
                certificate is not null &&
                trustedPeers.IsTrustedFingerprint(
                    IdentityService.GetFingerprint(certificate)));

        try
        {
            await ssl.AuthenticateAsServerAsync(
                new SslServerAuthenticationOptions
                {
                    ServerCertificate = identity.Certificate,
                    ClientCertificateRequired = true,
                    EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                    CertificateRevocationCheckMode = X509RevocationMode.NoCheck
                },
                cancellationToken);

            var clientCertificate = ssl.RemoteCertificate
                                    ?? throw new AuthenticationException("未收到发送方证书。");

            var fingerprint = IdentityService.GetFingerprint(clientCertificate);
            var offer = await TransferProtocol.ReadJsonAsync<TransferOffer>(
                ssl,
                cancellationToken);

            ValidateOffer(offer);

            if (!trustedPeers.IsTrusted(offer.SenderMachineId, fingerprint))
                throw new UnauthorizedAccessException("发送方尚未配对。");

            var decision = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            if (!_pending.TryAdd(offer.TransferId, decision))
                throw new InvalidDataException("传输请求 ID 重复。");

            var accepted = false;

            try
            {
                IncomingTransferRequested?.Invoke(
                    this,
                    new IncomingTransferEventArgs(offer));

                if (IncomingTransferRequested is null)
                    decision.TrySetResult(false);

                accepted = await decision.Task.WaitAsync(
                    TimeSpan.FromSeconds(decisionTimeoutSeconds),
                    cancellationToken);
            }
            finally
            {
                _pending.TryRemove(offer.TransferId, out _);
            }

            if (!accepted)
            {
                await TransferProtocol.WriteByteAsync(ssl, 0, cancellationToken);
                return;
            }

            var offsets = GetResumeOffsets(offer);

            await TransferProtocol.WriteByteAsync(ssl, 1, cancellationToken);
            await TransferProtocol.WriteJsonAsync(ssl, offsets, cancellationToken);

            var savedPaths = await ReceiveFilesAsync(
                ssl,
                offer,
                offsets,
                cancellationToken);

            await TransferProtocol.WriteByteAsync(ssl, 1, cancellationToken);

            TransferCompleted?.Invoke(
                this,
                new TransferCompletedEventArgs(
                    offer.TransferId,
                    savedPaths,
                    offer.TotalBytes,
                    false));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var failure = new TbFailureException(
                "接收文件失败。",
                FailureContext.Create(
                    FailureStage.TransferReceive,
                    nameof(HandleClientAsync),
                    ("RemoteEndpoint", client.Client.RemoteEndPoint?.ToString())),
                exception);

            try
            {
                await diagnostics.WriteAsync(failure, CancellationToken.None);
            }
            catch
            {
            }

            try
            {
                await TransferProtocol.WriteByteAsync(ssl, 0, CancellationToken.None);
            }
            catch
            {
            }
        }
    }

    private static void ValidateOffer(TransferOffer offer)
    {
        if (offer.Files is null || offer.Files.Count is < 1 or > MaximumFileCount)
            throw new InvalidDataException("文件列表无效。");

        var totalBytes = 0L;

        foreach (var file in offer.Files)
        {
            if (file.Length is < 0 or > MaximumFileLength)
                throw new InvalidDataException($"文件长度无效：{file.Name}");

            if (string.IsNullOrWhiteSpace(file.Name) ||
                string.IsNullOrWhiteSpace(file.Sha256) ||
                file.Sha256.Length != 64 ||
                !file.Sha256.All(Uri.IsHexDigit))
                throw new InvalidDataException("文件信息无效。");

            totalBytes = checked(totalBytes + file.Length);
        }

        if (totalBytes != offer.TotalBytes)
            throw new InvalidDataException("传输总长度不匹配。");
    }

    private long[] GetResumeOffsets(TransferOffer offer)
    {
        var directory = Path.Combine(dataDirectory, "Transfers", "Partial");
        Directory.CreateDirectory(directory);

        return
        [
            .. offer.Files.Select((file, index) =>
            {
                var path = GetPartialPath(directory, offer.SenderMachineId, index, file.Sha256);

                if (!File.Exists(path))
                    return 0L;

                var length = new FileInfo(path).Length;

                if (length <= file.Length)
                    return length;

                File.Delete(path);
                return 0L;
            })
        ];
    }

    private async Task<IReadOnlyList<string>> ReceiveFilesAsync(
        Stream stream,
        TransferOffer offer,
        long[] offsets,
        CancellationToken cancellationToken)
    {
        var directory = Path.Combine(dataDirectory, "Transfers", "Incoming");
        var partialDirectory = Path.Combine(dataDirectory, "Transfers", "Partial");

        Directory.CreateDirectory(directory);
        Directory.CreateDirectory(partialDirectory);

        var savedPaths = new List<string>();
        var transferred = offsets.Sum();

        for (var index = 0; index < offer.Files.Count; index++)
        {
            var file = offer.Files[index];
            var offset = offsets[index];
            var fileName = Path.GetFileName(file.Name);

            fileName = string.Concat(fileName.Select(character =>
                Path.GetInvalidFileNameChars().Contains(character) ? '_' : character));

            if (string.IsNullOrWhiteSpace(fileName) || fileName is "." or "..")
                throw new InvalidDataException("文件名无效。");

            var partialPath = GetPartialPath(
                partialDirectory,
                offer.SenderMachineId,
                index,
                file.Sha256);

            var buffer = ArrayPool<byte>.Shared.Rent(BufferSize);

            try
            {
                await using var output = new FileStream(
                    partialPath,
                    FileMode.OpenOrCreate,
                    FileAccess.Write,
                    FileShare.None,
                    BufferSize,
                    FileOptions.Asynchronous | FileOptions.SequentialScan);

                if (output.Length != offset)
                    throw new IOException($"续传文件状态已变化：{file.Name}");

                output.Position = offset;

                var remaining = file.Length - offset;

                while (remaining > 0)
                {
                    var requested = (int)Math.Min(buffer.Length, remaining);
                    var read = await stream.ReadAsync(buffer.AsMemory(0, requested), cancellationToken);

                    if (read == 0)
                        throw new EndOfStreamException($"文件数据提前结束：{file.Name}");

                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);

                    remaining -= read;
                    transferred += read;

                    TransferProgressChanged?.Invoke(
                        this,
                        new TransferProgressEventArgs(
                            offer.TransferId,
                            file.Name,
                            transferred,
                            offer.TotalBytes,
                            false));
                }

                await output.FlushAsync(cancellationToken);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }

            await using var verify = new FileStream(
                partialPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                BufferSize,
                FileOptions.Asynchronous | FileOptions.SequentialScan);

            var actualHash = Convert.ToHexString(
                await SHA256.HashDataAsync(verify, cancellationToken));

            if (!actualHash.Equals(file.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(partialPath);
                throw new InvalidDataException($"SHA-256 校验失败：{file.Name}");
            }

            var destination = GetUniquePath(directory, fileName);
            File.Move(partialPath, destination);
            savedPaths.Add(destination);
        }

        return savedPaths;
    }

    private static string GetPartialPath(
        string directory,
        Guid senderMachineId,
        int fileIndex,
        string sha256) =>
        Path.Combine(
            directory,
            $"{senderMachineId:N}-{fileIndex}-{sha256}.part");

    private static string GetUniquePath(string directory, string fileName)
    {
        var path = Path.Combine(directory, fileName);

        if (!File.Exists(path))
            return path;

        var name = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);

        for (var index = 1;; index++)
        {
            var candidate = Path.Combine(directory, $"{name} ({index}){extension}");

            if (!File.Exists(candidate))
                return candidate;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _lifetime.CancelAsync();

        foreach (var state in _listeners.Values)
        {
            await state.Cancellation.CancelAsync();
            state.Listener.Stop();
        }

        foreach (var decision in _pending.Values)
            decision.TrySetResult(false);

        try
        {
            await Task.WhenAll(_listeners.Values.Select(state => state.Worker));
        }
        catch
        {
        }

        foreach (var state in _listeners.Values)
            state.Cancellation.Dispose();

        _listeners.Clear();
        _lifetime.Dispose();
    }

    private sealed record ListenerState(
        TcpListener Listener,
        CancellationTokenSource Cancellation,
        Task Worker);
}