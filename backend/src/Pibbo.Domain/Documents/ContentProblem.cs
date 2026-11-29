namespace Pibbo.Domain.Documents;

/// <summary>
/// Why content cannot be saved: the document, where in it (empty for the document itself), a
/// stable code a screen can branch on and a plain message that never repeats what was sent.
/// </summary>
public sealed record ContentProblem(string Document, string Path, string Code, string Message);
