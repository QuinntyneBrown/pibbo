using Pibbo.Application.Abstractions;

namespace Pibbo.Application.Administration;

/// <summary>
/// <c>If-Match</c> for one document, compared strongly: a weak tag never matches and <c>*</c>
/// matches any document that exists. A document that exists may not be changed without one; a
/// tag sent for a document that does not exist matches nothing.
/// </summary>
public static class Preconditions
{
    public const string Any = "*";

    /// <summary>Null when the change may go ahead; otherwise 428 or 412.</summary>
    public static ChangeOutcome? Check(DraftDocument? current, IReadOnlyList<string>? ifMatch, bool required)
    {
        if (ifMatch is null)
        {
            return required && current is not null ? ChangeOutcome.PreconditionRequired : null;
        }

        return current is not null && ifMatch.Any(tag => tag == Any || string.Equals(tag, current.Document.ETag, StringComparison.Ordinal))
            ? null
            : ChangeOutcome.PreconditionFailed;
    }
}
