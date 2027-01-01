using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>A name, a password, and a cookie that lasts 30 days from the last visit (ADR 0023, 1B; ADR 0047, Y1 to Y6).</summary>
internal sealed class SignIn(AccountStore accounts) : IDisposable
{
    /// <summary>Slows down whoever tries passwords or links from one address.</summary>
    public const string TriesPolicy = "sign-in tries";

    private const string GardenerClaim = "gardener";
    private const string MarkClaim = "mark";
    private const int TriesPerMinute = 5;
    private const int ShortestName = 2;
    private const int LongestName = 30; // as in dbo.account
    private const int ShortestPassword = 12;
    private const int LongestPassword = 200;

    // ASP.NET Core's own salted, slow hash. It asks for a user, but doesn't use one.
    private static readonly PasswordHasher<object> Hasher = new();

    // Checked when there is nobody of that name, so that the answer takes as long.
    private static readonly string NobodysHash = Hash("nobody has this password");

    private readonly PartitionedRateLimiter<string> _tries = PartitionedRateLimiter.Create<string, string>(
        whose => RateLimitPartition.GetFixedWindowLimiter(whose, _ => EachMinute()));

    public static string PasswordProblem => $"Use {ShortestPassword} to {LongestPassword} characters.";

    public static string NameProblem => $"A name is one line of {ShortestName} to {LongestName} characters.";

    public static string Hash(string password) => Hasher.HashPassword(null!, password);

    public static bool IsGoodPassword(string password) => password.Length is >= ShortestPassword and <= LongestPassword;

    /// <summary>Reads a gardener's name. The same letters give the same name however a device writes them.</summary>
    public static bool TryReadName(string? given, out string name)
    {
        name = "";
        if (given is null || given.Length > 4 * LongestName || !IsText(given))
        {
            return false;
        }

        name = given.Trim().Normalize(NormalizationForm.FormC);
        return name.Length is >= ShortestName and <= LongestName
            && !name.EnumerateRunes().Any(rune => Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format
                or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned);

        // Half of a pair of characters can't be normalized.
        static bool IsText(string text)
        {
            for (var i = 0; i < text.Length; i++)
            {
                if (char.IsSurrogate(text[i]) && !(i + 1 < text.Length && char.IsSurrogatePair(text[i], text[++i])))
                {
                    return false;
                }
            }

            return true;
        }
    }

