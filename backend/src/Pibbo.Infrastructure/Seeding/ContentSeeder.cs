using System.Data.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Pibbo.Application.Abstractions;
using Pibbo.Application.Seeding;
using Pibbo.Infrastructure.Persistence;

namespace Pibbo.Infrastructure.Seeding;

/// <summary>
/// Makes the store ready before the first read, once per process and one request at a time:
/// applies the migrations, then seeds an empty store from the reviewed pack. A pack that fails is
/// logged and leaves the store empty; it is tried again only once the pack's files change. Once
/// the store holds a release (seeded, or published by staff or another instance), this does nothing more.
/// </summary>
public sealed partial class ContentSeeder(
    IServiceScopeFactory scopes,
    ContentPackReader pack,
    ILogger<ContentSeeder> log) : IContentStoreReadiness, IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile bool _ready;
    private bool _built;
    private string? _failed;

    public void Dispose() => _gate.Dispose();

    public async Task EnsureAsync(CancellationToken cancellationToken)
    {
        if (_ready)
        {
            return;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_ready)
            {
                return;
            }

            await using var scope = scopes.CreateAsyncScope();
            if (!_built)
            {
                var database = scope.ServiceProvider.GetRequiredService<ContentDbContext>().Database;
                if (database.IsRelational())
                {
                    await database.MigrateAsync(cancellationToken);
                }
                else
                {
                    await database.EnsureCreatedAsync(cancellationToken);
                }

                _built = true;
            }

            // A release published since (by staff, or by another instance) makes the store ready
            // whatever the pack holds; the pack is read again only once its files change.
            if (await scope.ServiceProvider.GetRequiredService<IReleaseStore>().CurrentAsync(cancellationToken) is not null)
            {
                _ready = true;
                return;
            }

            var fingerprint = pack.Fingerprint();
            if (fingerprint == _failed)
            {
                return;
            }

            var seeded = await scope.ServiceProvider.GetRequiredService<ISender>()
                .Send(new SeedContentCommand(await pack.ReadAsync(cancellationToken)), cancellationToken);
            switch (seeded.Outcome)
            {
                case SeedOutcome.Published:
                    Seeded(log, seeded.Documents, seeded.Assets);
                    _ready = true;
                    break;
                case SeedOutcome.AlreadyHeld:
                    _ready = true;
                    break;
                default:
                    foreach (var reason in seeded.Reasons)
                    {
                        NotSeeded(log, reason);
                    }

                    _failed = fingerprint;
                    break;
            }
        }
        catch (DbException exception)
        {
            // Not reachable is a state, not a fault: reads answer 503 and readiness fails.
            Unreachable(log, exception);
        }
        finally
        {
            _gate.Release();
        }
    }

    [LoggerMessage(EventId = 10, Level = LogLevel.Information, Message = "Published the reviewed content pack as release 1: {Documents} documents, {Assets} files")]
    private static partial void Seeded(ILogger logger, int documents, int assets);

    [LoggerMessage(EventId = 11, Level = LogLevel.Warning, Message = "The reviewed content pack was not published: {Problem}")]
    private static partial void NotSeeded(ILogger logger, string problem);

    [LoggerMessage(EventId = 12, Level = LogLevel.Error, Message = "The content database cannot be reached")]
    private static partial void Unreachable(ILogger logger, Exception exception);
}
