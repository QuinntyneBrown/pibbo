using Microsoft.Extensions.Logging;
using Pibbo.Application.Abstractions;
using Pibbo.Domain.Checking;
using Pibbo.Domain.Kinds;

namespace Pibbo.Infrastructure.Kinds;

/// <summary>
/// Reads <c>{Root}/kinds/*.json</c> and <c>definitions.json</c> once, checks them and keeps the
/// result for as long as the process runs: a kind changes with the code that reads it, so only a
/// deploy changes the kinds. While the folder is not there yet (a mount that comes late) it is
/// looked for again; once read, it is never read again.
/// </summary>
public sealed partial class FileKindSource(ContentStoreOptions options, ILogger<FileKindSource> log) : IKindSource
{
    private const string DefinitionsFile = "definitions.json";

    private readonly Lock _lock = new();
    private KindCatalogResult? _read;
    private bool _toldMissing;

    public KindCatalogResult Kinds
    {
        get
        {
            if (_read is { } read)
            {
                return read;
            }

            lock (_lock)
            {
                return _read ?? ReadOnce();
            }
        }
    }

    private KindCatalogResult ReadOnce()
    {
        var folder = options.KindsDirectory;
        if (!Directory.Exists(folder))
        {
            if (!_toldMissing)
            {
                _toldMissing = true;
                KindsMissing(log);
            }

            return new KindCatalogResult(null, [new KindProblem(string.Empty, string.Empty, "The kinds folder is missing.")]);
        }

        var files = Directory.EnumerateFiles(folder, "*.json")
            .Where(file => !string.Equals(Path.GetFileName(file), DefinitionsFile, StringComparison.Ordinal))
            .ToDictionary(file => Path.GetFileNameWithoutExtension(file), File.ReadAllText, StringComparer.Ordinal);
        var definitions = Path.Combine(folder, DefinitionsFile);
        var result = KindCatalog.Read(files, File.Exists(definitions) ? File.ReadAllText(definitions) : null, RuleLibrary.Standard);
        foreach (var problem in result.Problems)
        {
            KindNotWellFormed(log, problem.Kind, problem.Path, problem.Message);
        }

        if (result.IsValid)
        {
            KindsRead(log, result.Catalog!.Kinds.Count);
        }

        _read = result;
        return result;
    }

    [LoggerMessage(EventId = 20, Level = LogLevel.Information, Message = "Read {Kinds} content kinds")]
    private static partial void KindsRead(ILogger logger, int kinds);

    [LoggerMessage(EventId = 21, Level = LogLevel.Error, Message = "The content kind {Kind} is not well formed at {Path}: {Reason}")]
    private static partial void KindNotWellFormed(ILogger logger, string kind, string path, string reason);

    [LoggerMessage(EventId = 22, Level = LogLevel.Warning, Message = "The content kinds folder is missing; no content can be checked or served")]
    private static partial void KindsMissing(ILogger logger);
}
