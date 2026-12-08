namespace Chiimiko.Thunderbolt.PnP.Network;

internal static class PairingCode
{
    internal static string Create(string firstFingerprint, string secondFingerprint)
    {
        var pair = string.CompareOrdinal(firstFingerprint, secondFingerprint) < 0
            ? $"{firstFingerprint}:{secondFingerprint}"
            : $"{secondFingerprint}:{firstFingerprint}";

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(pair));
        var value = BinaryPrimitives.ReadUInt32BigEndian(hash) % 1_000_000;

        return value.ToString("D6", CultureInfo.InvariantCulture);
    }
}
