namespace Chiimiko.Thunderbolt.PnP.Models;

public sealed record FailureContext(
    Guid CorrelationId,
    FailureStage Stage,
    string Operation,
    DateTimeOffset OccurredAt,
    IReadOnlyDictionary<string, string?> Values)
{
    public static FailureContext Create(
        FailureStage stage,
        string operation,
        params (string Key, object? Value)[] values) =>
        new(
            Guid.NewGuid(),
            stage,
            operation,
            DateTimeOffset.UtcNow,
            values.ToDictionary(
                item => item.Key,
                item => Convert.ToString(item.Value, CultureInfo.InvariantCulture)));
}
