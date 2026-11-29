using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pibbo.Application.Abstractions;
using Pibbo.Domain.Documents;
using Pibbo.Infrastructure.Persistence;

namespace Pibbo.Infrastructure.Stores;

/// <summary>
/// The draft over <c>draft_state</c>, <c>draft_documents</c> and <c>assets</c>. Each write is one
/// <c>SaveChangesAsync</c> that also raises <c>draft_state.Version</c>, a concurrency token, so a
/// write planned against a draft that has moved changes nothing.
/// </summary>
public sealed class EfDraftStore(ContentDbContext database) : IDraftStore
{
    /// <remarks>
    /// The three reads share one read transaction on a relational store, so they see one draft
    /// even while a write lands between them: a release is always one whole draft.
    /// </remarks>
    public async Task<Draft> ReadAsync(CancellationToken cancellationToken)
    {
        await using var snapshot = await ReadSnapshot.BeginAsync(database, cancellationToken);
        var version = await database.DraftState.AsNoTracking()
            .Where(state => state.Id == DraftStateRow.OnlyId)
            .Select(state => (long?)state.Version)
            .FirstOrDefaultAsync(cancellationToken) ?? 0;
        var documents = await database.DraftDocuments.AsNoTracking().OrderBy(row => row.Id).ToListAsync(cancellationToken);
        var assets = await database.Assets.AsNoTracking().OrderBy(row => row.Path).ToListAsync(cancellationToken);
        return new Draft(
            version,
            [.. documents.Select(row => new DraftDocument(Rows.Document(row.Id, row.Kind, row.Body), row.SavedBy, row.SavedAt))],
            [.. assets.Select(row => new AssetEntry(row.Path, row.Hash, row.ContentType, row.Size, row.UploadedBy, row.UploadedAt))]);
    }

    public async Task<bool> TryWriteAsync(Draft read, DraftChange change, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(change);
        try
        {
            var state = await database.DraftState.FirstOrDefaultAsync(row => row.Id == DraftStateRow.OnlyId, cancellationToken);
            if (state is null)
            {
                state = new DraftStateRow { Id = DraftStateRow.OnlyId, Version = 0 };
                database.DraftState.Add(state);
            }

            if (state.Version != read.Version)
            {
                return false;
            }

            state.Version = read.Version + 1;
            await ApplyDocumentsAsync(change, cancellationToken);
            await ApplyAssetsAsync(change, cancellationToken);
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            // The draft moved under this write (or its first row was added by another): nothing was written.
            return false;
        }
        finally
        {
            database.ChangeTracker.Clear();
        }
    }

    private async Task ApplyDocumentsAsync(DraftChange change, CancellationToken cancellationToken)
    {
        var saved = change.SaveDocuments.Select(document => document.Document.Id).ToHashSet(StringComparer.Ordinal);
        var touched = saved.Concat(change.RemoveDocuments).ToHashSet(StringComparer.Ordinal);
        var rows = change.ReplaceAllDocuments
            ? await database.DraftDocuments.ToListAsync(cancellationToken)
            : await database.DraftDocuments.Where(row => touched.Contains(row.Id)).ToListAsync(cancellationToken);
        var existing = rows.ToDictionary(row => row.Id, StringComparer.Ordinal);
        foreach (var row in rows.Where(row => change.ReplaceAllDocuments ? !saved.Contains(row.Id) : change.RemoveDocuments.Contains(row.Id)))
        {
            database.DraftDocuments.Remove(row);
        }

        foreach (var save in change.SaveDocuments)
        {
            var document = save.Document;
            if (existing.TryGetValue(document.Id, out var row))
            {
                row.Kind = document.Kind;
                row.Body = document.Body.GetRawText();
                row.ETag = document.ETag;
                row.SavedBy = save.SavedBy;
                row.SavedAt = save.SavedAt;
            }
            else
            {
                database.DraftDocuments.Add(new DraftDocumentRow
                {
                    Id = document.Id,
                    Kind = document.Kind,
                    Body = document.Body.GetRawText(),
                    ETag = document.ETag,
                    SavedBy = save.SavedBy,
                    SavedAt = save.SavedAt,
                });
            }
        }
    }

    private async Task ApplyAssetsAsync(DraftChange change, CancellationToken cancellationToken)
    {
        if (!change.ReplaceAllAssets && change.SaveAssets.Count == 0 && change.RemoveAssets.Count == 0)
        {
            return;
        }

        var saved = change.SaveAssets.Select(asset => asset.Path).ToHashSet(StringComparer.Ordinal);
        var touched = saved.Concat(change.RemoveAssets).ToHashSet(StringComparer.Ordinal);
        var rows = change.ReplaceAllAssets
            ? await database.Assets.ToListAsync(cancellationToken)
            : await database.Assets.Where(row => touched.Contains(row.Path)).ToListAsync(cancellationToken);
        var existing = rows.ToDictionary(row => row.Path, StringComparer.Ordinal);
        foreach (var row in rows.Where(row => change.ReplaceAllAssets ? !saved.Contains(row.Path) : change.RemoveAssets.Contains(row.Path)))
        {
            database.Assets.Remove(row);
        }

        foreach (var asset in change.SaveAssets)
        {
            if (existing.TryGetValue(asset.Path, out var row))
            {
                row.Hash = asset.Hash;
                row.ContentType = asset.ContentType;
                row.Size = asset.Size;
                row.UploadedBy = asset.UploadedBy;
                row.UploadedAt = asset.UploadedAt;
            }
            else
            {
                database.Assets.Add(new AssetRow
                {
                    Path = asset.Path,
                    Hash = asset.Hash,
                    ContentType = asset.ContentType,
                    Size = asset.Size,
                    UploadedBy = asset.UploadedBy,
                    UploadedAt = asset.UploadedAt,
                });
            }
        }
    }
}

/// <summary>
/// A read-only transaction around several reads. On SQLite it is deferred, so it takes only a
/// shared lock at its first read and keeps it until it ends: readers run together, and a write
/// commits once they are done. A store with no transactions (EF InMemory) reads without one.
/// </summary>
internal sealed class ReadSnapshot : IAsyncDisposable
{
    private readonly ContentDbContext _database;
    private readonly System.Data.Common.DbTransaction _transaction;

    private ReadSnapshot(ContentDbContext database, System.Data.Common.DbTransaction transaction)
    {
        _database = database;
        _transaction = transaction;
    }

    public static async Task<ReadSnapshot?> BeginAsync(ContentDbContext database, CancellationToken cancellationToken)
    {
        if (!database.Database.IsRelational() || database.Database.CurrentTransaction is not null)
        {
            return null;
        }

        await database.Database.OpenConnectionAsync(cancellationToken);
        var connection = database.Database.GetDbConnection();
        var transaction = connection is Microsoft.Data.Sqlite.SqliteConnection sqlite
            ? sqlite.BeginTransaction(deferred: true)
            : await connection.BeginTransactionAsync(cancellationToken);
        await database.Database.UseTransactionAsync(transaction, cancellationToken);
        return new ReadSnapshot(database, transaction);
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _transaction.CommitAsync();
        }
        finally
        {
            await _database.Database.UseTransactionAsync(null);
            await _transaction.DisposeAsync();
            await _database.Database.CloseConnectionAsync();
        }
    }
}

/// <summary>How a stored body becomes a document again.</summary>
internal static class Rows
{
    /// <summary>A stored body passed the check when it was written, so it is read with the reader's own limits.</summary>
    public static ContentDocument Document(string id, string kind, string body)
    {
        using var json = JsonDocument.Parse(body);
        return new ContentDocument(id, kind, json.RootElement);
    }
}