    public static void AddServices(IServiceCollection services, bool isDevelopment)
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
        {
            options.Cookie.Name = "arboretum";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict; // other sites can't act for the gardener
            options.Cookie.SecurePolicy = isDevelopment ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
            options.ExpireTimeSpan = TimeSpan.FromDays(30);
            options.SlidingExpiration = true;

            // There is no sign-in page to send a request to.
            options.Events.OnRedirectToLogin = context => Refuse(context.Response, StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = context => Refuse(context.Response, StatusCodes.Status403Forbidden);
            options.Events.OnValidatePrincipal = RecognizeAsync;
        });
        services.AddAuthorization();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(TriesPolicy, context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "", _ => EachMinute()));
        });
        services.AddSingleton<SignIn>();
        services.AddScoped<Gardener>();
    }

    public static void Map(RouteGroupBuilder api)
    {
        api.MapPost("/session", async (SignInRequest request, SignIn signIn, AccountStore accounts, HttpContext context, CancellationToken stop) =>
        {
            var (account, problem) = await signIn.CheckAsync(request, stop);
            if (account is null)
            {
                return problem!;
            }

            // Signing in is also how somebody who left comes back (Y13).
            if (account.LeavingSince is not null && !await accounts.ComeBackAsync(account.GardenerId, stop))
            {
                return Results.Problem("Your garden is being removed.", statusCode: StatusCodes.Status403Forbidden);
            }

            await EnterAsync(context, account);
            return Results.NoContent();
        }).AllowAnonymous().RequireRateLimiting(TriesPolicy);

        api.MapDelete("/session", async (HttpContext context) =>
        {
            await LeaveAsync(context);
            return Results.NoContent();
        }).AllowAnonymous();
    }

    /// <summary>Gives the device its cookie.</summary>
    public static Task EnterAsync(HttpContext context, Account account)
    {
        var identity = new ClaimsIdentity(
            [new Claim(GardenerClaim, account.GardenerId.ToString(CultureInfo.InvariantCulture)), new Claim(MarkClaim, account.SignInMark.ToString())],
            CookieAuthenticationDefaults.AuthenticationScheme);
        return context.SignInAsync(new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = true });
    }

    /// <summary>Takes the device's cookie back.</summary>
    public static Task LeaveAsync(HttpContext context) => context.SignOutAsync();

    /// <summary>Asks somebody who is signed in for their password again. Answers what to refuse with, or null if it is right.</summary>
    public IResult? Confirm(Account account, string password) =>
        !MayTry($"#{account.GardenerId}") ? TooManyTries()
        : !IsPassword(account.PasswordHash, password) ? Results.Problem("That isn't the password.", statusCode: StatusCodes.Status403Forbidden)
        : null;

    public void Dispose() => _tries.Dispose();

    // Without a name it is the keeper, whose page asked only for a password until there were guests.
    private async Task<(Account? Account, IResult? Problem)> CheckAsync(SignInRequest request, CancellationToken stop)
    {
        var name = "";
        if (!MayTry(request.Name is null || !TryReadName(request.Name, out name) ? "" : name.ToUpperInvariant()))
        {
            return (null, TooManyTries());
        }

        var account = request.Name is null ? await accounts.FindKeeperAsync(stop) : name.Length > 0 ? await accounts.FindByNameAsync(name, stop) : null;
        if (!IsPassword(account?.PasswordHash ?? NobodysHash, request.Password) || account is null)
        {
            return (null, Results.Problem(
                request.Name is null ? "That isn't the password." : "That name and password don't belong together.", statusCode: StatusCodes.Status401Unauthorized));
        }

        // Only somebody with the right password is told.
        return account.HasAccess ? (account, null) : (null, Results.Problem("Your access has ended.", statusCode: StatusCodes.Status403Forbidden));
    }

    private bool MayTry(string whose)
    {
        using var lease = _tries.AttemptAcquire(whose);
        return lease.IsAcquired;
    }

    private static bool IsPassword(string hash, string password) =>
        password.Length <= LongestPassword && Hasher.VerifyHashedPassword(null!, hash, password) != PasswordVerificationResult.Failed;

    // Asked of the database each time, so that ending somebody's access counts at once. The page's files and /health ask for nobody.
    private static async Task RecognizeAsync(CookieValidatePrincipalContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            return;
        }

        var services = context.HttpContext.RequestServices;
        if (long.TryParse(context.Principal?.FindFirstValue(GardenerClaim), CultureInfo.InvariantCulture, out var id)
            && await services.GetRequiredService<AccountStore>().FindAsync(id, context.HttpContext.RequestAborted) is { HasAccess: true } account
            && context.Principal!.FindFirstValue(MarkClaim) == account.SignInMark.ToString())
        {
            services.GetRequiredService<Gardener>().Is(account);
        }
        else
        {
            context.RejectPrincipal();
        }
    }

    private static FixedWindowRateLimiterOptions EachMinute() => new() { PermitLimit = TriesPerMinute, Window = TimeSpan.FromMinutes(1) };

    private static IResult TooManyTries() => Results.Problem("That was tried too often. Wait a minute.", statusCode: StatusCodes.Status429TooManyRequests);

    private static Task Refuse(HttpResponse response, int status)
    {
        response.StatusCode = status;
        return Task.CompletedTask;
    }
}

/// <summary>What a gardener types to sign in. Without a name it is the keeper.</summary>
internal sealed record SignInRequest(string Password, string? Name = null);

/// <summary>Asks for a password at the computer itself.</summary>
internal static class PasswordTool
{
    /// <summary>Prints the value of the <c>Gardener:PasswordHash</c> setting, from which the first gardener's account is made.</summary>
    public static int Run(TextReader input, TextWriter output, TextWriter messages)
    {
        if (Ask(input, messages) is not { } hash)
        {
            return 1;
        }

        output.WriteLine(hash);
        return 0;
    }

    /// <summary>Gives the keeper a new password, for when it is lost: nobody else can send them a link.</summary>
    public static async Task<int> ReplaceAsync(AccountStore accounts, TextReader input, TextWriter messages)
    {
        if (await accounts.FindKeeperAsync() is not { } keeper)
        {
            messages.WriteLine("There is no account yet. Start the program once first.");
            return 1;
        }

        if (Ask(input, messages) is not { } hash)
        {
            return 1;
        }

        await accounts.SetPasswordAsync(keeper.GardenerId, hash);
        messages.WriteLine("The password is changed, and every device has to sign in again.");
        return 0;
    }

    private static string? Ask(TextReader input, TextWriter messages)
    {
        messages.Write("Password (it will show as you type): ");
        var password = input.ReadLine() ?? "";
        if (SignIn.IsGoodPassword(password))
        {
            return SignIn.Hash(password);
        }

        messages.WriteLine(SignIn.PasswordProblem);
        return null;
    }
}
