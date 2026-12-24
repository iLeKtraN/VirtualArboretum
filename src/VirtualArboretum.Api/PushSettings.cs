using System.Collections.Concurrent;
using System.Security.Cryptography;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.AspNetCore.WebUtilities;

namespace VirtualArboretum.Api;

/// <summary>
/// The keys this program proves itself with to the browsers' push services, or none, and then there is no web push.
/// </summary>
/// <param name="PublicKey">Given to browsers. A device that was added under another key has to be added again.</param>
/// <param name="PrivateKey">Secret.</param>
/// <param name="Contact">Whom a push service can reach if something is wrong: a <c>mailto:</c> or <c>https:</c> address. It is
/// sent along with every message.</param>
internal sealed record PushSettings(string PublicKey, string PrivateKey, string Contact)
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>Reads the settings under <c>Push</c>, or null if there are none.</summary>
    /// <exception cref="InvalidOperationException">Some are missing or wrong.</exception>
    public static PushSettings? Read(IConfiguration configuration)
    {
        var values = new[] { "Push:PublicKey", "Push:PrivateKey", "Push:Contact" }.Select(name => configuration[name]).ToArray();
        if (values.All(string.IsNullOrEmpty))
        {
            return null;
        }

        if (values is not [{ Length: > 0 } publicKey, { Length: > 0 } privateKey, { Length: > 0 } contact])
        {
            throw new InvalidOperationException("Web push needs Push:PublicKey, Push:PrivateKey and Push:Contact, or none of them.");
        }

        if (!Uri.TryCreate(contact, UriKind.Absolute, out var address) || (address.Scheme != Uri.UriSchemeMailto && address.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException("Push:Contact must start with mailto: or https:.");
        }

        if (!IsPair(publicKey, privateKey))
        {
            throw new InvalidOperationException("Push:PublicKey and Push:PrivateKey don't belong together. Make a pair with push-keys.");
        }

        return new PushSettings(publicKey, privateKey, contact);
    }

    /// <summary>A new pair of keys.</summary>
    public static (string PublicKey, string PrivateKey) MakeKeys()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var parts = key.ExportParameters(includePrivateParameters: true);
        return (Write(parts.Q), WebEncoders.Base64UrlEncode(parts.D!));
    }

    /// <summary>A client that signs with these keys. Trying again is left to <see cref="PushSender"/>.</summary>
    public PushServiceClient CreateClient(HttpMessageHandler handler) => new(new HttpClient(handler) { Timeout = Patience })
    {
        AutoRetryAfter = false,
        DefaultAuthentication = new VapidAuthentication(PublicKey, PrivateKey) { Subject = Contact, TokenCache = new Tokens() },
    };

    private static bool IsPair(string publicKey, string privateKey)
    {
        try
        {
            using var key = ECDsa.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, D = WebEncoders.Base64UrlDecode(privateKey) });
            return Write(key.ExportParameters(includePrivateParameters: false).Q) == publicKey;
        }
        catch (Exception problem) when (problem is FormatException or CryptographicException)
        {
            return false;
        }
    }

    private static string Write(ECPoint point) => WebEncoders.Base64UrlEncode([4, .. point.X!, .. point.Y!]);

    // Apple refuses a server that signs a new token more than once an hour. The library dates tokens by the system's own
    // clock, so this goes by it too.
    private sealed class Tokens : IVapidTokenCache
    {
        private static readonly TimeSpan Margin = TimeSpan.FromMinutes(5);
        private readonly ConcurrentDictionary<string, (DateTimeOffset Expiration, string Token)> _tokens = new();

        public void Put(string audience, DateTimeOffset expiration, string token) => _tokens[audience] = (expiration, token);

        public string? Get(string audience) =>
            _tokens.TryGetValue(audience, out var kept) && kept.Expiration > DateTimeOffset.UtcNow + Margin ? kept.Token : null;
    }
}

/// <summary>Makes the values for the <c>Push:PublicKey</c> and <c>Push:PrivateKey</c> settings.</summary>
internal static class PushKeysTool
{
    public static int Run(TextWriter output)
    {
        var (publicKey, privateKey) = PushSettings.MakeKeys();
        output.WriteLine($"Push:PublicKey   {publicKey}");
        output.WriteLine($"Push:PrivateKey  {privateKey}");
        return 0;
    }
}
