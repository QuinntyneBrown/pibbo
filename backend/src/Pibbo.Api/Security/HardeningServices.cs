using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace Pibbo.Api.Security;

public static class HardeningServices
{
    /// <summary>Health probes and the metrics scrape: never redirected, never rate-limited.</summary>
    public static bool IsProbe(PathString path) =>
        path.StartsWithSegments("/health") || path.StartsWithSegments(Observability.MetricsServices.ScrapePath);

    /// <summary>The CORS policy for every path outside <c>/api/v1/admin</c>: the frontend origin may read.</summary>
    public const string FrontendPolicy = "Frontend";

    /// <summary>The CORS policy for <c>/api/v1/admin</c>: the administration origin may call it.</summary>
    public const string AdministrationPolicy = "Administration";

    /// <summary>CORS for the configured frontend and administration origins, the rate limit and the HTTPS redirect.</summary>
    public static IServiceCollection AddHardening(this IServiceCollection services, IConfiguration configuration)
    {
        var frontendOrigin = configuration["Cors:FrontendOrigin"];
        var adminOrigin = configuration["Cors:AdminOrigin"];
        services.AddCors(cors =>
        {
            // With no origin configured, none is allowed: the frontend is served from the same origin.
            cors.AddPolicy(FrontendPolicy, policy =>
            {
                if (!string.IsNullOrWhiteSpace(frontendOrigin))
                {
                    policy.WithOrigins(frontendOrigin.TrimEnd('/')).WithMethods("GET", "HEAD");
                }
            });

            // The administration site sends its token in a header, never a cookie, so no credentials are allowed.
            cors.AddPolicy(AdministrationPolicy, policy =>
            {
                if (!string.IsNullOrWhiteSpace(adminOrigin))
                {
                    policy.WithOrigins(adminOrigin.TrimEnd('/'))
                        .WithMethods("GET", "PUT", "POST", "DELETE")
                        .WithHeaders("Authorization", "Content-Type", "If-Match")
                        .WithExposedHeaders("ETag", "Location");
                }
            });
        });

        var requestsPerMinute = configuration.GetValue("RateLimit:RequestsPerMinute", 300);
        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Counted by address in memory only; the address is never written down. Idle
            // partitions are dropped by the limiter, so the count does not grow without bound.
            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                IsProbe(context.Request.Path)
                    ? RateLimitPartition.GetNoLimiter("probe")
                    : RateLimitPartition.GetFixedWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = requestsPerMinute,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                        }));

            limiter.OnRejected = async (rejected, _) =>
            {
                var retryAfter = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait)
                    ? wait
                    : TimeSpan.FromMinutes(1);
                var response = rejected.HttpContext.Response;
                response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
                await rejected.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(
                    new ProblemDetailsContext
                    {
                        HttpContext = rejected.HttpContext,
                        ProblemDetails = new ProblemDetails
                        {
                            Type = "https://tools.ietf.org/html/rfc6585#section-4",
                            Status = StatusCodes.Status429TooManyRequests,
                            Title = "Too many requests. Try again shortly.",
                        },
                    });
            };
        });

        services.AddHttpsRedirection(redirect =>
        {
            redirect.RedirectStatusCode = StatusCodes.Status308PermanentRedirect;
            redirect.HttpsPort = configuration.GetValue("Transport:HttpsPort", 443);
        });

        return services;
    }

    /// <summary>CORS by path: the administration policy under <c>/api/v1/admin</c>, the frontend policy everywhere else.</summary>
    public static IApplicationBuilder UsePibboCors(this WebApplication app)
    {
        app.UseWhen(
            context => Administration.AdministrationServices.IsAdministration(context.Request.Path),
            branch => branch.UseCors(AdministrationPolicy));
        app.UseWhen(
            context => !Administration.AdministrationServices.IsAdministration(context.Request.Path),
            branch => branch.UseCors(FrontendPolicy));
        return app;
    }

    /// <summary>
    /// Redirects HTTP to HTTPS unless <c>Transport:RequireHttps</c> is false. A probe or a scrape
    /// is not redirected: a redirect would read as healthy, and scrapers speak plain HTTP.
    /// </summary>
    public static IApplicationBuilder UseHttpsOnly(this WebApplication app)
    {
        if (app.Configuration.GetValue("Transport:RequireHttps", true))
        {
            app.UseWhen(
                context => !IsProbe(context.Request.Path),
                branch => branch.UseHttpsRedirection());
        }

        return app;
    }
}
