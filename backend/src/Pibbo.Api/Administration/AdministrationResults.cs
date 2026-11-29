using Microsoft.AspNetCore.Http.HttpResults;
using Pibbo.Api.Contracts;
using Pibbo.Application.Administration;
using Pibbo.Domain.Documents;

namespace Pibbo.Api.Administration;

/// <summary>
/// How a change is answered. Content problems are validation problem details: <c>errors</c> keyed
/// <c>"{document}:{path}"</c>, and <c>problems</c> listing each with its code. A message never
/// repeats a value that was sent.
/// </summary>
public static class AdministrationResults
{
    public static IResult Change<T, TResponse>(
        ChangeResult<T> result,
        Func<T, TResponse> toResponse,
        Func<T, string>? created = null,
        Action<T>? onSuccess = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        switch (result.Outcome)
        {
            case ChangeOutcome.Done:
                onSuccess?.Invoke(result.Value!);
                return TypedResults.Ok(toResponse(result.Value!));
            case ChangeOutcome.Created:
                onSuccess?.Invoke(result.Value!);
                return TypedResults.Created(created?.Invoke(result.Value!), toResponse(result.Value!));
            default:
                return Refusal(result);
        }
    }

    /// <summary>A read of the draft, the kinds or the releases: 200 with the body, or why there is none.</summary>
    public static IResult Read<T, TResponse>(Pibbo.Application.Content.ContentResult<T> result, Func<T, TResponse> toResponse, string what)
        where T : class =>
        Endpoints.Responses.Refusal(result, what) ?? TypedResults.Ok(toResponse(result.Value!));

    /// <summary>A change that answers with no body when it is done: 204.</summary>
    public static IResult Removal<T>(ChangeResult<T> result) =>
        result.Outcome is ChangeOutcome.Done or ChangeOutcome.Created ? TypedResults.NoContent() : Refusal(result);

    public static IResult Refusal<T>(ChangeResult<T> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.Outcome switch
        {
            ChangeOutcome.NotFound => Problem(StatusCodes.Status404NotFound, "Nothing is there."),
            ChangeOutcome.Invalid => Problems(StatusCodes.Status400BadRequest, "The content does not pass the check.", result.ProblemList),
            ChangeOutcome.Conflict when result.ProblemList.Count > 0 => Problems(
                StatusCodes.Status409Conflict,
                "The change would leave other documents that do not pass the check. Change them together.",
                result.ProblemList),
            ChangeOutcome.Conflict when result.UsedBy is { Count: > 0 } usedBy => UsedBy(usedBy),
            ChangeOutcome.Conflict => Problem(StatusCodes.Status409Conflict, "The draft kept changing. Read it again and retry."),
            ChangeOutcome.PreconditionFailed => Problem(
                StatusCodes.Status412PreconditionFailed,
                "The document changed since it was read. Read it again before changing it."),
            ChangeOutcome.PreconditionRequired => Problem(
                StatusCodes.Status428PreconditionRequired,
                "Send the ETag of the document as read, in If-Match."),
            ChangeOutcome.Unchanged => Problem(StatusCodes.Status409Conflict, "There is nothing to publish: the draft equals the release served."),
            _ => Problem(StatusCodes.Status503ServiceUnavailable, "The content kinds cannot be read just now."),
        };
    }

    private static ProblemHttpResult Problem(int status, string title) =>
        TypedResults.Problem(statusCode: status, title: title, type: TypeOf(status));

    /// <summary>The statuses ASP.NET Core names no type for.</summary>
    private static string? TypeOf(int status) => status switch
    {
        StatusCodes.Status412PreconditionFailed => "https://tools.ietf.org/html/rfc9110#section-15.5.13",
        StatusCodes.Status428PreconditionRequired => "https://tools.ietf.org/html/rfc6585#section-3",
        _ => null,
    };

    private static ProblemHttpResult Problems(int status, string title, IReadOnlyList<ContentProblem> problems)
    {
        var details = new HttpValidationProblemDetails(problems
            .GroupBy(problem => $"{problem.Document}:{problem.Path}", StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Select(problem => problem.Message).ToArray(), StringComparer.Ordinal))
        {
            Status = status,
            Title = title,
        };
        details.Extensions["problems"] = problems.Select(ProblemResponse.From).ToArray();
        return TypedResults.Problem(details);
    }

    private static ProblemHttpResult UsedBy(IReadOnlyList<string> usedBy)
    {
        var details = new Microsoft.AspNetCore.Mvc.ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Documents still use it. Change them first.",
        };
        details.Extensions["usedBy"] = usedBy;
        return TypedResults.Problem(details);
    }
}
