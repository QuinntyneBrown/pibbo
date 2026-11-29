using Pibbo.Application;
using Pibbo.Infrastructure;

namespace Pibbo.Api;

public static class ContentServices
{
    public const string ConnectionStringName = "Content";

    public static IServiceCollection AddContent(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var connectionString = ConnectionString(configuration, environment);
        var options = (configuration.GetSection(ContentStoreOptions.Section).Get<ContentStoreOptions>() ?? new ContentStoreOptions())
            .Resolve(environment.ContentRootPath, connectionString);

        services.AddApplication();
        services.AddInfrastructure(options, connectionString);
        return services;
    }

    /// <summary>The configured connection string, or a SQLite file in the application's data folder.</summary>
    private static string ConnectionString(IConfiguration configuration, IHostEnvironment environment)
    {
        if (configuration.GetConnectionString(ConnectionStringName) is { Length: > 0 } configured)
        {
            return configured;
        }

        var folder = Path.Combine(environment.ContentRootPath, "data");
        Directory.CreateDirectory(folder);
        return $"Data Source={Path.Combine(folder, "pibbo-content.db")}";
    }
}
