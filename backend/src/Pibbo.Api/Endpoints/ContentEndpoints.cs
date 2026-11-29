using MediatR;
using Pibbo.Api.Contracts;
using Pibbo.Api.Observability;
using Pibbo.Application.Content.Queries;

namespace Pibbo.Api.Endpoints;

/// <summary>The read-only content API, version 1, and the pictures and recordings of the release served.</summary>
public static class ContentEndpoints
{
    public static IEndpointRouteBuilder MapContentEndpoints(this IEndpointRouteBuilder routes)
    {
        var v1 = routes.MapGroup("/api/v1").WithTags("Content");

        v1.MapGet("/content/manifest", async (HttpContext http, ISender sender, CancellationToken cancellation) =>
                Responses.Respond(http, await sender.Send(new GetManifestQuery(), cancellation), ManifestResponse.From, "The manifest"))
            .WithName("getManifest")
            .WithSummary("The index of the release now served.")
            .WithDescription(
                "Lists every document with its ETag and every picture and recording with its hash, so a client fetches only what "
                + "changed. Carries the release's ETag: send it back as If-None-Match to get 304 while nothing has changed.")
            .Produces<ManifestResponse>()
            .Produces(StatusCodes.Status304NotModified)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        v1.MapGet("/activities/{id}", async (string id, HttpContext http, ISender sender, CancellationToken cancellation) =>
                Responses.Respond(http, await sender.Send(new GetActivityQuery(id), cancellation), ActivityResponse.From, "The activity"))
            .WithName("getActivity")
            .WithSummary("One activity, with all of its content and every file it names.")
            .Produces<ActivityResponse>()
            .Produces(StatusCodes.Status304NotModified)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        v1.MapGet("/lessons/{id}", async (string id, HttpContext http, ISender sender, CancellationToken cancellation) =>
                Responses.Respond(http, await sender.Send(new GetLessonQuery(id), cancellation), LessonResponse.From, "The lesson"))
            .WithName("getLesson")
            .WithSummary("One lesson.")
            .Produces<LessonResponse>()
            .Produces(StatusCodes.Status304NotModified)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        v1.MapGet("/documents/{id}", async (string id, HttpContext http, ISender sender, CancellationToken cancellation) =>
                Responses.Respond(http, await sender.Send(new GetDocumentQuery(id), cancellation), DocumentResponse.From, "The document"))
            .WithName("getDocument")
            .WithSummary("Any published document: the catalogue, the interface text, the lessons, the numbers, the words and sounds.")
            .Produces<DocumentResponse>()
            .Produces(StatusCodes.Status304NotModified)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        foreach (var folder in new[] { "pictures", "recordings" })
        {
            routes.MapMethods($"/{folder}/{{**path}}", [HttpMethods.Get, HttpMethods.Head], async (string path, HttpContext http, ISender sender, CancellationToken cancellation) =>
                {
                    // The log names the kind of file asked for, never the path.
                    http.Items[RequestLogMiddleware.RouteItem] = $"/{folder}/{{asset}}";
                    return Responses.RespondFile(http, await sender.Send(new GetAssetQuery($"/{folder}/{path}"), cancellation));
                })
                .ExcludeFromDescription();
        }

        return routes;
    }
}
