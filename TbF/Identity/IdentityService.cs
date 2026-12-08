namespace Chiimiko.Thunderbolt.PnP.Identity;

public static class IdentityService
{
    public static MachineIdentity GetOrCreate(string dataDirectory)
    {
        var configDirectory = Path.Combine(dataDirectory, "Config");
        Directory.CreateDirectory(configDirectory);

        var machineIdPath = Path.Combine(configDirectory, "MachineId");
        var machineId = File.Exists(machineIdPath) &&
                        Guid.TryParse(File.ReadAllText(machineIdPath).Trim(), out var storedId)
            ? storedId
            : Guid.NewGuid();

        File.WriteAllText(
            machineIdPath,
            machineId.ToString("D"),
            new UTF8Encoding(false));

        var subject = $"CN=Chiimiko.Thunderbolt.PnP.{machineId:N}";

        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        store.Open(OpenFlags.ReadWrite);

        var existing = store.Certificates
            .Find(X509FindType.FindBySubjectDistinguishedName, subject, false)
            .FirstOrDefault(certificate =>
                certificate.HasPrivateKey &&
                certificate.NotAfter > DateTime.UtcNow);

        if (existing is not null)
            return new MachineIdentity(machineId, Environment.MachineName, existing, GetFingerprint(existing));

        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest(subject, key, HashAlgorithmName.SHA256);

        request.CertificateExtensions.Add(
            new X509BasicConstraintsExtension(false, false, 0, false));

        request.CertificateExtensions.Add(
            new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, false));

        request.CertificateExtensions.Add(
            new X509SubjectKeyIdentifierExtension(request.PublicKey, false));

        using var generated = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddMinutes(-5),
            DateTimeOffset.UtcNow.AddYears(5));

        using var persisted = X509CertificateLoader.LoadPkcs12(
            generated.Export(X509ContentType.Pfx),
            null,
            X509KeyStorageFlags.UserKeySet |
            X509KeyStorageFlags.PersistKeySet |
            X509KeyStorageFlags.Exportable);

        store.Add(persisted);

        var stored = store.Certificates
            .Find(X509FindType.FindBySubjectDistinguishedName, subject, false)
            .First(certificate => certificate.HasPrivateKey);

        return new MachineIdentity(machineId, Environment.MachineName, stored, GetFingerprint(stored));
    }

    public static string GetFingerprint(X509Certificate certificate) =>
        Convert.ToHexString(SHA256.HashData(certificate.GetRawCertData()));
}