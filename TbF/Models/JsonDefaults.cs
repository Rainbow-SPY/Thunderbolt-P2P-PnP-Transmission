namespace Chiimiko.Thunderbolt.PnP.Models;

internal static class JsonDefaults
{
    internal static readonly JsonSerializerSettings Settings = new()
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver(),
        Formatting = Formatting.None
    };
}
