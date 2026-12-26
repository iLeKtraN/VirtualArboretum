using Microsoft.Extensions.Diagnostics.HealthChecks;
using VirtualArboretum.Persistence.SqlServer;

namespace VirtualArboretum.Api;

/// <summary>What <c>/health</c> says: whether the program reaches its database (ADR 0026, H5). A failure is logged and answered with 503.</summary>
internal sealed class DatabaseCheck(GardenStore garden) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await garden.PingAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
