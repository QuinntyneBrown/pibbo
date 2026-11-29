using Pibbo.Application.Abstractions;

namespace Pibbo.Application.Administration;

/// <summary>Either a refusal, or a change to write and what to answer once it is written.</summary>
public sealed record DraftPlan<T>(ChangeResult<T> Answer, DraftChange? Change)
{
    public static DraftPlan<T> Refuse(ChangeResult<T> answer) => new(answer, null);

    public static DraftPlan<T> Write(DraftChange change, ChangeResult<T> answer) => new(answer, change);
}

/// <summary>
/// The one shape of every change to the draft: read it, plan the change against it (checking the
/// draft it would leave), then write only if the draft has not moved meanwhile. When it has, the
/// change is planned again against the new draft, at most <see cref="Attempts"/> times.
/// </summary>
public static class DraftWrites
{
    public const int Attempts = 3;

    public static async Task<ChangeResult<T>> WriteAsync<T>(
        IDraftStore drafts,
        Func<Draft, CancellationToken, Task<DraftPlan<T>>> plan,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(drafts);
        ArgumentNullException.ThrowIfNull(plan);
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var draft = await drafts.ReadAsync(cancellationToken);
            var planned = await plan(draft, cancellationToken);
            if (planned.Change is null || await drafts.TryWriteAsync(draft, planned.Change, cancellationToken))
            {
                return planned.Answer;
            }
        }

        return ChangeResult<T>.Of(ChangeOutcome.Conflict);
    }

    public static Task<ChangeResult<T>> WriteAsync<T>(
        IDraftStore drafts,
        Func<Draft, DraftPlan<T>> plan,
        CancellationToken cancellationToken) =>
        WriteAsync(drafts, (draft, _) => Task.FromResult(plan(draft)), cancellationToken);
}
