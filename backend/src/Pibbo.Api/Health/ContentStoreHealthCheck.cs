using Microsoft.Extensions.Diagnostics.HealthChecks;
using Pibbo.Application.Abstractions;
using Pibbo.Application.Content;

namespace Pibbo.Api.Health;

/// <summary>
/// Ready only while the kinds are well formed, the content store can be reached and it holds a
/// release to serve. Asking makes the store ready first: built, and seeded when empty.
/// </summary>
public sealed class ContentStoreHealthCheck(IContentStoreReadiness readiness, ContentModel model, IReleaseStore releases) : IHealthCheck
{
    public const string ReadyTag = "ready";

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (!model.Kinds.IsValid)
        {
            return HealthCheckResult.Unhealthy("The content kinds are missing or not well formed.");
        }

        await readiness.EnsureAsync(cancellationToken);
        return await releases.CurrentAsync(cancellationToken) is null
            ? HealthCheckResult.Unhealthy("The content store cannot be reached or holds no release.")
            : HealthCheckResult.Healthy();
    }
}
