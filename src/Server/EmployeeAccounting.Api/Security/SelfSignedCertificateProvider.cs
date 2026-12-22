using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace EmployeeAccounting.Api.Security;

/// <summary>
/// Загружает или автоматически генерирует самоподписанный SSL-сертификат X.509 (PFX) для HTTPS в Kestrel.
/// </summary>
public static class SelfSignedCertificateProvider
{
    public static X509Certificate2 LoadOrCreate(string pfxPath, string? password, string? extraSanHost = null)
    {
        var fullPath = Path.GetFullPath(pfxPath);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        if (File.Exists(fullPath))
        {
            try
            {
                var existing = X509CertificateLoader.LoadPkcs12FromFile(
                    fullPath,
                    password,
                    X509KeyStorageFlags.Exportable);

                if (existing.NotAfter > DateTime.UtcNow.AddDays(1))
                {
                    return existing;
                }

                existing.Dispose();
            }
            catch
            {
                // Пересоздаём сертификат при повреждении файла или смене пароля.
            }
        }

        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=EmployeeAccounting Self-Signed HTTPS, O=HR Employee Management",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        request.CertificateExtensions.Add(
            new X509BasicConstraintsExtension(false, false, 0, true));

        request.CertificateExtensions.Add(
            new X509KeyUsageExtension(
                X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment,
                critical: true));

        request.CertificateExtensions.Add(
            new X509EnhancedKeyUsageExtension(
                [new Oid("1.3.6.1.5.5.7.3.1")], // Server Authentication
                critical: false));

        var sanBuilder = new SubjectAlternativeNameBuilder();
        sanBuilder.AddDnsName("localhost");
        sanBuilder.AddDnsName("hr-postgres");
        sanBuilder.AddIpAddress(IPAddress.Loopback);
        sanBuilder.AddIpAddress(IPAddress.IPv6Loopback);

        try
        {
            foreach (var addr in Dns.GetHostAddresses(Dns.GetHostName()))
            {
                if (addr.AddressFamily == AddressFamily.InterNetwork)
                {
                    sanBuilder.AddIpAddress(addr);
                }
            }
        }
        catch
        {
            // Игнорируем ошибки разрешения локальных интерфейсов контейнера.
        }

        if (!string.IsNullOrWhiteSpace(extraSanHost))
        {
            foreach (var entry in extraSanHost.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (IPAddress.TryParse(entry, out var ip))
                {
                    sanBuilder.AddIpAddress(ip);
                }
                else
                {
                    sanBuilder.AddDnsName(entry);
                }
            }
        }

        request.CertificateExtensions.Add(sanBuilder.Build());

        var notBefore = DateTimeOffset.UtcNow.AddMinutes(-5);
        var notAfter = DateTimeOffset.UtcNow.AddYears(5);

        using var generated = request.CreateSelfSigned(notBefore, notAfter);
        var pfxBytes = generated.Export(X509ContentType.Pfx, password);
        File.WriteAllBytes(fullPath, pfxBytes);

        return X509CertificateLoader.LoadPkcs12(pfxBytes, password, X509KeyStorageFlags.Exportable);
    }
}
