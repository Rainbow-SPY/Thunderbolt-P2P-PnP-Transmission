namespace Chiimiko.Thunderbolt.PnP.Models;

public sealed record TransferFileDescriptor(
    string Name,
    long Length,
    string Sha256);

public sealed record TransferOffer(
    Guid TransferId,
    Guid SenderMachineId,
    string SenderName,
    IReadOnlyList<TransferFileDescriptor> Files,
    long TotalBytes);

public sealed record TransferResult(
    Guid TransferId,
    int FileCount,
    long TotalBytes,
    DateTimeOffset CompletedAt);

public sealed class IncomingTransferEventArgs(TransferOffer offer) : EventArgs
{
    public TransferOffer Offer { get; } = offer;
}

public sealed class TransferProgressEventArgs(
    Guid transferId,
    string fileName,
    long transferredBytes,
    long totalBytes,
    bool isSending)
    : EventArgs
{
    public Guid TransferId { get; } = transferId;
    public string FileName { get; } = fileName;
    public long TransferredBytes { get; } = transferredBytes;
    public long TotalBytes { get; } = totalBytes;
    public bool IsSending { get; } = isSending;
}

public sealed class TransferCompletedEventArgs(
    Guid transferId,
    IReadOnlyList<string> savedPaths,
    long totalBytes,
    bool isSending)
    : EventArgs
{
    public Guid TransferId { get; } = transferId;
    public IReadOnlyList<string> SavedPaths { get; } = savedPaths;
    public long TotalBytes { get; } = totalBytes;
    public bool IsSending { get; } = isSending;
}
