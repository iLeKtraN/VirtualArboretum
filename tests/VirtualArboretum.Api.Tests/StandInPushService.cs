using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace VirtualArboretum.Api.Tests;

/// <summary>Plays the browser vendor's push service, and the browser that reads the messages (RFC 8030, 8188 and 8291).</summary>
internal sealed class StandInPushService : HttpMessageHandler
{
    private readonly ECDiffieHellman _browser = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
    private readonly byte[] _secret = RandomNumberGenerator.GetBytes(16);

    public HttpStatusCode Answer { get; set; } = HttpStatusCode.Created;

    public ConcurrentQueue<(HttpRequestMessage Request, string Text)> Messages { get; } = [];

    public string Endpoint { get; } = $"https://push.example/{Guid.NewGuid()}";

    /// <summary>What a browser's <c>PushSubscription</c> looks like as JSON.</summary>
    public object Subscription => new
    {
        endpoint = Endpoint,
        expirationTime = (long?)null,
        keys = new { p256dh = WebEncoders.Base64UrlEncode(PublicKey), auth = WebEncoders.Base64UrlEncode(_secret) },
    };

    private byte[] PublicKey => Write(_browser.ExportParameters(false).Q);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Messages.Enqueue((request, Decrypt(await request.Content!.ReadAsByteArrayAsync(cancellationToken))));
        return new HttpResponseMessage(Answer) { Content = new StringContent("""{"reason":"Test"}"""), RequestMessage = request };
    }

    private string Decrypt(byte[] message)
    {
        // Header: salt (16), record size (4), length of the sender's key (1), the key. Then one record.
        var (salt, keyLength) = (message[..16], message[20]);
        var senderKey = message[21..(21 + keyLength)];
        var record = message[(21 + keyLength)..];
        using var sender = ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = senderKey[1..33], Y = senderKey[33..65] },
        });

        var shared = _browser.DeriveRawSecretAgreement(sender.PublicKey);
        byte[] info = [.. "WebPush: info\0"u8, .. PublicKey, .. senderKey];
        var input = HKDF.DeriveKey(HashAlgorithmName.SHA256, shared, 32, _secret, info);
        var key = HKDF.DeriveKey(HashAlgorithmName.SHA256, input, 16, salt, "Content-Encoding: aes128gcm\0"u8.ToArray());
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, input, 12, salt, "Content-Encoding: nonce\0"u8.ToArray());

        var text = new byte[record.Length - 16];
        using var cipher = new AesGcm(key, 16);
        cipher.Decrypt(nonce, record.AsSpan(..^16), record.AsSpan(^16..), text);
        return Encoding.UTF8.GetString(text).TrimEnd('\0').TrimEnd('\u0002');
    }

    private static byte[] Write(ECPoint point) => [4, .. point.X!, .. point.Y!];
}
