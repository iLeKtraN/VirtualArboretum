using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;

namespace VirtualArboretum.Api;

/// <summary>What only the host needs, under <c>Host</c> (ADR 0026). Without these settings nothing changes.</summary>
internal static class HostSettings
{
    public static void AddServices(WebApplicationBuilder builder)
    {
        // The keys that protect the sign-in cookie. If they were lost with an update, every device would be signed out.
        if (builder.Configuration["Host:KeysFolder"] is { Length: > 0 } keys)
        {
            builder.Services.AddDataProtection().SetApplicationName("VirtualArboretum").PersistKeysToFileSystem(new DirectoryInfo(keys));
        }

        if (builder.Configuration["Host:LogsFolder"] is { Length: > 0 } logs)
        {
            builder.Logging.Services.AddSingleton<ILoggerProvider>(new DailyLogFiles(logs, TimeProvider.System));
        }

        builder.Services.AddSingleton(services => ActivatorUtilities.CreateInstance<RemovedGardens>(
            services, new RemovedFolder(builder.Configuration["Host:RemovedFolder"] is { Length: > 0 } removed ? removed : null)));

        if (builder.Configuration["Host:BackupsFolder"] is { Length: > 0 } backups)
        {
            builder.Services.AddSingleton(services => ActivatorUtilities.CreateInstance<BackupWatch>(services, backups));
            builder.Services.AddHostedService(services => services.GetRequiredService<BackupWatch>());
        }
    }

    /// <summary>
    /// Takes the visitor's address from the program in front, so that visitors don't share one limit on password tries. Only for a
    /// host where nothing else can reach this program, because anyone who can would be believed. Only the last address counts:
    /// that is the one the program in front adds.
    /// </summary>
    public static void UseVisitorAddress(WebApplication app)
    {
        if (app.Configuration.GetValue<bool>("Host:IsBehindProxy"))
        {
            var options = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto, ForwardLimit = 1 };
            options.KnownIPNetworks.Clear();
            options.KnownIPNetworks.Add(new System.Net.IPNetwork(IPAddress.Any, 0));
            options.KnownIPNetworks.Add(new System.Net.IPNetwork(IPAddress.IPv6Any, 0));
            app.UseForwardedHeaders(options);
        }
    }
}
