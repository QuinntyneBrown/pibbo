using Microsoft.Net.Http.Headers;
using Pibbo.Application.Content;
using Pibbo.Application.Content.Queries;

namespace Pibbo.Api.Endpoints;

/// <summary>How a read is answered: problem details, or the body with its ETag, or 304 when the caller holds it already.</summary>
public static class Responses
{
    public static IResult Respond<TValue, TResponse>(
        HttpContext http,
        ContentResult<TValue> result,
        Func<TValue, TResponse> toResponse,
        string what)
        where TValue : class
    {
        if (Refusal(result, what) is { } refusal)
        {
            return refusal;
        }

        return NotModified(http, result.ETag!) ? TypedResults.StatusCode(StatusCodes.Status304NotModified) : TypedResults.Ok(toResponse(result.Value!));
    }

    /// <summary>A file, with its content type and its hash as ETag. Its stream is closed when it is not sent.</summary>
    public static IResult RespondFile(HttpContext http, ContentResult<ServedFile> result)
    {
        if (Refusal(result, "The file") is { } refusal)
        {
            return refusal;
        }

        var file = result.Value!;
        if (NotModified(http, result.ETag!))
        {
            file.Content.Dispose();
            return TypedResults.StatusCode(StatusCodes.Status304NotModified);
        }

        http.Response.ContentLength = file.Asset.Size;
        return TypedResults.Stream(file.Content, file.Asset.Type);
    }

    public static IResult? Refusal<TValue>(ContentResult<TValue> result, string what)
        where TValue : class =>
        result.Outcome switch
        {
            ContentOutcome.NotFound => TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: $"{what} was not found."),
            ContentOutcome.Unavailable => TypedResults.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "The content cannot be read just now."),
            _ => null,
        };

    /// <summary>
    /// Sets the ETag and <c>Cache-Control: no-cache</c>: content changes only when a release is
    /// published, so a client may keep what it has and ask whether it is still current.
    /// </summary>
    private static bool NotModified(HttpContext http, string tag)
    {
        var eTag = new EntityTagHeaderValue(tag);
        var headers = http.Response.GetTypedHeaders();
        headers.ETag = eTag;
        headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
        return http.Request.GetTypedHeaders().IfNoneMatch
            .Any(candidate => candidate.Equals(EntityTagHeaderValue.Any) || candidate.Compare(eTag, useStrongComparison: false));
    }
}
