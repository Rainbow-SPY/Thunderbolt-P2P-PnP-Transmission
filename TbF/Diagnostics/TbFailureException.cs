
namespace Chiimiko.Thunderbolt.PnP.Diagnostics;

public sealed class TbFailureException : Exception
{
    public TbFailureException(
        string message,
        FailureContext context,
        Exception? innerException = null)
        : base(message, innerException)
    {
        Context = context;
        Data["TbF.CorrelationId"] = context.CorrelationId;
        Data["TbF.Stage"] = context.Stage.ToString();
        Data["TbF.Operation"] = context.Operation;

        foreach (var item in context.Values)
            Data[$"TbF.{item.Key}"] = item.Value ?? string.Empty;
    }

    public FailureContext Context { get; }
}
