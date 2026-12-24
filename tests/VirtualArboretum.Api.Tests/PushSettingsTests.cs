using Microsoft.Extensions.Configuration;

namespace VirtualArboretum.Api.Tests;

public class PushSettingsTests
{
    private static readonly (string PublicKey, string PrivateKey) Keys = PushSettings.MakeKeys();

    [Fact]
    public void AllOrNothing()
    {
        Assert.Null(Read(null, null, null));
        Assert.Equal(new PushSettings(Keys.PublicKey, Keys.PrivateKey, "mailto:me@example.com"), Read(Keys.PublicKey, Keys.PrivateKey, "mailto:me@example.com"));
        Assert.Throws<InvalidOperationException>(() => Read(Keys.PublicKey, Keys.PrivateKey, null));
        Assert.Throws<InvalidOperationException>(() => Read(Keys.PublicKey, Keys.PrivateKey, "me@example.com"));
        Assert.Throws<InvalidOperationException>(() => Read(PushSettings.MakeKeys().PublicKey, Keys.PrivateKey, "mailto:me@example.com"));
        Assert.Throws<InvalidOperationException>(() => Read(Keys.PublicKey, "nonsense", "mailto:me@example.com"));
    }

    private static PushSettings? Read(string? publicKey, string? privateKey, string? contact) => PushSettings.Read(new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["Push:PublicKey"] = publicKey, ["Push:PrivateKey"] = privateKey, ["Push:Contact"] = contact })
        .Build());
}
