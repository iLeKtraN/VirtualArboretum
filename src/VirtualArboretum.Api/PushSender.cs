using System.Net;
using System.Text.Json;
using System.Threading.Channels;
using Lib.Net.Http.WebPush;
using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>
/// Sends notices to the gardener's devices (ADR 0016, 5D). New ones come through a channel as soon as they are saved.
/// Once a minute it also looks in the database, for ones to try again and any the channel lost.
/// </summary>
internal sealed partial class PushSender(
    PushStore push, PushServiceClient service, Channel<long> deliveries, TimeProvider clock, ILogger<PushSender> log) : BackgroundService
{
    private const int LongestWait = 24 * 60 * 60; // how long a push service keeps a message for a phone that is off, in seconds

    private static readonly TimeSpan Pause = TimeSpan.FromMinutes(1);

    // Plants are caught up one after another. This lets the same news of several arrive before the first is sent.
    private static readonly TimeSpan Gathering = TimeSpan.FromSeconds(5);

    /// <summary>Sends everything that is due.</summary>
    public async Task SendDueAsync(CancellationToken cancellationToken)
    {
        try
        {
            foreach (var delivery in await push.FindDueAsync(cancellationToken))
            {
                await SendAsync(delivery, cancellationToken);
            }
        }
        catch (Exception problem) when (!cancellationToken.IsCancellationRequested)
        {
            LogProblem(problem);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await SendDueAsync(stoppingToken);

            using var pause = new CancellationTokenSource(Pause, clock);
            using var either = CancellationTokenSource.CreateLinkedTokenSource(pause.Token, stoppingToken);
            try
            {
                while (true)
                {
                    var first = await deliveries.Reader.ReadAsync(either.Token);
                    await Task.Delay(Gathering, clock, stoppingToken);
                    await SendAsync(first, stoppingToken);
                    while (deliveries.Reader.TryRead(out var next))
                    {
                        await SendAsync(next, stoppingToken); // does nothing if it went with an earlier one
                    }
                }
            }
            catch (OperationCanceledException) when (pause.IsCancellationRequested && !stoppingToken.IsCancellationRequested)
            {
                // Time to look in the database again.
            }
            catch (Exception problem) when (!stoppingToken.IsCancellationRequested)
            {
                LogProblem(problem);
            }
        }
    }

    private async Task SendAsync(long id, CancellationToken cancellationToken)
    {
        if (await push.TakeAsync(id, cancellationToken) is not { } delivery)
        {
            return;
        }

        try
        {
            var device = new PushSubscription { Endpoint = delivery.Address.Endpoint };
            device.SetKey(PushEncryptionKeyName.P256DH, delivery.Address.P256dh);
            device.SetKey(PushEncryptionKeyName.Auth, delivery.Address.Auth);
            await service.RequestPushMessageDeliveryAsync(device, Write(delivery), cancellationToken);
        }
        catch (PushServiceClientException problem) when (problem.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
        {
            await push.MarkDeviceGoneAsync(delivery, Describe(problem), cancellationToken);
            return;
        }
        catch (Exception problem) when (!cancellationToken.IsCancellationRequested)
        {
            // A message that isn't right won't get better by trying again.
            var isHopeless = problem is PushServiceClientException { StatusCode: HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge };
            var isGivenUp = isHopeless || delivery.Attempt >= PushStore.MostAttempts;
            var description = Describe(problem);
            LogNotSent(id, delivery.Attempt, isGivenUp, description);
            await push.MarkProblemAsync(delivery, description, isGivenUp, cancellationToken);
            return;
        }

        await push.MarkSentAsync(delivery, cancellationToken);
    }

    private static PushMessage Write(PushDelivery delivery) => new(JsonSerializer.Serialize(
        new PushContent(delivery.NoticeId, delivery.Kind, delivery.Level, delivery.Title, delivery.Body, delivery.OccurredAt), JsonSerializerOptions.Web))
    {
        TimeToLive = LongestWait,
        Urgency = delivery.Level is "important" or "urgent" ? PushMessageUrgency.High : PushMessageUrgency.Normal,
    };

    private static string Describe(Exception problem) => problem is PushServiceClientException answer
        ? $"{(int)answer.StatusCode} {answer.Body}".Trim()
        : $"{problem.GetType().Name}: {problem.Message}";

    [LoggerMessage(LogLevel.Warning, "Delivery {Delivery} was not sent (attempt {Attempt}, given up: {IsGivenUp}): {Problem}")]
    private partial void LogNotSent(long delivery, int attempt, bool isGivenUp, string problem);

    [LoggerMessage(LogLevel.Error, "Could not send notices.")]
    private partial void LogProblem(Exception problem);
}

/// <summary>What a device is told. The page's service worker turns it into a notification.</summary>
internal sealed record PushContent(Guid Id, string Kind, string Level, string Title, string Body, DateTimeOffset OccurredAt);
