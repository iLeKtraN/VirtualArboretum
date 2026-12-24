using Microsoft.Net.Http.Headers;

namespace VirtualArboretum.Api;

/// <summary>
/// Serves the page that <c>npm run build</c> puts in <c>wwwroot</c>. It is only a shell: everything about the plant comes
/// from requests that need a sign-in.
/// </summary>
internal static class PageFiles
{
    // Everything the page needs is its own, so nothing from elsewhere may run, load or frame it.
    private const string SecurityPolicy = "default-src 'self'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'; object-src 'none'";

    public static void Use(WebApplication app)
    {
        app.Use((context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = SecurityPolicy;
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "no-referrer";
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                headers.CacheControl = "no-store";
            }

            return next(context);
        });
        app.UseDefaultFiles();
        app.UseStaticFiles(new StaticFileOptions
        {
            // Vite names the files in assets after their content, so they never change. The rest is asked for each time.
            OnPrepareResponse = file => file.Context.Response.Headers[HeaderNames.CacheControl] =
                file.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache",
        });
    }
}
