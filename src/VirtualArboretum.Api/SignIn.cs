using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;

namespace VirtualArboretum.Api;

/// <summary>One gardener, one password, and a cookie that lasts 30 days from the last visit (ADR 0023, 1B).</summary>
internal sealed class SignIn(string passwordHash)
{
    private const string TriesPolicy = "sign-in tries";
    private const string PasswordClaim = "password";
    private const int TriesPerMinute = 5;

    // ASP.NET Core's own salted, slow hash. It asks for a user, but doesn't use one.
    private static readonly PasswordHasher<object> Hasher = new();

    // Changes with the password, so that a new password signs every device out.
    private readonly string _passwordMark = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(passwordHash)));

    public static string Hash(string password) => Hasher.HashPassword(null!, password);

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
            options.Events.OnValidatePrincipal = context =>
            {
                var signIn = context.HttpContext.RequestServices.GetRequiredService<SignIn>();
                if (context.Principal?.FindFirstValue(PasswordClaim) != signIn._passwordMark)
                {
                    context.RejectPrincipal();
                }

                return Task.CompletedTask;
            };
        });
        services.AddAuthorization();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(TriesPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = TriesPerMinute, Window = TimeSpan.FromMinutes(1) }));
        });
    }

    public static void Map(RouteGroupBuilder api)
    {
        api.MapPost("/session", async (SignInRequest request, SignIn signIn, HttpContext context) =>
        {
            if (!signIn.IsPassword(request.Password))
            {
                return Results.Problem("That isn't the password.", statusCode: StatusCodes.Status401Unauthorized);
            }

            var identity = new ClaimsIdentity([new Claim(PasswordClaim, signIn._passwordMark)], CookieAuthenticationDefaults.AuthenticationScheme);
            await context.SignInAsync(new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = true });
            return Results.NoContent();
        }).AllowAnonymous().RequireRateLimiting(TriesPolicy);

        api.MapDelete("/session", async (HttpContext context) =>
        {
            await context.SignOutAsync();
            return Results.NoContent();
        }).AllowAnonymous();
    }

    private bool IsPassword(string password) =>
        Hasher.VerifyHashedPassword(null!, passwordHash, password) != PasswordVerificationResult.Failed;

    private static Task Refuse(HttpResponse response, int status)
    {
        response.StatusCode = status;
        return Task.CompletedTask;
    }
}

/// <summary>What the gardener types to sign in.</summary>
internal sealed record SignInRequest(string Password);

/// <summary>Turns a password into the value of the <c>Gardener:PasswordHash</c> setting.</summary>
internal static class PasswordTool
{
    private const int MinimumLength = 12;

    public static int Run(TextReader input, TextWriter output, TextWriter messages)
    {
        messages.Write("Password (it will show as you type): ");
        var password = input.ReadLine() ?? "";
        if (password.Length < MinimumLength)
        {
            messages.WriteLine($"Use at least {MinimumLength} characters.");
            return 1;
        }

        output.WriteLine(SignIn.Hash(password));
        return 0;
    }
}
