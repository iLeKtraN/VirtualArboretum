using Microsoft.AspNetCore.WebUtilities;
using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>Adding and removing the devices that get notices (SPEC §7.6, ADR 0016).</summary>
internal static class PushRequests
{
    // As in dbo.push_subscription.
    private const int LongestEndpoint = 2048;
    private const int LongestLabel = 100;

    public static void Map(RouteGroupBuilder api, PushSettings? settings)
    {
        api.MapGet("/push", async (Gardener gardener, PushStore push, CancellationToken stop) =>
            new PushView(settings?.PublicKey, await push.ListDevicesAsync(gardener.Id, stop)));
        api.MapPost("/push/devices", (DeviceRequest request, Gardener gardener, PushStore push, CancellationToken stop) =>
            settings is null
                ? Task.FromResult(Results.Problem("Notices on devices are not set up.", statusCode: StatusCodes.Status409Conflict))
                : AddAsync(request, gardener, push, stop));
        api.MapDelete("/push/devices/{id:long}", RemoveAsync);
    }

    private static async Task<IResult> AddAsync(DeviceRequest request, Gardener gardener, PushStore push, CancellationToken stop)
    {
        var (endpoint, (p256dh, auth)) = request.Subscription;
        var label = string.IsNullOrWhiteSpace(request.Label) ? null : request.Label.Trim();
        if (!IsEndpoint(endpoint) || !IsKey(p256dh, length: 65) || !IsKey(auth, length: 16) || label?.Length > LongestLabel)
        {
            return Results.Problem("That isn't a browser's push subscription.", statusCode: StatusCodes.Status400BadRequest);
        }

        return Results.Ok(new AddedDevice(await push.SaveDeviceAsync(gardener.Id, new PushAddress(endpoint, p256dh, auth), label, stop)));
    }

    private static async Task<IResult> RemoveAsync(long id, Gardener gardener, PushStore push, CancellationToken stop) =>
        await push.RemoveDeviceAsync(gardener.Id, id, stop)
            ? Results.NoContent()
            : Results.Problem("There is no such device.", statusCode: StatusCodes.Status404NotFound);

    // The program will send to this address, so it has to look like a push service on the internet, not something nearby.
    private static bool IsEndpoint(string endpoint) =>
        endpoint.Length <= LongestEndpoint
        && Uri.TryCreate(endpoint, UriKind.Absolute, out var address)
        && address.Scheme == Uri.UriSchemeHttps
        && address.IsDefaultPort
        && address.HostNameType == UriHostNameType.Dns
        && address.Host.Contains('.');

    private static bool IsKey(string text, int length)
    {
        try
        {
            return WebEncoders.Base64UrlDecode(text).Length == length;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

/// <summary>What a browser needs to subscribe, and the devices that already are.</summary>
/// <param name="PublicKey">For the browser, or null if there is no web push.</param>
/// <param name="Devices">The devices.</param>
internal sealed record PushView(string? PublicKey, IReadOnlyList<PushDevice> Devices);

/// <summary>A device to add.</summary>
/// <param name="Subscription">What the browser gave.</param>
/// <param name="Label">What to call the device, or nothing.</param>
internal sealed record DeviceRequest(BrowserSubscription Subscription, string? Label = null);

/// <summary>The parts of a browser's <c>PushSubscription</c> that matter here.</summary>
internal sealed record BrowserSubscription(string Endpoint, BrowserKeys Keys);

/// <summary>The keys of a browser's <c>PushSubscription</c>.</summary>
internal sealed record BrowserKeys(string P256dh, string Auth);

/// <summary>The device that was added.</summary>
internal sealed record AddedDevice(long Id);
