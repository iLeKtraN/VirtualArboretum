using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>A gardener's own name and password, joining with a link, and the keeper's page for guests (docs/spec/phase-4.md, M12 and M21; ADR 0047).</summary>
internal static class AccountRequests
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/account", (Gardener gardener) => new AccountView(gardener.Account.Name, gardener.Account.IsKeeper));
        api.MapPut("/account/name", RenameAsync);
        api.MapPut("/account/password", ChangePasswordAsync);
        api.MapPost("/account/leave", LeaveAsync);

        // The secret comes in the body and never in an address, so that it is in no log.
        api.MapPost("/invitation", LookAtLinkAsync).AllowAnonymous().RequireRateLimiting(SignIn.TriesPolicy);
        api.MapPost("/invitation/accept", JoinAsync).AllowAnonymous().RequireRateLimiting(SignIn.TriesPolicy);

        var guests = api.MapGroup("/guests").AddEndpointFilter(async (context, next) =>
            context.HttpContext.RequestServices.GetRequiredService<Gardener>().Account.IsKeeper
                ? await next(context)
                : Results.Problem("Only the keeper of the arboretum can do that.", statusCode: StatusCodes.Status403Forbidden));
        guests.MapGet("", ListAsync);
        guests.MapPost("/invitations", InviteAsync);
        guests.MapDelete("/invitations/{id:guid}", WithdrawAsync);
        guests.MapPost("/{id:guid}/new-password", InviteBackAsync);
        guests.MapPost("/{id:guid}/end-access", EndAccessAsync);
        guests.MapPost("/{id:guid}/give-access", GiveAccessBackAsync);
        guests.MapPost("/{id:guid}/remove", RemoveAsync);
        guests.MapPost("/{id:guid}/keep", KeepAsync);
    }

    private static async Task<IResult> RenameAsync(NameRequest request, Gardener gardener, AccountStore accounts, CancellationToken stop) =>
        !SignIn.TryReadName(request.Name, out var name) ? BadRequest(SignIn.NameProblem)
        : await accounts.RenameAsync(gardener.Id, name, stop) ? Results.NoContent()
        : NameIsTaken(name);

    private static async Task<IResult> ChangePasswordAsync(
        PasswordChange request, Gardener gardener, AccountStore accounts, SignIn signIn, HttpContext context, CancellationToken stop)
    {
        if (!SignIn.IsGoodPassword(request.NewPassword))
        {
            return BadRequest(SignIn.PasswordProblem);
        }

        if (signIn.Confirm(gardener.Account, request.Password) is { } refusal)
        {
            return refusal;
        }

        await accounts.SetPasswordAsync(gardener.Id, SignIn.Hash(request.NewPassword), stop);
        await SignIn.EnterAsync(context, (await accounts.FindAsync(gardener.Id, stop))!); // this device stays signed in
        return Results.NoContent();
    }

    private static async Task<IResult> LeaveAsync(
        ConfirmRequest request, Gardener gardener, AccountStore accounts, SignIn signIn, HttpContext context, CancellationToken stop)
    {
        if (gardener.Account.IsKeeper)
        {
            return Conflict("The keeper can't leave: the arboretum would have nobody to look after it.");
        }

        if (signIn.Confirm(gardener.Account, request.Password) is { } refusal)
        {
            return refusal;
        }

        var removedAt = await accounts.LeaveAsync(gardener.Id, stop);
        await SignIn.LeaveAsync(context);
        return Results.Ok(new RemovalView(removedAt!.Value));
    }

    private static async Task<IResult> LookAtLinkAsync(LinkRequest request, AccountStore accounts, CancellationToken stop) =>
        await accounts.LookAtLinkAsync(request.Secret, stop) is { } purpose ? Results.Ok(purpose) : NoSuchLink();

    private static async Task<IResult> JoinAsync(JoinRequest request, AccountStore accounts, HttpContext context, CancellationToken stop)
    {
        string? name = null;
        if (request.Name is not null && !SignIn.TryReadName(request.Name, out name))
        {
            return BadRequest(SignIn.NameProblem);
        }

        if (!SignIn.IsGoodPassword(request.Password))
        {
            return BadRequest(SignIn.PasswordProblem);
        }

        var (outcome, account) = await accounts.JoinAsync(request.Secret, name, SignIn.Hash(request.Password), stop);
        switch (outcome)
        {
            case JoinOutcome.NoSuchLink:
                return NoSuchLink();
            case JoinOutcome.NeedsName:
                return BadRequest(SignIn.NameProblem);
            case JoinOutcome.NameIsTaken:
                return NameIsTaken(name!);
            default:
                await SignIn.EnterAsync(context, account!);
                return Results.NoContent();
        }
    }

    private static async Task<GuestsView> ListAsync(AccountStore accounts, CancellationToken stop) => new(
        [.. (await accounts.ListGuestsAsync(stop)).Select(guest => new GuestView(guest.PublicId, guest.Name!, guest.JoinedAt, guest.HasAccess, guest.RemovedAt, guest.HasLeft))],
        await accounts.ListInvitationsAsync(stop),
        AccountStore.MostGuests);

    private static async Task<IResult> InviteAsync(ConfirmRequest request, Gardener gardener, AccountStore accounts, SignIn signIn, CancellationToken stop) =>
        signIn.Confirm(gardener.Account, request.Password) is { } refusal ? refusal
        : await accounts.InviteAsync(stop) is { } invitation ? Results.Ok(invitation)
        : TooMany();

    private static async Task<IResult> WithdrawAsync(Guid id, AccountStore accounts, CancellationToken stop) =>
        await accounts.WithdrawAsync(id, stop) ? Results.NoContent() : NotFound("There is no such invitation.");

    private static async Task<IResult> InviteBackAsync(
        Guid id, ConfirmRequest request, Gardener gardener, AccountStore accounts, SignIn signIn, CancellationToken stop) =>
        signIn.Confirm(gardener.Account, request.Password) is { } refusal ? refusal
        : await accounts.InviteBackAsync(id, stop) is { } invitation ? Results.Ok(invitation)
        : NoSuchGuest();

    private static async Task<IResult> EndAccessAsync(
        Guid id, ConfirmRequest request, Gardener gardener, AccountStore accounts, SignIn signIn, CancellationToken stop) =>
        signIn.Confirm(gardener.Account, request.Password) is { } refusal ? refusal
        : await accounts.EndAccessAsync(id, stop) ? Results.NoContent()
        : NoSuchGuest();

    private static async Task<IResult> GiveAccessBackAsync(
        Guid id, ConfirmRequest request, Gardener gardener, AccountStore accounts, SignIn signIn, CancellationToken stop) =>
        signIn.Confirm(gardener.Account, request.Password) is { } refusal
            ? refusal
            : await accounts.GiveAccessBackAsync(id, stop) switch
            {
                ReturnOutcome.HasAccess => Results.NoContent(),
                ReturnOutcome.TooMany => TooMany(),
                _ => NoSuchGuest(),
            };

    private static async Task<IResult> RemoveAsync(
        Guid id, ConfirmRequest request, Gardener gardener, AccountStore accounts, SignIn signIn, CancellationToken stop) =>
        signIn.Confirm(gardener.Account, request.Password) is { } refusal
            ? refusal
            : await accounts.RemoveAsync(id, stop) switch
            {
                (RemovalOutcome.Done, { } removedAt) => Results.Ok(new RemovalView(removedAt)),
                (RemovalOutcome.HasAccess, _) => Conflict("End their access first."),
                _ => NoSuchGuest(),
            };

    private static async Task<IResult> KeepAsync(Guid id, AccountStore accounts, CancellationToken stop) => await accounts.KeepAsync(id, stop) switch
    {
        RemovalOutcome.Done => Results.NoContent(),
        RemovalOutcome.HasLeft => Conflict("They left of their own accord. Only they can come back, by signing in."),
        _ => NoSuchGuest(),
    };

    private static IResult Conflict(string problem) => Results.Problem(problem, statusCode: StatusCodes.Status409Conflict);

    private static IResult BadRequest(string problem) => Results.Problem(problem, statusCode: StatusCodes.Status400BadRequest);

    private static IResult NotFound(string problem) => Results.Problem(problem, statusCode: StatusCodes.Status404NotFound);

    private static IResult NoSuchGuest() => NotFound("There is no such guest.");

    private static IResult NoSuchLink() => NotFound("This link doesn't work any more. Ask for a new one.");

    private static IResult NameIsTaken(string name) => Conflict($"Somebody else is called {name}.");

    private static IResult TooMany() =>
        Conflict($"There can be {AccountStore.MostGuests} guests, invitations included.");
}

