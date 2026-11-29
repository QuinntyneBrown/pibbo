namespace Pibbo.Domain.Kinds;

/// <summary>Why a kind file, or the shared definitions, is not well formed: which kind, where in its file, and why.</summary>
public sealed record KindProblem(string Kind, string Path, string Message);
