using Pibbo.Domain.Documents;

namespace Pibbo.Application.Administration;

public enum ChangeOutcome
{
    /// <summary>Done: 200 (204 for a removal).</summary>
    Done,

    /// <summary>Done, and something new was made: 201.</summary>
    Created,

    NotFound,

    /// <summary>A problem is in what the request sent: 400 with the problems.</summary>
    Invalid,

    /// <summary>What was sent is well formed but the draft it would leave is not, a file is still used, or the draft kept moving: 409.</summary>
    Conflict,

    /// <summary>The ETag sent is no longer current: 412.</summary>
    PreconditionFailed,

    /// <summary>A document that exists was changed without an ETag: 428.</summary>
    PreconditionRequired,

    /// <summary>There is nothing to publish: the draft equals the release served. 409.</summary>
    Unchanged,

    /// <summary>The kinds cannot be read, so nothing can be checked: 503.</summary>
    Unavailable,
}

/// <summary>What a change to the draft or the releases did, or why it did nothing. The API maps each outcome to a status.</summary>
public sealed record ChangeResult<T>(
    ChangeOutcome Outcome,
    T? Value = default,
    IReadOnlyList<ContentProblem>? Problems = null,
    IReadOnlyList<string>? UsedBy = null)
{
    public IReadOnlyList<ContentProblem> ProblemList => Problems ?? [];

    public static ChangeResult<T> Of(ChangeOutcome outcome) => new(outcome);

    public static ChangeResult<T> Done(T value) => new(ChangeOutcome.Done, value);

    public static ChangeResult<T> Created(T value) => new(ChangeOutcome.Created, value);

    /// <summary>
    /// The draft a change would leave has problems: 400 when one is in a document the request
    /// sent, 409 when every one is in a document it did not send.
    /// </summary>
    public static ChangeResult<T> Refused(IReadOnlyList<ContentProblem> problems, IReadOnlySet<string> sent) =>
        new(problems.Any(problem => sent.Contains(problem.Document)) ? ChangeOutcome.Invalid : ChangeOutcome.Conflict, Problems: problems);

    public static ChangeResult<T> InUse(IReadOnlyList<string> usedBy) => new(ChangeOutcome.Conflict, UsedBy: usedBy);
}
