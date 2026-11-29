using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pibbo.Application.Abstractions;
using Pibbo.Infrastructure.Assets;
using Pibbo.Infrastructure.Kinds;
using Pibbo.Infrastructure.Persistence;
using Pibbo.Infrastructure.Seeding;
using Pibbo.Infrastructure.Stores;

namespace Pibbo.Infrastructure;

public static class InfrastructureServices
{
    /// <summary>
    /// The content database (SQLite), the draft and release stores over it, the blob store on the
    /// file system, the kinds read from files, and the seeding of an empty store from the pack.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        ContentStoreOptions content,
        string connectionString)
    {
        services.AddSingleton(content);
        services.AddDbContext<ContentDbContext>(database => database.UseSqlite(connectionString));
        services.AddScoped<EfDraftStore>();
        services.AddScoped<IDraftStore>(provider => provider.GetRequiredService<EfDraftStore>());
        services.AddScoped<EfReleaseStore>();
        services.AddScoped<IReleaseStore>(provider => provider.GetRequiredService<EfReleaseStore>());
        services.AddSingleton<IBlobStore, FileBlobStore>();
        services.AddSingleton<IKindSource, FileKindSource>();
        services.AddSingleton<IPackFiles, PackFiles>();
        services.AddSingleton<ContentPackReader>();
        services.AddSingleton<ContentSeeder>();
        services.AddSingleton<IContentStoreReadiness>(provider => provider.GetRequiredService<ContentSeeder>());
        return services;
    }
}
