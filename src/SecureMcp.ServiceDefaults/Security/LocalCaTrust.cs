// Outbound TLS trust for internal calls. Every workload trusts ONLY the project's local CA
// (mounted read-only), checks the certificate chain against it and requires the host name to match.
// Certificate validation is never disabled, so a mis-addressed or spoofed endpoint fails closed.
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace SecureMcp.ServiceDefaults.Security;

public sealed class LocalCaTrust
{
    private readonly X509Certificate2 _root;

    public LocalCaTrust(string caCertificatePath)
    {
        _root = X509CertificateLoader.LoadCertificateFromFile(caCertificatePath);
    }

    public X509Certificate2 Root => _root;

    public bool Validate(X509Certificate? certificate, SslPolicyErrors errors)
    {
        if (certificate is null || (errors & SslPolicyErrors.RemoteCertificateNameMismatch) != 0 || (errors & SslPolicyErrors.RemoteCertificateNotAvailable) != 0)
        {
            return false;
        }
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(_root);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        using var leaf = new X509Certificate2(certificate);
        return chain.Build(leaf);
    }

    // Creates a handler for typed HttpClients. Redirects are disabled so a credential-bearing request
    // can never be forwarded to a destination the caller did not choose.
    public SocketsHttpHandler CreateHandler() => new()
    {
        AllowAutoRedirect = false,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        ConnectTimeout = TimeSpan.FromSeconds(5),
        SslOptions = new SslClientAuthenticationOptions
        {
            RemoteCertificateValidationCallback = (_, cert, _, errors) => Validate(cert, errors),
        },
    };
}