/// <summary>Who is signed in.</summary>
/// <param name="Name">Their name, or null for a keeper who hasn't chosen one yet.</param>
/// <param name="IsKeeper">Whether they run the arboretum, and have the page for guests.</param>
internal sealed record AccountView(string? Name, bool IsKeeper);

/// <summary>The password now, and the one to have.</summary>
internal sealed record PasswordChange(string Password, string NewPassword);

/// <summary>The signed-in gardener's password once more.</summary>
internal sealed record ConfirmRequest(string Password);

/// <summary>What is in a link.</summary>
internal sealed record LinkRequest(string Secret);

/// <summary>What a guest chooses. The name is only for a new one.</summary>
internal sealed record JoinRequest(string Secret, string Password, string? Name = null);

/// <summary>The keeper's page for guests.</summary>
/// <param name="Guests">By name, those whose access has ended too.</param>
/// <param name="Invitations">The links that still work.</param>
/// <param name="Most">How many guests there can be, invitations to join included.</param>
internal sealed record GuestsView(IReadOnlyList<GuestView> Guests, IReadOnlyList<Invitation> Invitations, int Most);

/// <summary>A guest.</summary>
/// <param name="Id">To ask about them by.</param>
/// <param name="Name">What they are called.</param>
/// <param name="JoinedAt">When they joined.</param>
/// <param name="HasAccess">Whether they can sign in.</param>
/// <param name="RemovedAt">When everything of theirs is deleted, or null while they stay.</param>
/// <param name="HasLeft">Whether they left of their own accord. If not, the keeper can still keep their garden.</param>
internal sealed record GuestView(Guid Id, string Name, DateTimeOffset JoinedAt, bool HasAccess, DateTimeOffset? RemovedAt, bool HasLeft);

/// <summary>When everything of somebody's is deleted, unless they come back or are kept.</summary>
internal sealed record RemovalView(DateTimeOffset RemovedAt);
