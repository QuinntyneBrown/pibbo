using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pibbo.Application.Abstractions;
using Pibbo.Infrastructure.Persistence;

namespace Pibbo.Infrastructure.Stores;

/// <summary>
/// The releases over <c>releases</c>, <c>release_documents</c> and <c>release_assets</c>. It only
/// inserts and reads: no release is ever updated or deleted. A release and all its rows are added
/// by one <c>SaveChangesAsync</c>, and the key on its number lets only one publisher take a number.
/// </summary>
public sealed partial class EfReleaseStore(ContentDbContext database, ILogger<EfReleaseStore> log) : IReleaseStore
{
    public async Task<ReleaseSummary?> CurrentAsync(CancellationToken cancellationToken)
    {
        try
        {
            return (await Summaries(database.Releases.AsNoTracking().OrderByDescending(row => row.Number).Take(1))
                .ToListAsync(cancellationToken)).FirstOrDefault();
        }
        catch (DbException exception)
        {
            // Not reachable is a state, not a fault: the caller answers 503 and readiness fails.
            Unreachable(log, exception);
            return null;
        }
    }

    public async Task<Release?> ReadAsync(int number, CancellationToken cancellationToken)
    {
        var summary = (await Summaries(database.Releases.AsNoTracking().Where(row => row.Number == number))
            .ToListAsync(cancellationToken)).FirstOrDefault();
        if (summary is null)
        {
            return null;
        }

        var documents = await database.ReleaseDocuments.AsNoTracking()
            .Where(row => row.ReleaseNumber == number)
            .OrderBy(row => row.DocumentId)
            .ToListAsync(cancellationToken);
        var assets = await database.ReleaseAssets.AsNoTracking()
            .Where(row => row.ReleaseNumber == number)
            .OrderBy(row => row.Path)
            .ToListAsync(cancellationToken);
        return new Release(
            summary,
            [.. documents.Select(row => Rows.Document(row.DocumentId, row.Kind, row.Body))],
            [.. assets.Select(row => new ReleaseAsset(row.Path, row.Hash, row.ContentType, row.Size))]);
    }

    public async Task<IReadOnlyList<ReleaseSummary>> ListAsync(int? before, int limit, CancellationToken cancellationToken) =>
        await Summaries(database.Releases.AsNoTracking()
                .Where(row => before == null || row.Number < before)
                .OrderByDescending(row => row.Number)
                .Take(limit))
            .ToListAsync(cancellationToken);

    public async Task<ReleaseSummary?> TryAddAsync(int expectedNumber, Release release, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(release);
        if (release.Summary.Number != expectedNumber)
        {
            throw new ArgumentException("A release is added under its own number.", nameof(release));
        }

        database.Releases.Add(new ReleaseRow
        {
            Number = expectedNumber,
            ETag = release.Summary.ETag,
            PublishedBy = release.Summary.PublishedBy,
            PublishedAt = release.Summary.PublishedAt,
            Note = release.Summary.Note,
        });
        database.ReleaseDocuments.AddRange(release.Documents.Select(document => new ReleaseDocumentRow
        {
            ReleaseNumber = expectedNumber,
            DocumentId = document.Id,
            Kind = document.Kind,
            Body = document.Body.GetRawText(),
            ETag = document.ETag,
        }));
        database.ReleaseAssets.AddRange(release.Assets.Select(asset => new ReleaseAssetRow
        {
            ReleaseNumber = expectedNumber,
            Path = asset.Path,
            Hash = asset.Hash,
            ContentType = asset.ContentType,
            Size = asset.Size,
        }));
        try
        {
            if (await database.Releases.AsNoTracking().AnyAsync(row => row.Number == expectedNumber, cancellationToken))
            {
                return null;
            }

            await database.SaveChangesAsync(cancellationToken);
            return release.Summary with { Documents = release.Documents.Count, Assets = release.Assets.Count };
        }
        catch (DbUpdateException)
        {
            // Another publisher took the number first; none of this release's rows were written.
            return null;
        }
        finally
        {
            database.ChangeTracker.Clear();
        }
    }

    /// <summary>Each release with its counts, in one query.</summary>
    private IQueryable<ReleaseSummary> Summaries(IQueryable<ReleaseRow> releases) =>
        releases.Select(row => new ReleaseSummary(
            row.Number,
            row.ETag,
            row.PublishedBy,
            row.PublishedAt,
            row.Note,
            database.ReleaseDocuments.Count(document => document.ReleaseNumber == row.Number),
            database.ReleaseAssets.Count(asset => asset.ReleaseNumber == row.Number)));

    [LoggerMessage(EventId = 13, Level = LogLevel.Error, Message = "The content database cannot be reached")]
    private static partial void Unreachable(ILogger logger, Exception exception);
}
